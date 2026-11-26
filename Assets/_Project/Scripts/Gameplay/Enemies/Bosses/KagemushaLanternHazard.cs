using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Đèn lồng giấy treo trên dây ngang sân (ký hiệu layout <c>!</c>). Phase 3 <see cref="KagemushaArena"/> lần lượt gọi
    /// <see cref="TryTrigger"/>: lắc + tóe lửa báo trước (<c>LanternWarningTime</c>) → rơi (<c>LanternFallTime</c>) →
    /// cháy trên nền <c>FireDuration</c> giây, mỗi <c>FireTickInterval</c> gây <c>FireDamage</c> cho Ninja đứng trong
    /// vùng lửa (Dash i-frames lướt qua an toàn) → tắt → treo lại sau <c>LanternRehangDelay</c>.
    /// Clip ở <c>KagemushaArena_AC</c>; art vẽ đèn sát gốc sprite nên transform được dời từ chỗ treo xuống nền khi rơi.
    /// Clip gọi <c>BossCue(int)</c> — receiver rỗng ở đây (nhịp do timer điều khiển, khớp độ dài clip).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class KagemushaLanternHazard : MonoBehaviour
    {
        // 1. Constants
        private const string ClipPrefix = "KagemushaArena_";
        private const string WarningState = "LanternWarning";
        private const string DropState = "LanternDrop";
        private const string IgniteState = "FireIgnite";
        private const string LoopState = "FireLoop";
        private const string OutState = "FireOut";
        private const int OverlapCapacity = 4;
        private static readonly int WarningHash = Animator.StringToHash(WarningState);
        private static readonly int DropHash = Animator.StringToHash(DropState);
        private static readonly int IgniteHash = Animator.StringToHash(IgniteState);
        private static readonly int LoopHash = Animator.StringToHash(LoopState);
        private static readonly int OutHash = Animator.StringToHash(OutState);

        private enum LanternState
        {
            Hanging,
            Warning,
            Dropping,
            Burning,
            Dying,
            Gone,
        }

        // 2. Serialized fields
        [Tooltip("Light2D của đèn — tắt cùng lúc đèn biến mất (đã cháy hết, chờ treo lại).")]
        [SerializeField] private Behaviour _light;

        // 3. Private fields
        private readonly Collider2D[] _overlapResults = new Collider2D[OverlapCapacity];
        private readonly Dictionary<string, float> _lengths = new();
        private SpriteRenderer _renderer;
        private Animator _animator;
        private KagemushaDataSO _data;
        private ContactFilter2D _playerFilter;
        private Vector2 _hangPosition;
        private float _floorY;
        private LanternState _state = LanternState.Hanging;
        private float _timer;
        private float _stateTime;
        private float _tickTimer;
        private bool _isIgniting;

        // 4. Properties
        public bool IsHanging => _state == LanternState.Hanging;

        public bool IsWarning => _state == LanternState.Warning;

        /// <summary>Đang báo / rơi / cháy — tính vào giới hạn số đám lửa cùng lúc.</summary>
        public bool IsBusy => _state is LanternState.Warning or LanternState.Dropping or LanternState.Burning;

        public bool IsBurning => _state == LanternState.Burning;

        public float X => _hangPosition.x;

        // 6. Unity lifecycle
        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<Animator>();
            _hangPosition = transform.position;
            _playerFilter = new ContactFilter2D { useTriggers = true };
            _playerFilter.SetLayerMask(GameLayers.PlayerMask);
            if (_animator.runtimeAnimatorController != null)
            {
                foreach (AnimationClip clip in _animator.runtimeAnimatorController.animationClips)
                {
                    string name = clip.name.StartsWith(ClipPrefix, System.StringComparison.Ordinal)
                        ? clip.name.Substring(ClipPrefix.Length)
                        : clip.name;
                    _lengths[name] = clip.length;
                }
            }
        }

        private void Start() => ResetToHanging();

        private void Update()
        {
            if (_data == null)
            {
                return;
            }
            float deltaTime = Time.deltaTime;
            _stateTime += deltaTime;
            _timer -= deltaTime;
            switch (_state)
            {
                case LanternState.Warning:
                    if (_timer <= 0f)
                    {
                        BeginDrop();
                    }
                    break;
                case LanternState.Dropping:
                    UpdateDrop();
                    break;
                case LanternState.Burning:
                    UpdateBurning(deltaTime);
                    break;
                case LanternState.Dying:
                    if (_timer <= 0f)
                    {
                        _state = LanternState.Gone;
                        SetVisible(false);
                        _timer = _data.LanternRehangDelay;
                    }
                    break;
                case LanternState.Gone:
                    if (_timer <= 0f)
                    {
                        ResetToHanging();
                    }
                    break;
            }
        }

        // 7. Public methods
        /// <summary>Gán số liệu + độ cao nền nơi đèn rơi xuống (đấu trường gọi lúc Awake).</summary>
        public void Initialize(KagemushaDataSO data, float floorY)
        {
            _data = data;
            _floorY = floorY;
        }

        /// <summary>Bắt đầu báo + rơi. Chỉ đèn đang treo mới thả được.</summary>
        public bool TryTrigger()
        {
            if (_data == null || _state != LanternState.Hanging)
            {
                return false;
            }
            SetState(LanternState.Warning, _data.LanternWarningTime);
            _animator.speed = 1f;
            _animator.Play(WarningHash, 0, 0f);
            return true;
        }

        /// <summary>Kết thúc trận / reset: đèn đang báo thì treo lại, đang rơi / cháy thì tắt lửa ngay.</summary>
        public void Extinguish()
        {
            switch (_state)
            {
                case LanternState.Warning:
                    ResetToHanging();
                    break;
                case LanternState.Dropping:
                case LanternState.Burning:
                    transform.position = new Vector3(_hangPosition.x, _floorY, 0f);
                    BeginDying();
                    break;
            }
        }

        /// <summary>Treo lại ngay tại chỗ cũ (Ninja tử trận → trận reset).</summary>
        public void ResetToHanging()
        {
            _state = LanternState.Hanging;
            _stateTime = 0f;
            transform.position = _hangPosition;
            SetVisible(true);
            // Frame đầu của clip báo hiệu = đèn treo yên; speed 0 để đứng hình.
            _animator.Play(WarningHash, 0, 0f);
            _animator.speed = 0f;
        }

        // 8. Private methods
        private void SetState(LanternState state, float duration)
        {
            _state = state;
            _timer = duration;
            _stateTime = 0f;
        }

        private void BeginDrop()
        {
            SetState(LanternState.Dropping, _data.LanternFallTime);
            _animator.Play(DropHash, 0, 0f);
        }

        private void UpdateDrop()
        {
            float t = Mathf.Clamp01(_stateTime / _data.LanternFallTime);
            // Rơi nhanh dần (t²) như vật rơi tự do.
            float y = Mathf.Lerp(_hangPosition.y, _floorY, t * t);
            transform.position = new Vector3(_hangPosition.x, y, 0f);
            float dropLength = GetLength(DropState, _data.LanternFallTime);
            if (_stateTime < Mathf.Max(_data.LanternFallTime, dropLength))
            {
                return;
            }
            SetState(LanternState.Burning, _data.FireDuration);
            _isIgniting = true;
            _tickTimer = 0f;
            _animator.Play(IgniteHash, 0, 0f);
        }

        private void UpdateBurning(float deltaTime)
        {
            if (_isIgniting && _stateTime >= GetLength(IgniteState, 0f))
            {
                _isIgniting = false;
                _animator.Play(LoopHash, 0, 0f);
            }
            if (_tickTimer > 0f)
            {
                _tickTimer -= deltaTime;
            }
            else
            {
                TryBurnPlayer();
            }
            if (_timer <= 0f)
            {
                BeginDying();
            }
        }

        private void BeginDying()
        {
            SetState(LanternState.Dying, GetLength(OutState, 0.6f));
            _animator.speed = 1f;
            _animator.Play(OutHash, 0, 0f);
        }

        private void TryBurnPlayer()
        {
            Vector2 size = _data.FireSize;
            var center = new Vector2(_hangPosition.x, _floorY + size.y * 0.5f);
            int count = Physics2D.OverlapBox(center, size, 0f, _playerFilter, _overlapResults);
            for (int i = 0; i < count; i++)
            {
                if (!_overlapResults[i].TryGetComponent(out Hurtbox hurtbox))
                {
                    continue;
                }
                float side = Mathf.Sign(_overlapResults[i].bounds.center.x - _hangPosition.x);
                var info = new DamageInfo(_data.FireDamage, 0f, false, new Vector2(side, 1f).normalized, 3f, gameObject);
                if (hurtbox.ReceiveHit(info) != HitReaction.Ignored)
                {
                    _tickTimer = _data.FireTickInterval;
                }
            }
        }

        private void SetVisible(bool isVisible)
        {
            _renderer.enabled = isVisible;
            if (_light != null)
            {
                _light.enabled = isVisible;
            }
        }

        private float GetLength(string state, float fallback) =>
            _lengths.TryGetValue(state, out float length) ? length : fallback;

        /// <summary>Receiver cho Animation Event <c>BossCue(int)</c> của clip đấu trường — nhịp do timer điều khiển.</summary>
        private void BossCue(int cueId)
        {
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_data == null)
            {
                return;
            }
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.9f);
            Vector2 size = _data.FireSize;
            Gizmos.DrawWireCube(new Vector3(transform.position.x, _floorY + size.y * 0.5f, 0f), size);
        }
#endif
    }
}

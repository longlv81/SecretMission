using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Level;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Đấu trường sân chùa của Kagemusha (Stage 03): biên sân, cổng chắn kekkai, chỗ trú iai, đèn lồng rơi lửa.
    /// <list type="bullet">
    /// <item><b>Vào trận</b>: Ninja bước qua <see cref="_encounterStartX"/> → bật cổng chắn (không lùi về thềm trái được)
    /// + <see cref="KagemushaBoss.Engage"/>.</item>
    /// <item><b>Ninja tử trận</b>: boss đứng yên; hồi sinh ở hokora (<see cref="StageRespawner.Respawned"/>) → tắt cổng
    /// chắn, tắt lửa, boss về đầy máu phase 1. Bước vào lại là đánh lại từ đầu.</item>
    /// <item><b>Làn chém iai</b> (đòn 302): quét mặt sân cao <c>IaiWaveHeight</c>, trừ người có tâm thân nằm trong
    /// chỗ trú (layout <c>@refuge</c>: mép thềm hai bên — bám mép tường —, ván giữa sân). Mỗi lần mở trúng tối đa 1 lần,
    /// tôn trọng i-frames.</item>
    /// <item><b>Đèn lồng</b> (phase 3): mỗi <c>LanternCycle</c> giây thả đèn đang treo gần Ninja nhất; chỉ một đèn báo hiệu
    /// cùng lúc, tối đa <c>MaxFires</c> đám lửa; tạm ngưng trong lúc iai.</item>
    /// <item><b>Boss chết</b>: tắt lửa, tắt cổng chắn (cổng ra do <c>DefeatBossCondition</c> mở).</item>
    /// </list>
    /// Builder (StageLayoutBuilder ▸ Build Stage 03) đặt component này dưới <c>--- ENTITIES ---</c> và gán biên từ layout.
    /// </summary>
    public sealed class KagemushaArena : MonoBehaviour
    {
        // 1. Constants
        /// <summary>Id đòn trong clip RisingIai cho làn chém toàn sân.</summary>
        public const int IaiWaveAttackId = 302;

        /// <summary>Làn chém hiện tối thiểu chừng này (s) dù cửa sổ sát thương chỉ 120 ms — đủ để mắt kịp thấy.</summary>
        private const float WaveVisibleTime = 0.3f;

        private const float MarkerLift = 0.02f;

        // 2. Serialized fields
        [Header("References")]
        [SerializeField] private KagemushaBoss _boss;

        [Tooltip("Rào kekkai (collider rắn) bật lúc vào trận, chặn đường lui về thềm trái.")]
        [SerializeField] private GameObject _barrier;

        [SerializeField] private KagemushaLanternHazard[] _lanterns = new KagemushaLanternHazard[0];

        [Tooltip("Để trống sẽ tự tìm trong scene.")]
        [SerializeField] private StageRespawner _respawner;

        [Header("Bounds (world units)")]
        [Tooltip("Chân Ninja vượt quá x này thì vào trận.")]
        [SerializeField] private float _encounterStartX = 13f;

        [SerializeField] private float _floorMinX = 17f;
        [SerializeField] private float _floorMaxX = 46f;
        [SerializeField] private float _floorY;

        [Tooltip("Chỗ trú làn chém iai (world rect) — tâm collider Ninja nằm trong là an toàn.")]
        [SerializeField] private Rect[] _refuges = new Rect[0];

        [Header("Visuals")]
        [Tooltip("VFX_Kagemusha_IaiWave.png (Tiled).")]
        [SerializeField] private Sprite _waveSprite;

        [SerializeField] private Color _waveColor = new Color(1f, 0.93f, 0.75f, 0.85f);

        [Tooltip("VFX_Kagemusha_Marker.png — dấu chỗ đáp / chỗ hiện ra.")]
        [SerializeField] private Sprite _markerSprite;

        [SerializeField] private Color _markerColor = new Color(0.85f, 0.12f, 0.1f, 0.75f);

        // 3. Private fields
        private KagemushaDataSO _data;
        private PlayerController _player;
        private Collider2D _playerCollider;
        private Hurtbox _playerHurtbox;
        private SpriteRenderer _marker;
        private Transform _waveRoot;
        private AttackData _waveAttack;
        private GameObject _waveSource;
        private bool _isWaveOpen;
        private bool _hasWaveHit;
        private float _waveVisibleTimer;
        private bool _isLanternPhase;
        private float _lanternTimer;

        // 4. Properties
        public float FloorMinX => _floorMinX;
        public float FloorMaxX => _floorMaxX;
        public float FloorY => _floorY;
        public IReadOnlyList<Rect> Refuges => _refuges;
        public bool IsEncounterActive { get; private set; }
        public bool IsFinished { get; private set; }

        /// <summary>Đang trong clip iai — chỗ trú được giữ, không thả đèn.</summary>
        public bool IsIaiActive { get; private set; }

        // 6. Unity lifecycle
        private void Awake()
        {
            if (_boss == null)
            {
                _boss = FindAnyObjectByType<KagemushaBoss>();
            }
            if (_respawner == null)
            {
                _respawner = FindAnyObjectByType<StageRespawner>();
            }
            _data = _boss != null ? _boss.Data : null;
            if (_data != null)
            {
                foreach (KagemushaLanternHazard lantern in _lanterns)
                {
                    if (lantern != null)
                    {
                        lantern.Initialize(_data, _floorY);
                    }
                }
            }
            if (_barrier != null)
            {
                _barrier.SetActive(false);
            }
            BuildWave();
            BuildMarker();
        }

        private void OnEnable()
        {
            if (_respawner != null)
            {
                _respawner.Respawned += OnPlayerRespawned;
            }
        }

        private void Start() => FindPlayer();

        private void Update()
        {
            if (_player == null)
            {
                FindPlayer();
            }
            if (!IsEncounterActive && !IsFinished && _player != null && !_player.IsDead
                && _player.transform.position.x >= _encounterStartX)
            {
                StartEncounter();
            }
            UpdateWaveVisual(Time.deltaTime);
            UpdateLanterns(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (_isWaveOpen && !_hasWaveHit)
            {
                SweepWave();
            }
        }

        private void OnDisable()
        {
            if (_respawner != null)
            {
                _respawner.Respawned -= OnPlayerRespawned;
            }
            if (_player != null)
            {
                _player.Died -= OnPlayerDied;
            }
        }

        // 7. Public methods
        public void StartEncounter()
        {
            if (IsEncounterActive || IsFinished || _boss == null)
            {
                return;
            }
            IsEncounterActive = true;
            if (_barrier != null)
            {
                _barrier.SetActive(true);
            }
            GameLog.Info("[KagemushaArena] Kagemusha rút kiếm — cổng kết giới đóng.", this);
            _boss.Engage();
        }

        /// <summary>Boss bị hạ: tắt lửa, mở cổng chắn, không vào trận lại nữa.</summary>
        public void EndEncounter()
        {
            IsFinished = true;
            IsEncounterActive = false;
            StopHazards();
            if (_barrier != null)
            {
                _barrier.SetActive(false);
            }
        }

        /// <summary>Phase 3 bắt đầu: thả đèn sau <c>LanternStartDelay</c>.</summary>
        public void BeginLanternPhase()
        {
            if (_data == null)
            {
                return;
            }
            _isLanternPhase = true;
            _lanternTimer = _data.LanternStartDelay;
        }

        public void SetIaiActive(bool isActive) => IsIaiActive = isActive;

        /// <summary>Mở làn chém dâng lên toàn sân (đòn 302) — <paramref name="facing"/> = hướng boss, chỉ để đẩy lùi.</summary>
        public void OpenIaiWave(AttackData attack, GameObject source, int facing)
        {
            _waveAttack = attack;
            _waveSource = source;
            _isWaveOpen = true;
            _hasWaveHit = false;
            _waveVisibleTimer = WaveVisibleTime;
            SetWaveVisible(true);
            SweepWave();
        }

        public void CloseIaiWave() => _isWaveOpen = false;

        public void ShowMarker(float x)
        {
            if (_marker == null)
            {
                return;
            }
            _marker.transform.position = new Vector3(x, _floorY + MarkerLift, 0f);
            _marker.enabled = true;
        }

        public void HideMarker()
        {
            if (_marker != null)
            {
                _marker.enabled = false;
            }
        }

        /// <summary>Điểm <paramref name="point"/> (tâm thân) có nằm trong chỗ trú iai nào không.</summary>
        public bool IsInRefuge(Vector2 point)
        {
            foreach (Rect refuge in _refuges)
            {
                if (refuge.Contains(point))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Có đám lửa đèn lồng (đang rơi / cháy) quanh x — boss không dịch chuyển vào lửa.</summary>
        public bool IsBurningAt(float x)
        {
            if (_data == null)
            {
                return false;
            }
            float halfWidth = _data.FireSize.x * 0.5f + 0.5f;
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern != null && lantern.IsBusy && !lantern.IsWarning && Mathf.Abs(lantern.X - x) <= halfWidth)
                {
                    return true;
                }
            }
            return false;
        }

        // 8. Private methods
        private void FindPlayer()
        {
            if (_player != null)
            {
                return;
            }
            _player = FindAnyObjectByType<PlayerController>();
            if (_player == null)
            {
                return;
            }
            _playerCollider = _player.GetComponent<Collider2D>();
            _playerHurtbox = _player.GetComponent<Hurtbox>();
            _player.Died += OnPlayerDied;
        }

        private void OnPlayerDied()
        {
            if (!IsEncounterActive)
            {
                return;
            }
            _isLanternPhase = false;
            CloseIaiWave();
            HideMarker();
            if (_boss != null)
            {
                _boss.StandDown();
            }
        }

        private void OnPlayerRespawned()
        {
            if (IsFinished || !IsEncounterActive)
            {
                return;
            }
            IsEncounterActive = false;
            IsIaiActive = false;
            StopHazards();
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern != null)
                {
                    lantern.ResetToHanging();
                }
            }
            if (_barrier != null)
            {
                _barrier.SetActive(false);
            }
            if (_boss != null)
            {
                _boss.ResetToStart();
            }
        }

        private void StopHazards()
        {
            _isLanternPhase = false;
            CloseIaiWave();
            HideMarker();
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern != null)
                {
                    lantern.Extinguish();
                }
            }
        }

        private void UpdateLanterns(float deltaTime)
        {
            if (!_isLanternPhase || IsIaiActive || _data == null || _lanterns.Length == 0)
            {
                return;
            }
            _lanternTimer -= deltaTime;
            if (_lanternTimer > 0f)
            {
                return;
            }
            _lanternTimer = _data.LanternCycle;
            TryDropLantern();
        }

        private void TryDropLantern()
        {
            int busy = 0;
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern == null)
                {
                    continue;
                }
                if (lantern.IsWarning)
                {
                    return; // chỉ một đèn báo hiệu cùng lúc
                }
                if (lantern.IsBusy)
                {
                    busy++;
                }
            }
            if (busy >= _data.MaxFires)
            {
                return;
            }

            // Thả đèn đang treo gần Ninja nhất — ép di chuyển, không chặn chỗ trú (layout đã chừa 2 ô quanh chỗ trú).
            float playerX = _player != null ? _player.transform.position.x : (_floorMinX + _floorMaxX) * 0.5f;
            KagemushaLanternHazard best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern == null || !lantern.IsHanging)
                {
                    continue;
                }
                float distance = Mathf.Abs(lantern.X - playerX);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = lantern;
                }
            }
            if (best != null)
            {
                best.TryTrigger();
            }
        }

        private void SweepWave()
        {
            if (_waveAttack == null || _playerCollider == null || _playerHurtbox == null)
            {
                return;
            }
            Vector2 center = _playerCollider.bounds.center;
            float height = _data != null ? _data.IaiWaveHeight : 0f;
            bool isInWave = center.x >= _floorMinX && center.x <= _floorMaxX
                && center.y >= _floorY && center.y <= _floorY + height;
            if (!isInWave || IsInRefuge(center))
            {
                return;
            }
            float sourceX = _waveSource != null ? _waveSource.transform.position.x : center.x;
            int direction = center.x >= sourceX ? 1 : -1;
            var info = DamageInfo.FromAttack(_waveAttack, direction, _waveSource != null ? _waveSource : gameObject);
            if (_playerHurtbox.ReceiveHit(info) != HitReaction.Ignored)
            {
                _hasWaveHit = true;
            }
        }

        private void UpdateWaveVisual(float deltaTime)
        {
            if (_waveVisibleTimer <= 0f)
            {
                return;
            }
            _waveVisibleTimer -= deltaTime;
            if (_waveVisibleTimer <= 0f && !_isWaveOpen)
            {
                SetWaveVisible(false);
            }
            else if (_waveVisibleTimer <= 0f)
            {
                _waveVisibleTimer = deltaTime; // còn mở thì giữ tới khi đóng
            }
        }

        private void SetWaveVisible(bool isVisible)
        {
            if (_waveRoot != null)
            {
                _waveRoot.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>
        /// Làn chém = các dải Tiled phủ mặt sân; trên phần sân nằm dưới chỗ trú, dải chỉ cao tới đáy chỗ trú (người chơi
        /// thấy rõ chỗ nào an toàn).
        /// </summary>
        private void BuildWave()
        {
            if (_waveSprite == null || _data == null)
            {
                return;
            }
            _waveRoot = new GameObject("IaiWave").transform;
            _waveRoot.SetParent(transform, false);
            var cuts = new List<float> { _floorMinX, _floorMaxX };
            foreach (Rect refuge in _refuges)
            {
                cuts.Add(Mathf.Clamp(refuge.xMin, _floorMinX, _floorMaxX));
                cuts.Add(Mathf.Clamp(refuge.xMax, _floorMinX, _floorMaxX));
            }
            cuts.Sort();
            for (int i = 0; i < cuts.Count - 1; i++)
            {
                float x0 = cuts[i];
                float x1 = cuts[i + 1];
                if (x1 - x0 <= Mathf.Epsilon)
                {
                    continue;
                }
                float height = _data.IaiWaveHeight;
                float midX = (x0 + x1) * 0.5f;
                foreach (Rect refuge in _refuges)
                {
                    if (midX >= refuge.xMin && midX <= refuge.xMax)
                    {
                        height = Mathf.Min(height, Mathf.Max(0f, refuge.yMin - _floorY));
                    }
                }
                if (height <= 0f)
                {
                    continue;
                }
                var segment = new GameObject("IaiWave_Segment");
                segment.transform.SetParent(_waveRoot, false);
                segment.transform.position = new Vector3(midX, _floorY, 0f);
                var renderer = segment.AddComponent<SpriteRenderer>();
                renderer.sprite = _waveSprite;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.size = new Vector2(x1 - x0, height);
                renderer.color = _waveColor;
                renderer.sortingLayerName = GameLayers.Sorting.Vfx;
            }
            SetWaveVisible(false);
        }

        private void BuildMarker()
        {
            if (_markerSprite == null)
            {
                return;
            }
            var marker = new GameObject("Kagemusha_Marker");
            marker.transform.SetParent(transform, false);
            _marker = marker.AddComponent<SpriteRenderer>();
            _marker.sprite = _markerSprite;
            _marker.color = _markerColor;
            _marker.sortingLayerName = GameLayers.Sorting.Props;
            _marker.enabled = false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.9f);
            foreach (Rect refuge in _refuges)
            {
                Gizmos.DrawWireCube(refuge.center, refuge.size);
            }
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.9f);
            float height = _data != null ? _data.IaiWaveHeight : 7f;
            Gizmos.DrawWireCube(new Vector3((_floorMinX + _floorMaxX) * 0.5f, _floorY + height * 0.5f, 0f),
                new Vector3(_floorMaxX - _floorMinX, height, 0f));
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
            Gizmos.DrawLine(new Vector3(_encounterStartX, _floorY - 2f, 0f), new Vector3(_encounterStartX, _floorY + 12f, 0f));
        }
#endif
    }
}

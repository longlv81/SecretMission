using System;
using System.Collections.Generic;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Chỉ phát clip của Kagemusha (CLAUDE.md 3.3 — Animator không có transition, logic ở FSM của
    /// <see cref="KagemushaBoss"/>). Đặt trên con <c>Visual</c> cùng Animator (<c>Kagemusha_AC</c>), SpriteRenderer,
    /// <see cref="KagemushaAnimationEvents"/> và <see cref="KagemushaTraceVisual"/>. Đếm thời gian clip bằng
    /// <c>Time.deltaTime</c> (cùng nhịp với Animator, kể cả lúc Hit-Stop) để state biết clip đã xong; độ dài lấy từ chính
    /// clip trong controller. Mỗi lần đổi clip đóng cửa sổ hitbox + vệt kiếm còn mở (<see cref="KagemushaAnimationEvents.CancelAttack"/>).
    /// Art quay mặt sang phải; lật bằng <c>flipX</c> (vệt kiếm tự lật theo).
    /// Bóng thế thân dùng bản sao của chính GameObject này nên cũng phát được mọi clip.
    /// </summary>
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class KagemushaAnimator : MonoBehaviour
    {
        // 1. Constants
        private const string ClipPrefix = "Kagemusha_";
        private static readonly KagemushaAnimation[] AllAnimations =
            (KagemushaAnimation[])Enum.GetValues(typeof(KagemushaAnimation));

        // 3. Private fields
        private readonly Dictionary<KagemushaAnimation, float> _lengths = new();
        private readonly Dictionary<KagemushaAnimation, bool> _loops = new();
        private readonly Dictionary<KagemushaAnimation, int> _hashes = new();
        private Animator _animator;
        private SpriteRenderer _renderer;
        private KagemushaAnimationEvents _events;
        private bool _isInitialized;

        // 4. Properties
        public KagemushaAnimation Current { get; private set; } = KagemushaAnimation.ArmoredIdle;

        /// <summary>Thời gian (s) từ lúc bắt đầu clip hiện tại.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Clip không lặp đã chạy hết.</summary>
        public bool IsFinished => !IsLooping(Current) && Elapsed >= GetLength(Current);

        /// <summary>+1 phải, -1 trái.</summary>
        public int FacingDirection { get; private set; } = 1;

        public SpriteRenderer Renderer
        {
            get
            {
                Initialize();
                return _renderer;
            }
        }

        public KagemushaAnimationEvents Events
        {
            get
            {
                Initialize();
                return _events;
            }
        }

        // 5. Events
        /// <summary>Mỗi lần phát clip mới — bóng thế thân nghe để diễn theo.</summary>
        public event Action<KagemushaAnimation> Played;

        // 6. Unity lifecycle
        private void Awake() => Initialize();

        private void Update() => Elapsed += Time.deltaTime;

        // 7. Public methods
        /// <summary>
        /// Phát <paramref name="animation"/> từ đầu (kể cả khi đang phát chính clip đó, trừ khi <paramref name="restart"/>
        /// = false). <paramref name="startTime"/> (s) bắt đầu giữa clip — bóng thế thân bắt nhịp với boss.
        /// </summary>
        public void Play(KagemushaAnimation animation, bool restart = true, float startTime = 0f)
        {
            Initialize();
            if (!restart && animation == Current)
            {
                return;
            }
            if (_events != null)
            {
                _events.CancelAttack();
            }
            Current = animation;
            float length = GetLength(animation);
            Elapsed = Mathf.Max(0f, startTime);
            float normalizedTime = length > 0f ? Mathf.Clamp01(Elapsed / length) : 0f;
            _animator.Play(_hashes[animation], 0, normalizedTime);
            Played?.Invoke(animation);
        }

        /// <summary>Quay mặt (0 = giữ nguyên). State khóa hướng trong lúc ra đòn bằng cách không gọi hàm này.</summary>
        public void Face(int direction)
        {
            if (direction == 0)
            {
                return;
            }
            Initialize();
            FacingDirection = direction > 0 ? 1 : -1;
            _renderer.flipX = FacingDirection < 0;
        }

        public float GetLength(KagemushaAnimation animation)
        {
            Initialize();
            return _lengths.TryGetValue(animation, out float length) ? length : 0f;
        }

        public bool IsLooping(KagemushaAnimation animation)
        {
            Initialize();
            return _loops.TryGetValue(animation, out bool isLooping) && isLooping;
        }

        // 8. Private methods
        private void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }
            _isInitialized = true;
            _animator = GetComponent<Animator>();
            _renderer = GetComponent<SpriteRenderer>();
            _events = GetComponent<KagemushaAnimationEvents>();
            // Builder đặt hướng ban đầu bằng flipX (boss đứng giữa sân quay mặt về phía người chơi bước vào).
            FacingDirection = _renderer.flipX ? -1 : 1;
            foreach (KagemushaAnimation animation in AllAnimations)
            {
                _hashes[animation] = Animator.StringToHash(animation.ToString());
            }

            RuntimeAnimatorController controller = _animator.runtimeAnimatorController;
            if (controller == null)
            {
                GameLog.Error("[KagemushaAnimator] Animator thiếu Kagemusha_AC — chạy menu Build Stage 03.", this);
                return;
            }
            foreach (AnimationClip clip in controller.animationClips)
            {
                string name = clip.name.StartsWith(ClipPrefix, StringComparison.Ordinal)
                    ? clip.name.Substring(ClipPrefix.Length)
                    : clip.name;
                if (Enum.TryParse(name, out KagemushaAnimation animation))
                {
                    _lengths[animation] = clip.length;
                    _loops[animation] = clip.isLooping;
                }
            }
            foreach (KagemushaAnimation animation in AllAnimations)
            {
                if (!_lengths.ContainsKey(animation))
                {
                    // Thiếu clip thì coi như xong ngay để FSM không kẹt (giống PlayerAnimator).
                    GameLog.Warning($"[KagemushaAnimator] Kagemusha_AC thiếu clip {animation}.", this);
                    _lengths[animation] = 0f;
                    _loops[animation] = false;
                }
            }
        }
    }
}

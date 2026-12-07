using System;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Lớp mỏng bọc <see cref="Animator"/> cho Player. Animator chỉ phát clip — mọi chuyển trạng thái
    /// do FSM gọi <see cref="Play"/> (CLAUDE.md mục 3.3), nên Animator Controller không có transition.
    /// Đặt trên GameObject con <c>Visual</c> (cùng chỗ với SpriteRenderer mà clip animate). Lớp vệt chém của art
    /// redesign nằm ở hai con <c>FXBack</c> / <c>FXFront</c> (clip animate sprite của cả ba) — lật / ẩn theo thân.
    /// </summary>
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        // 1. Constants & static readonly
        private const int BaseLayer = 0;

        /// <summary>Hash tên state, index theo giá trị enum — tính 1 lần, không cấp phát lúc chạy.</summary>
        private static readonly int[] StateHashes = BuildStateHashes();

#if UNITY_EDITOR
        // 2. Serialized fields
        [Header("Debug (Editor only)")]
        [Tooltip("Đổi giá trị trong Play Mode để xem thử từng animation.")]
        [SerializeField] private PlayerAnimation _previewAnimation = PlayerAnimation.Idle;
#endif

        // 3. Private fields
        private Animator _animator;
        private SpriteRenderer _spriteRenderer;

        /// <summary>SpriteRenderer của thân + các lớp vệt chém con — lật và ẩn cùng nhau.</summary>
        private SpriteRenderer[] _renderers;

        /// <summary>
        /// State có trong Animator Controller hay không, index theo enum. Thiếu state (chưa chạy lại menu Build Player
        /// Animations sau khi thêm animation) thì clip đó coi như đã xong ngay — logic chờ clip không bị kẹt mãi.
        /// </summary>
        private bool[] _hasState;

        // 4. Properties
        public PlayerAnimation Current { get; private set; } = PlayerAnimation.Idle;

        /// <summary>Hướng nhìn hiện tại: +1 phải (hướng gốc của sprite), -1 trái.</summary>
        public int FacingDirection => _spriteRenderer.flipX ? -1 : 1;

        /// <summary>
        /// Clip hiện tại đã chạy hết ít nhất một lượt (dùng cho clip không loop như Attack, Hurt).
        /// State không có trong Animator Controller thì luôn coi là đã xong.
        /// </summary>
        public bool IsCurrentFinished
        {
            get
            {
                if (!_hasState[(int)Current])
                {
                    return true;
                }
                AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(BaseLayer);
                return info.shortNameHash == StateHashes[(int)Current] && info.normalizedTime >= 1f;
            }
        }

        // 6. Unity lifecycle
        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _hasState = new bool[StateHashes.Length];
            for (int i = 0; i < StateHashes.Length; i++)
            {
                _hasState[i] = _animator.HasState(BaseLayer, StateHashes[i]);
                if (!_hasState[i])
                {
                    GameLog.Warning($"[PlayerAnimator] Player_AC thiếu state {GetStateName((PlayerAnimation)i)} — " +
                        "chạy SecretMission ▸ Setup ▸ Build Player Animations (5.1).", this);
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying && _animator != null)
            {
                Play(_previewAnimation, restart: true);
            }
        }
#endif

        // 7. Public methods

        /// <summary>
        /// Phát animation. Gọi lặp lại cùng animation sẽ không reset clip, trừ khi <paramref name="restart"/>
        /// (vd. đòn chém liên tiếp cùng loại).
        /// </summary>
        public void Play(PlayerAnimation animation, bool restart = false)
        {
            if (animation == Current && !restart)
            {
                return;
            }

            Current = animation;
            // Animator.Play với state không tồn tại chỉ log lỗi mỗi lần gọi — bỏ qua, đã cảnh báo một lần ở Awake.
            if (_hasState[(int)animation])
            {
                _animator.Play(StateHashes[(int)animation], BaseLayer, 0f);
            }
        }

        /// <summary>Quay mặt theo dấu của <paramref name="direction"/>; 0 thì giữ nguyên hướng cũ.</summary>
        public void Face(float direction)
        {
            if (direction == 0f)
            {
                return;
            }
            bool flip = direction < 0f;
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].flipX = flip;
            }
        }

        /// <summary>Ẩn / hiện nhân vật (Dash: Ninja biến mất giữa cú lướt). Animator vẫn chạy.</summary>
        public void SetVisible(bool isVisible)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].enabled = isVisible;
            }
        }

        /// <summary>Tên state trong Animator Controller ứng với animation (dùng cho Editor tool & test).</summary>
        public static string GetStateName(PlayerAnimation animation) => animation.ToString();

        // 8. Private methods
        private static int[] BuildStateHashes()
        {
            var values = (PlayerAnimation[])Enum.GetValues(typeof(PlayerAnimation));
            var hashes = new int[values.Length];
            foreach (PlayerAnimation value in values)
            {
                hashes[(int)value] = Animator.StringToHash(GetStateName(value));
            }
            return hashes;
        }
    }
}

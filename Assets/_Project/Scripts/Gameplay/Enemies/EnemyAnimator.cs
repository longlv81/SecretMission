using System;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies
{
    /// <summary>
    /// Lớp mỏng bọc <see cref="Animator"/> cho mọi kẻ địch. Animator chỉ phát clip — mọi chuyển trạng thái
    /// do FSM gọi <see cref="Play"/> (CLAUDE.md mục 3.3), nên Animator Controller không có transition.
    /// Đặt trên GameObject con <c>Visual</c> (cùng chỗ với SpriteRenderer mà clip animate).
    /// </summary>
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(EnemyAnimationEvents))]
    public sealed class EnemyAnimator : MonoBehaviour
    {
        // 1. Constants & static readonly
        private const int BaseLayer = 0;

        /// <summary>Hash tên state, index theo giá trị enum — tính 1 lần, không cấp phát lúc chạy.</summary>
        private static readonly int[] StateHashes = BuildStateHashes();

#if UNITY_EDITOR
        // 2. Serialized fields
        [Header("Debug (Editor only)")]
        [Tooltip("Đổi giá trị trong Play Mode để xem thử từng animation.")]
        [SerializeField] private EnemyAnimation _previewAnimation = EnemyAnimation.Idle;
#endif

        // 3. Private fields
        private Animator _animator;
        private SpriteRenderer _spriteRenderer;
        private EnemyAnimationEvents _animationEvents;

        /// <summary>
        /// State có trong Animator Controller hay không, index theo enum. Thiếu state (chưa chạy lại menu Build … Animations của
        /// loại địch đó sau khi thêm animation) thì clip đó coi như đã xong ngay — logic chờ clip không bị kẹt mãi.
        /// </summary>
        private bool[] _hasState;

        // 4. Properties
        public EnemyAnimation Current { get; private set; } = EnemyAnimation.Idle;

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
            _animationEvents = GetComponent<EnemyAnimationEvents>();
            _hasState = new bool[StateHashes.Length];
            for (int i = 0; i < StateHashes.Length; i++)
            {
                _hasState[i] = _animator.HasState(BaseLayer, StateHashes[i]);
                if (!_hasState[i])
                {
                    GameLog.Warning($"[EnemyAnimator] {_animator.runtimeAnimatorController?.name} thiếu state {GetStateName((EnemyAnimation)i)} — " +
                        "chạy menu SecretMission ▸ Setup ▸ Build … Animations của loại địch này.", this);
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
        public void Play(EnemyAnimation animation, bool restart = false)
        {
            if ((int)animation < 0 || (int)animation >= StateHashes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(animation));
            }

            if (animation == Current && !restart)
            {
                return;
            }

            _animationEvents.CancelAttack();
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
            // Không xoay đòn theo Ninja khi họ lướt xuyên. FSM đổi hướng sau Recover.
            if (Current == EnemyAnimation.Telegraph || Current == EnemyAnimation.Attack ||
                (Current == EnemyAnimation.Recover && !IsCurrentFinished))
            {
                return;
            }

            if (direction > 0f)
            {
                _spriteRenderer.flipX = false;
            }
            else if (direction < 0f)
            {
                _spriteRenderer.flipX = true;
            }
        }

        /// <summary>Tên state trong Animator Controller ứng với animation (dùng cho Editor tool & test).</summary>
        public static string GetStateName(EnemyAnimation animation) => animation.ToString();

        // 8. Private methods
        private static int[] BuildStateHashes()
        {
            var values = (EnemyAnimation[])Enum.GetValues(typeof(EnemyAnimation));
            var hashes = new int[values.Length];
            foreach (EnemyAnimation value in values)
            {
                hashes[(int)value] = Animator.StringToHash(GetStateName(value));
            }
            return hashes;
        }
    }
}

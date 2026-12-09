using System;
using UnityEngine;

namespace SecretMission.Gameplay.Vfx
{
    /// <summary>
    /// VFX sprite chạy một lượt rồi tự kết thúc — vd. khói tiếp đất, khói chân và bóng mờ của Dash (<c>VFX_*.prefab</c>).
    /// Không cần Animator: mỗi instance tự đếm thời gian, nên nhiều instance cùng lúc không ảnh hưởng nhau và
    /// tái sử dụng qua <see cref="VfxSpawner"/> (Object Pool, CLAUDE.md mục 3.5) chỉ cần gọi lại <see cref="Play"/>.
    /// Đặt ở gốc scene (không làm con của nhân vật) để đứng yên tại chỗ xuất hiện cho tới khi tan.
    /// Dùng <see cref="Time.deltaTime"/> → Hit-Stop / pause bằng timeScale cũng làm VFX khựng theo, khớp với nhân vật.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFlipbook : MonoBehaviour
    {
        // 2. Serialized fields
        [Tooltip("Các frame theo thứ tự. Sinh bởi menu SecretMission ▸ Setup ▸ Build Player Animations (5.1).")]
        [SerializeField] private Sprite[] _frames = Array.Empty<Sprite>();

        [Tooltip("Thời lượng từng frame (s), cùng số phần tử với Frames.")]
        [SerializeField] private float[] _frameDurations = Array.Empty<float>();

        [Tooltip("Tới frame này thì phát event Cued một lần (vd. vệt chém nổ → gây sát thương). -1 = không có.")]
        [SerializeField] private int _cueFrame = -1;

        [Tooltip("Độ đậm lúc bắt đầu (vd. bóng mờ Dash 0.72).")]
        [SerializeField, Range(0f, 1f)] private float _startAlpha = 1f;

        [Tooltip("Mờ dần tuyến tính về 0 trong suốt thời lượng (bóng mờ Dash).")]
        [SerializeField] private bool _fadeOut;

        // 3. Private fields
        private SpriteRenderer _spriteRenderer;
        private float _elapsed;
        private int _currentFrame = FlipbookTimeline.Finished;
        private bool _hasCued;

        // 4. Properties
        public bool IsPlaying { get; private set; }
        public int CueFrame => _cueFrame;
        public float Duration => FlipbookTimeline.TotalDuration(_frameDurations);

        // 5. Events
        /// <summary>Tới <see cref="CueFrame"/> (một lần mỗi lượt phát).</summary>
        public event Action<SpriteFlipbook> Cued;

        /// <summary>Chạy hết frame cuối — chủ sở hữu (pool) thu hồi instance ở đây.</summary>
        public event Action<SpriteFlipbook> Finished;

        // 6. Unity lifecycle
        private void Awake() => _spriteRenderer = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }
            _elapsed += Time.deltaTime;
            Refresh();
        }

        // 7. Public methods
        /// <summary>Đặt tại <paramref name="position"/> (world), quay theo <paramref name="facing"/> (-1 trái / +1 phải) và phát từ đầu.</summary>
        public void Play(Vector3 position, int facing)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            transform.position = position;
            // Sheet vẽ quay mặt sang phải, cùng pivot với nhân vật → lật giống PlayerAnimator.Face.
            _spriteRenderer.flipX = facing < 0;
            ApplyAlpha(_startAlpha);
            _elapsed = 0f;
            _currentFrame = FlipbookTimeline.Finished;
            _hasCued = false;
            IsPlaying = true;
            Refresh();
        }

        /// <summary>Gán dữ liệu frame (Editor tool dựng prefab gọi qua SerializedObject; hàm này cho code/test).</summary>
        public void Configure(Sprite[] frames, float[] frameDurations, int cueFrame)
        {
            _frames = frames ?? Array.Empty<Sprite>();
            _frameDurations = frameDurations ?? Array.Empty<float>();
            _cueFrame = cueFrame;
        }

        // 8. Private methods
        private void Refresh()
        {
            int frame = FlipbookTimeline.FrameAt(_frameDurations, _elapsed);

            // Frame cue có thể bị nhảy qua khi khung hình chậm — vẫn phát cue một lần.
            if (!_hasCued && _cueFrame >= 0 && (frame == FlipbookTimeline.Finished || frame >= _cueFrame))
            {
                _hasCued = true;
                Cued?.Invoke(this);
            }

            if (frame == FlipbookTimeline.Finished)
            {
                IsPlaying = false;
                _spriteRenderer.sprite = null;
                Finished?.Invoke(this);
                return;
            }
            if (_fadeOut)
            {
                float duration = Duration;
                ApplyAlpha(duration > 0f ? _startAlpha * (1f - _elapsed / duration) : 0f);
            }
            if (frame != _currentFrame)
            {
                _currentFrame = frame;
                _spriteRenderer.sprite = frame < _frames.Length ? _frames[frame] : null;
            }
        }

        private void ApplyAlpha(float alpha)
        {
            Color color = _spriteRenderer.color;
            color.a = Mathf.Clamp01(alpha);
            _spriteRenderer.color = color;
        }
    }
}

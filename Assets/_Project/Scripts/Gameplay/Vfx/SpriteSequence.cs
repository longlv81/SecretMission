using System;
using UnityEngine;

namespace SecretMission.Gameplay.Vfx
{
    /// <summary>
    /// Hiệu ứng nhiều lớp chạy theo một dòng thời gian (vd. Gama no Jutsu: khói triệu hồi → cóc rơi xuống → sóng chấn
    /// động → khói tan — <c>Prefabs/VFX/Jutsu_Gama.prefab</c>, dựng bởi menu Build Player Animations (5.1) từ
    /// <c>Player_Ninja_Redesign_Gameplay.json</c>). Đặt ở gốc scene, không đi theo nhân vật; lật trái bằng scale x âm
    /// nên mọi lớp + vị trí lớp lật cùng nhau. Có một mốc <see cref="Cued"/> (vd. cóc chạm đất → gây sát thương).
    /// Dùng <see cref="Time.deltaTime"/> → Hit-Stop / pause cũng làm hiệu ứng khựng theo.
    /// </summary>
    public sealed class SpriteSequence : MonoBehaviour
    {
        // 2. Serialized fields
        [SerializeField] private SpriteSequenceLayer[] _layers = Array.Empty<SpriteSequenceLayer>();

        [Tooltip("Tổng thời lượng (s); hết thì tắt GameObject.")]
        [SerializeField, Min(0f)] private float _duration = 1f;

        [Tooltip("Mốc phát event Cued (s). Âm = không có.")]
        [SerializeField] private float _cueTime = -1f;

        // 3. Private fields
        private float _elapsed;
        private bool _hasCued;

        // 4. Properties
        public bool IsPlaying { get; private set; }

        // 5. Events
        /// <summary>Tới <c>_cueTime</c> — tham số là chính hiệu ứng (lấy vị trí, hướng).</summary>
        public event Action<SpriteSequence> Cued;

        public event Action<SpriteSequence> Finished;

        // 6. Unity lifecycle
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
        /// <summary>Đặt tại <paramref name="position"/> (world), quay theo <paramref name="facing"/> và phát từ đầu.</summary>
        public void Play(Vector2 position, int facing)
        {
            gameObject.SetActive(true);
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (facing < 0 ? -1f : 1f);
            transform.localScale = scale;
            _elapsed = 0f;
            _hasCued = false;
            IsPlaying = true;
            Refresh();
        }

        /// <summary>Dừng ngay, ẩn mọi lớp (chủ thể bị hủy / đổi màn).</summary>
        public void Stop()
        {
            IsPlaying = false;
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].Hide();
            }
            gameObject.SetActive(false);
        }

        public void Configure(SpriteSequenceLayer[] layers, float duration, float cueTime)
        {
            _layers = layers ?? Array.Empty<SpriteSequenceLayer>();
            _duration = duration;
            _cueTime = cueTime;
        }

        // 8. Private methods
        private void Refresh()
        {
            if (!_hasCued && _cueTime >= 0f && _elapsed >= _cueTime)
            {
                _hasCued = true;
                Cued?.Invoke(this);
            }
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].Apply(_elapsed);
            }
            if (_elapsed >= _duration)
            {
                Stop();
                Finished?.Invoke(this);
            }
        }
    }
}

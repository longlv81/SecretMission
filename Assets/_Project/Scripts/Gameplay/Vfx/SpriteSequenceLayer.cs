using System;
using UnityEngine;

namespace SecretMission.Gameplay.Vfx
{
    /// <summary>
    /// Một lớp của <see cref="SpriteSequence"/>: SpriteRenderer con chạy dải frame bắt đầu ở <see cref="StartTime"/>,
    /// có thể di chuyển theo các key (thời điểm, vị trí cục bộ) — vd. cóc Gama rơi từ trên xuống.
    /// </summary>
    [Serializable]
    public sealed class SpriteSequenceLayer
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite[] _frames = Array.Empty<Sprite>();
        [SerializeField] private float[] _frameDurations = Array.Empty<float>();

        [Tooltip("Thời điểm lớp này bắt đầu (s, tính từ lúc Play).")]
        [SerializeField, Min(0f)] private float _startTime;

        [Tooltip("(thời điểm s tính từ lúc Play, x, y unit cục bộ) — nội suy tuyến tính. Trống = đứng yên.")]
        [SerializeField] private Vector3[] _motionKeys = Array.Empty<Vector3>();

        public SpriteSequenceLayer()
        {
        }

        public SpriteSequenceLayer(SpriteRenderer renderer, Sprite[] frames, float[] frameDurations, float startTime,
            Vector3[] motionKeys)
        {
            _renderer = renderer;
            _frames = frames ?? Array.Empty<Sprite>();
            _frameDurations = frameDurations ?? Array.Empty<float>();
            _startTime = startTime;
            _motionKeys = motionKeys ?? Array.Empty<Vector3>();
        }

        public SpriteRenderer Renderer => _renderer;
        public float StartTime => _startTime;
        public float EndTime => _startTime + FlipbookTimeline.TotalDuration(_frameDurations);

        /// <summary>Hiện frame đúng thời điểm <paramref name="time"/> (s từ lúc Play); ngoài khoảng thì ẩn.</summary>
        public void Apply(float time)
        {
            if (_renderer == null)
            {
                return;
            }
            int frame = time < _startTime ? FlipbookTimeline.Finished : FlipbookTimeline.FrameAt(_frameDurations, time - _startTime);
            bool isVisible = frame != FlipbookTimeline.Finished && frame < _frames.Length;
            _renderer.enabled = isVisible;
            if (!isVisible)
            {
                return;
            }
            _renderer.sprite = _frames[frame];
            if (_motionKeys.Length > 0)
            {
                _renderer.transform.localPosition = Sample(_motionKeys, time);
            }
        }

        public void Hide()
        {
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        /// <summary>Vị trí nội suy tuyến tính tại <paramref name="time"/>, kẹp ở key đầu / cuối.</summary>
        public static Vector2 Sample(Vector3[] keys, float time)
        {
            if (keys == null || keys.Length == 0)
            {
                return Vector2.zero;
            }
            if (time <= keys[0].x)
            {
                return new Vector2(keys[0].y, keys[0].z);
            }
            for (int i = 1; i < keys.Length; i++)
            {
                if (time <= keys[i].x)
                {
                    Vector3 a = keys[i - 1];
                    Vector3 b = keys[i];
                    float t = b.x > a.x ? (time - a.x) / (b.x - a.x) : 1f;
                    return new Vector2(Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.z, b.z, t));
                }
            }
            Vector3 last = keys[^1];
            return new Vector2(last.y, last.z);
        }
    }
}

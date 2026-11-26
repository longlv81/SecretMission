using UnityEngine;

namespace SecretMission.Core.Audio
{
    /// <summary>
    /// Một lớp âm nền lặp (nhạc hoặc ambience) với 2 AudioSource để crossfade khi đổi track.
    /// Track mới trùng clip đang phát thì giữ nguyên (vd. Restart Stage không ngắt nhạc).
    /// Thời gian fade tính bằng thời gian thật — Pause (timeScale 0) và Hit-Stop không làm kẹt fade.
    /// </summary>
    public sealed class LoopingTrack
    {
        // 3. Private fields
        private readonly AudioSource[] _sources = new AudioSource[2];
        private readonly float[] _weights = new float[2];
        private readonly float[] _mixVolumes = new float[2];
        private int _current;
        private float _fadeTime;
        private float _settingVolume = 1f;

        public LoopingTrack(GameObject host, string name)
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                var child = new GameObject($"{name}_{(char)('A' + i)}");
                child.transform.SetParent(host.transform, false);
                AudioSource source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f; // âm nền 2D, không phụ thuộc vị trí camera
                source.volume = 0f;
                _sources[i] = source;
            }
        }

        // 4. Properties
        public AudioClip CurrentClip => _sources[_current].clip;

        // 7. Public methods

        /// <summary>Chuyển sang <paramref name="clip"/> (null = tắt dần) với mức trộn <paramref name="mixVolume"/>.</summary>
        public void CrossfadeTo(AudioClip clip, float mixVolume, float fadeTime)
        {
            _fadeTime = Mathf.Max(0f, fadeTime);
            AudioSource active = _sources[_current];
            if (clip != null && active.clip == clip && active.isPlaying)
            {
                _mixVolumes[_current] = mixVolume;
                return;
            }

            _current = 1 - _current;
            AudioSource next = _sources[_current];
            next.Stop();
            next.clip = clip;
            _mixVolumes[_current] = mixVolume;
            _weights[_current] = 0f;
            if (clip != null)
            {
                next.Play();
            }
            if (_fadeTime <= 0f)
            {
                Tick(float.PositiveInfinity);
            }
        }

        /// <summary>Âm lượng người chơi chọn (0..1) cho lớp này.</summary>
        public void SetSettingVolume(float volume)
        {
            _settingVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
        }

        /// <summary>Gọi mỗi frame với thời gian thật.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            float step = _fadeTime <= 0f ? 1f : unscaledDeltaTime / _fadeTime;
            for (int i = 0; i < _sources.Length; i++)
            {
                bool isTarget = i == _current && _sources[i].clip != null;
                _weights[i] = Mathf.MoveTowards(_weights[i], isTarget ? 1f : 0f, step);
                if (!isTarget && _weights[i] <= 0f && _sources[i].isPlaying)
                {
                    _sources[i].Stop();
                    _sources[i].clip = null;
                }
            }
            ApplyVolumes();
        }

        // 8. Private methods
        private void ApplyVolumes()
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                // Bình phương trọng số: crossfade nghe đều hơn tuyến tính ở giữa đoạn fade.
                float w = _weights[i];
                _sources[i].volume = _mixVolumes[i] * _settingVolume * w * (2f - w);
            }
        }
    }
}

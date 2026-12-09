using System;
using UnityEngine;

namespace SecretMission.Core.Audio
{
    /// <summary>
    /// Âm thanh nền của một scene: một bản nhạc (BGM) + một lớp môi trường (gió, dế, chuông...).
    /// Mỗi lớp có thể để trống. Âm lượng ở đây là mức trộn gốc — còn nhân với cài đặt người chơi.
    /// </summary>
    [Serializable]
    public struct SceneAmbience
    {
        // 2. Serialized fields
        [Tooltip("Tên scene (không có đuôi .unity), vd. Stage_01_CastleGate.")]
        [SerializeField] private string _sceneName;

        [SerializeField] private AudioClip _music;
        [SerializeField, Range(0f, 1f)] private float _musicVolume;

        [SerializeField] private AudioClip _ambience;
        [SerializeField, Range(0f, 1f)] private float _ambienceVolume;

        public SceneAmbience(string sceneName, AudioClip music, float musicVolume, AudioClip ambience, float ambienceVolume)
        {
            _sceneName = sceneName;
            _music = music;
            _musicVolume = Mathf.Clamp01(musicVolume);
            _ambience = ambience;
            _ambienceVolume = Mathf.Clamp01(ambienceVolume);
        }

        // 4. Properties
        public string SceneName => _sceneName;
        public AudioClip Music => _music;
        public float MusicVolume => _musicVolume;
        public AudioClip Ambience => _ambience;
        public float AmbienceVolume => _ambienceVolume;
    }
}

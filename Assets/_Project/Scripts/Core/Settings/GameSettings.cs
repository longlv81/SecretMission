using System;
using UnityEngine;

namespace SecretMission.Core.Settings
{
    /// <summary>
    /// Cài đặt của người chơi trên máy này (âm lượng, phím đã đổi, ngôn ngữ). Lưu bằng PlayerPrefs qua
    /// <see cref="SettingsStore"/> — tách khỏi file save tiến trình để "New Game" không xóa cài đặt.
    /// </summary>
    [Serializable]
    public struct GameSettings
    {
        // 1. Constants
        public const float DefaultVolume = 1f;

        // 2. Fields (struct dữ liệu thuần, mỗi giá trị 0..1)
        [SerializeField, Range(0f, 1f)] private float _masterVolume;
        [SerializeField, Range(0f, 1f)] private float _bgmVolume;
        [SerializeField, Range(0f, 1f)] private float _sfxVolume;
        [SerializeField, Range(0f, 1f)] private float _ambienceVolume;
        [SerializeField] private string _bindingOverridesJson;
        [SerializeField] private string _languageCode;

        // 4. Properties
        public static GameSettings Default => new GameSettings
        {
            _masterVolume = DefaultVolume,
            _bgmVolume = DefaultVolume,
            _sfxVolume = DefaultVolume,
            _ambienceVolume = DefaultVolume,
            _bindingOverridesJson = string.Empty,
            _languageCode = string.Empty,
        };

        public float MasterVolume
        {
            get => _masterVolume;
            set => _masterVolume = Mathf.Clamp01(value);
        }

        public float BgmVolume
        {
            get => _bgmVolume;
            set => _bgmVolume = Mathf.Clamp01(value);
        }

        public float SfxVolume
        {
            get => _sfxVolume;
            set => _sfxVolume = Mathf.Clamp01(value);
        }

        public float AmbienceVolume
        {
            get => _ambienceVolume;
            set => _ambienceVolume = Mathf.Clamp01(value);
        }

        /// <summary>
        /// Kết quả <c>InputActionAsset.SaveBindingOverridesAsJson()</c> — dùng cho màn đổi phím (roadmap 6.5).
        /// </summary>
        public string BindingOverridesJson
        {
            get => _bindingOverridesJson ?? string.Empty;
            set => _bindingOverridesJson = value ?? string.Empty;
        }

        /// <summary>
        /// Mã ngôn ngữ UI ("en" / "vi", xem <c>Localizer</c>). Rỗng = chưa chọn → theo ngôn ngữ hệ điều hành.
        /// </summary>
        public string LanguageCode
        {
            get => _languageCode ?? string.Empty;
            set => _languageCode = value ?? string.Empty;
        }
    }
}

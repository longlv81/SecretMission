using UnityEngine;

namespace SecretMission.Core.Settings
{
    /// <summary>
    /// Đọc/ghi <see cref="GameSettings"/> bằng PlayerPrefs. Chỉ dùng cho cài đặt —
    /// tiến trình chơi luôn nằm trong file JSON của <c>SaveManager</c>.
    /// </summary>
    public sealed class SettingsStore
    {
        // 1. Constants
        public const string DefaultKeyPrefix = "SecretMission.Settings.";

        private const string MasterVolumeKey = "MasterVolume";
        private const string BgmVolumeKey = "BgmVolume";
        private const string SfxVolumeKey = "SfxVolume";
        private const string AmbienceVolumeKey = "AmbienceVolume";
        private const string BindingOverridesKey = "BindingOverrides";
        private const string LanguageKey = "Language";

        // 3. Private fields
        private readonly string _keyPrefix;

        /// <param name="keyPrefix">Tiền tố khóa PlayerPrefs; test dùng tiền tố riêng để không đụng cài đặt thật.</param>
        public SettingsStore(string keyPrefix = DefaultKeyPrefix)
        {
            _keyPrefix = keyPrefix ?? string.Empty;
        }

        // 7. Public methods
        public GameSettings Load()
        {
            GameSettings defaults = GameSettings.Default;
            return new GameSettings
            {
                MasterVolume = PlayerPrefs.GetFloat(Key(MasterVolumeKey), defaults.MasterVolume),
                BgmVolume = PlayerPrefs.GetFloat(Key(BgmVolumeKey), defaults.BgmVolume),
                SfxVolume = PlayerPrefs.GetFloat(Key(SfxVolumeKey), defaults.SfxVolume),
                AmbienceVolume = PlayerPrefs.GetFloat(Key(AmbienceVolumeKey), defaults.AmbienceVolume),
                BindingOverridesJson = PlayerPrefs.GetString(Key(BindingOverridesKey), defaults.BindingOverridesJson),
                LanguageCode = PlayerPrefs.GetString(Key(LanguageKey), defaults.LanguageCode),
            };
        }

        public void Save(GameSettings settings)
        {
            PlayerPrefs.SetFloat(Key(MasterVolumeKey), settings.MasterVolume);
            PlayerPrefs.SetFloat(Key(BgmVolumeKey), settings.BgmVolume);
            PlayerPrefs.SetFloat(Key(SfxVolumeKey), settings.SfxVolume);
            PlayerPrefs.SetFloat(Key(AmbienceVolumeKey), settings.AmbienceVolume);
            PlayerPrefs.SetString(Key(BindingOverridesKey), settings.BindingOverridesJson);
            PlayerPrefs.SetString(Key(LanguageKey), settings.LanguageCode);
            PlayerPrefs.Save();
        }

        /// <summary>Xóa mọi khóa của store này → lần <see cref="Load"/> sau trả về mặc định.</summary>
        public void Reset()
        {
            PlayerPrefs.DeleteKey(Key(MasterVolumeKey));
            PlayerPrefs.DeleteKey(Key(BgmVolumeKey));
            PlayerPrefs.DeleteKey(Key(SfxVolumeKey));
            PlayerPrefs.DeleteKey(Key(AmbienceVolumeKey));
            PlayerPrefs.DeleteKey(Key(BindingOverridesKey));
            PlayerPrefs.DeleteKey(Key(LanguageKey));
            PlayerPrefs.Save();
        }

        // 8. Private methods
        private string Key(string name) => _keyPrefix + name;
    }
}

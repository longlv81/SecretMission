using SecretMission.Core.Audio;
using SecretMission.Core.Localization;
using SecretMission.Core.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Bảng Settings (6.2): 4 thanh âm lượng Master / BGM / SFX / Ambience + nút Language (English ⇄ Tiếng Việt), lưu
    /// vào PlayerPrefs qua <see cref="SettingsStore"/> (ngôn ngữ lưu ngay khi đổi, âm lượng khi đóng bảng). Master → <see cref="AudioListener.volume"/>; Music / Ambience →
    /// <see cref="AmbiencePlayer"/> (nghe ngay khi kéo). SFX nối vào Audio Mixer ở Phase 7.1. Đổi phím: Phase 6.5.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        // 2. Serialized fields
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private Slider _bgmSlider;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private Slider _ambienceSlider;
        [SerializeField] private Text _masterValue;
        [SerializeField] private Text _bgmValue;
        [SerializeField] private Text _sfxValue;
        [SerializeField] private Text _ambienceValue;

        [Header("Language")]
        [SerializeField] private Button _languageButton;
        [SerializeField] private Text _languageValue;

        // 3. Private fields
        private SettingsStore _store;
        private GameSettings _settings;

        // 4. Properties
        public Selectable FirstSelectable => _masterSlider;

        private SettingsStore Store => _store ??= new SettingsStore();

        // 6. Unity lifecycle
        private void OnEnable()
        {
            _settings = Store.Load();
            Bind(_masterSlider, _settings.MasterVolume, OnMasterChanged);
            Bind(_bgmSlider, _settings.BgmVolume, OnBgmChanged);
            Bind(_sfxSlider, _settings.SfxVolume, OnSfxChanged);
            Bind(_ambienceSlider, _settings.AmbienceVolume, OnAmbienceChanged);
            if (_languageButton != null)
            {
                _languageButton.onClick.AddListener(CycleLanguage);
            }
            RefreshLabels();
        }

        private void OnDisable()
        {
            Unbind(_masterSlider, OnMasterChanged);
            Unbind(_bgmSlider, OnBgmChanged);
            Unbind(_sfxSlider, OnSfxChanged);
            Unbind(_ambienceSlider, OnAmbienceChanged);
            if (_languageButton != null)
            {
                _languageButton.onClick.RemoveListener(CycleLanguage);
            }
            // Phím đã đổi do ControlsPanel ghi riêng — lấy bản mới nhất để không ghi đè bằng bản cũ.
            _settings.BindingOverridesJson = Store.Load().BindingOverridesJson;
            Store.Save(_settings);
        }

        // 7. Public methods

        /// <summary>Đọc cài đặt đã lưu và áp âm lượng (gọi khi vào Main Menu, kể cả khi bảng đang ẩn).</summary>
        public void ApplySaved()
        {
            _settings = Store.Load();
            Apply(_settings);
        }

        public static void Apply(GameSettings settings)
        {
            AudioListener.volume = settings.MasterVolume;
            AmbiencePlayer.ApplySettings(settings);
        }

        // 8. Private methods

        /// <summary>
        /// Nút Language: chuyển sang ngôn ngữ kế tiếp, áp ngay cho mọi chữ đang hiện (LocalizedText nghe
        /// <see cref="Localizer.LanguageChanged"/>) và lưu PlayerPrefs luôn — thoát game ngay vẫn giữ lựa chọn.
        /// </summary>
        private void CycleLanguage()
        {
            string next = Localizer.Next(Localizer.Current);
            _settings.LanguageCode = next;
            Localizer.SetLanguage(next);
            GameSettings saved = Store.Load();
            saved.LanguageCode = next;
            Store.Save(saved);
            RefreshLabels();
        }

        private void OnMasterChanged(float value)
        {
            _settings.MasterVolume = value;
            Apply(_settings);
            RefreshLabels();
        }

        private void OnBgmChanged(float value)
        {
            _settings.BgmVolume = value;
            Apply(_settings);
            RefreshLabels();
        }

        private void OnSfxChanged(float value)
        {
            _settings.SfxVolume = value;
            RefreshLabels();
        }

        private void OnAmbienceChanged(float value)
        {
            _settings.AmbienceVolume = value;
            Apply(_settings);
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            SetText(_masterValue, _settings.MasterVolume);
            SetText(_bgmValue, _settings.BgmVolume);
            SetText(_sfxValue, _settings.SfxVolume);
            SetText(_ambienceValue, _settings.AmbienceVolume);
            if (_languageValue != null)
            {
                // Tên ngôn ngữ viết bằng chính ngôn ngữ đó ("English" / "Tiếng Việt") — không dịch.
                _languageValue.text = Localizer.NativeName(Localizer.Current);
            }
        }

        private static void SetText(Text label, float value)
        {
            if (label != null)
            {
                label.text = MenuRules.Percent(value);
            }
        }

        private static void Bind(Slider slider, float value, UnityEngine.Events.UnityAction<float> handler)
        {
            if (slider == null)
            {
                return;
            }
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(handler);
        }

        private static void Unbind(Slider slider, UnityEngine.Events.UnityAction<float> handler)
        {
            if (slider != null)
            {
                slider.onValueChanged.RemoveListener(handler);
            }
        }
    }
}

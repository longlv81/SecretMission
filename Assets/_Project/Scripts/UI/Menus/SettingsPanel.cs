using SecretMission.Core.Audio;
using SecretMission.Core.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Bảng Settings (6.2): 4 thanh âm lượng Master / BGM / SFX / Ambience, lưu vào PlayerPrefs qua
    /// <see cref="SettingsStore"/> khi đóng bảng. Master → <see cref="AudioListener.volume"/>; Music / Ambience →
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
            RefreshLabels();
        }

        private void OnDisable()
        {
            Unbind(_masterSlider, OnMasterChanged);
            Unbind(_bgmSlider, OnBgmChanged);
            Unbind(_sfxSlider, OnSfxChanged);
            Unbind(_ambienceSlider, OnAmbienceChanged);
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

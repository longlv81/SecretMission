using NUnit.Framework;
using SecretMission.Core.Settings;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// <see cref="GameSettings"/> + <see cref="SettingsStore"/> (PlayerPrefs). Dùng tiền tố khóa riêng
    /// để không ghi đè cài đặt thật của máy chạy test.
    /// </summary>
    public sealed class GameSettingsTests
    {
        private const string TestPrefix = "SecretMission.Tests.Settings.";

        private SettingsStore _store;

        [SetUp]
        public void SetUp()
        {
            _store = new SettingsStore(TestPrefix);
            _store.Reset();
        }

        [TearDown]
        public void TearDown() => _store.Reset();

        [Test]
        public void Volumes_AreClampedToZeroOne()
        {
            GameSettings settings = GameSettings.Default;

            settings.MasterVolume = 3f;
            settings.SfxVolume = -1f;

            Assert.AreEqual(1f, settings.MasterVolume);
            Assert.AreEqual(0f, settings.SfxVolume);
        }

        [Test]
        public void Load_WithNothingStored_ReturnsDefaults()
        {
            GameSettings settings = _store.Load();

            Assert.AreEqual(GameSettings.DefaultVolume, settings.MasterVolume);
            Assert.AreEqual(GameSettings.DefaultVolume, settings.BgmVolume);
            Assert.AreEqual(string.Empty, settings.BindingOverridesJson);
        }

        [Test]
        public void Save_ThenLoad_RoundTrips()
        {
            GameSettings settings = GameSettings.Default;
            settings.BgmVolume = 0.25f;
            settings.AmbienceVolume = 0.5f;
            settings.BindingOverridesJson = "{\"bindings\":[]}";

            _store.Save(settings);
            GameSettings loaded = _store.Load();

            Assert.AreEqual(0.25f, loaded.BgmVolume, 1e-5f);
            Assert.AreEqual(0.5f, loaded.AmbienceVolume, 1e-5f);
            Assert.AreEqual("{\"bindings\":[]}", loaded.BindingOverridesJson);
        }
    }
}

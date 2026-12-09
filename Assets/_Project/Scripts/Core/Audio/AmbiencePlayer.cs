using SecretMission.Core.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretMission.Core.Audio
{
    /// <summary>
    /// Phát nhạc nền + âm thanh môi trường lặp theo scene đang mở (bảng <see cref="SceneAmbienceCatalogSO"/>),
    /// crossfade khi đổi scene. Âm lượng = mức trộn trong bảng × cài đặt Music / Ambience (PlayerPrefs qua
    /// <see cref="SettingsStore"/>); Master đã áp qua <see cref="AudioListener.volume"/>.
    /// Tự tạo khi game chạy (không cần đặt vào Bootstrap) và sống qua mọi scene. Khi có
    /// AudioManager + Audio Mixer (7.1), chuyển hai lớp này vào nhóm BGM / Ambience của mixer.
    /// </summary>
    public sealed class AmbiencePlayer : Singleton<AmbiencePlayer>
    {
        // 1. Constants
        /// <summary>Đường dẫn trong Resources: <c>Data/Audio/Resources/SceneAmbienceCatalog.asset</c>.</summary>
        public const string CatalogResourcePath = "SceneAmbienceCatalog";

        // 2. Serialized fields
        [SerializeField] private SceneAmbienceCatalogSO _catalog;

        // 3. Private fields
        private LoopingTrack _music;
        private LoopingTrack _ambience;

        // 4. Properties
        public string CurrentSceneName { get; private set; }

        // 6. Unity lifecycle
        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
            {
                return;
            }
            _music = new LoopingTrack(gameObject, "Music");
            _ambience = new LoopingTrack(gameObject, "Ambience");
            ApplySettings(new SettingsStore().Load());
        }

        private void OnEnable() => SceneManager.activeSceneChanged += OnActiveSceneChanged;

        private void Start() => PlayFor(SceneManager.GetActiveScene().name);

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _music?.Tick(dt);
            _ambience?.Tick(dt);
        }

        private void OnDisable() => SceneManager.activeSceneChanged -= OnActiveSceneChanged;

        // 7. Public methods

        /// <summary>Áp âm lượng Music / Ambience người chơi chọn (gọi từ Settings khi kéo thanh trượt).</summary>
        public static void ApplySettings(GameSettings settings)
        {
            if (!HasInstance || Instance._music == null)
            {
                return;
            }
            Instance._music.SetSettingVolume(settings.BgmVolume);
            Instance._ambience.SetSettingVolume(settings.AmbienceVolume);
        }

        /// <summary>Chuyển sang track của <paramref name="sceneName"/>; scene không có trong bảng → tắt dần.</summary>
        public void PlayFor(string sceneName)
        {
            if (_catalog == null || sceneName == CurrentSceneName)
            {
                return;
            }
            CurrentSceneName = sceneName;
            float fade = _catalog.CrossfadeTime;
            if (_catalog.TryGet(sceneName, out SceneAmbience entry))
            {
                _music.CrossfadeTo(entry.Music, entry.MusicVolume, fade);
                _ambience.CrossfadeTo(entry.Ambience, entry.AmbienceVolume, fade);
            }
            else
            {
                _music.CrossfadeTo(null, 0f, fade);
                _ambience.CrossfadeTo(null, 0f, fade);
            }
        }

        // 8. Private methods
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateOnStartup()
        {
            if (HasInstance)
            {
                return;
            }
            var catalog = Resources.Load<SceneAmbienceCatalogSO>(CatalogResourcePath);
            if (catalog == null)
            {
                GameLog.Warning($"Audio: không tìm thấy Resources/{CatalogResourcePath} → không có nhạc nền.");
                return;
            }
            // Tạo object ở trạng thái tắt để gán bảng trước khi Awake/Start chạy.
            var host = new GameObject(nameof(AmbiencePlayer));
            host.SetActive(false);
            host.AddComponent<AmbiencePlayer>()._catalog = catalog;
            host.SetActive(true);
        }

        private void OnActiveSceneChanged(Scene previous, Scene next) => PlayFor(next.name);
    }
}

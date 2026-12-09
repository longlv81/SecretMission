using System.Linq;
using SecretMission.Core;
using SecretMission.Core.Events;
using SecretMission.Core.Localization;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Enemies.Bosses;
using SecretMission.Gameplay.Items;
using SecretMission.Gameplay.Level;
using SecretMission.Gameplay.Player;
using SecretMission.UI;
using SecretMission.UI.Hud;
using SecretMission.UI.Menus;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Phase 6.1 + 6.2 + 6.3: dựng HUD, Pause Menu và màn Game Over.
    /// <list type="number">
    /// <item>Tạo kênh sự kiện trong <c>Data/Events/</c> (chỉ khi chưa có): OnPlayerHealthChanged, OnPlayerStaminaChanged,
    /// OnCoinsChanged, OnObjectiveProgressChanged, OnLevelCompleted, OnPlayerLivesChanged, OnGameOver, OnBossHealthChanged,
    /// OnBossEncounterChanged, OnBossPhaseChanged.</item>
    /// <item>Nối kênh vào <c>Player.prefab</c> (<see cref="Health"/>, <see cref="PlayerController"/>, <see cref="CoinPurse"/>).</item>
    /// <item>Dựng <c>Prefabs/UI/HUD_Canvas.prefab</c> + <c>PauseMenu_Canvas.prefab</c> + <c>GameOver_Canvas.prefab</c> bằng uGUI, art từ
    /// <c>Art/UI/</c> (<c>python3 Tools/ArtGen/edo_ui.py</c>).</item>
    /// <item>Đặt 3 canvas vào <c>--- UI ---</c> của scene, EventSystem (Input System UI module) vào <c>--- SYSTEMS ---</c>,
    /// nối kênh vào <see cref="LevelManager"/> và <see cref="StageRespawner"/>.</item>
    /// </list>
    /// <see cref="StageLayoutBuilder"/> gọi <see cref="AddToScene"/> mỗi lần dựng stage → Build All Stages là đủ.
    /// </summary>
    internal static class HudSetup
    {
        // ───────────────────────────── Paths ─────────────────────────────
        private const string MenuPath = "SecretMission/Setup/Build HUD + Pause Menu (6.1, 6.2)";
        private const string EventsFolder = "Assets/_Project/Data/Events";
        internal const string UiPrefabFolder = "Assets/_Project/Prefabs/UI";
        private const string HudPrefabPath = UiPrefabFolder + "/HUD_Canvas.prefab";
        private const string PausePrefabPath = UiPrefabFolder + "/PauseMenu_Canvas.prefab";
        private const string GameOverPrefabPath = UiPrefabFolder + "/GameOver_Canvas.prefab";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        internal const string InputReaderPath = "Assets/_Project/Input/InputReader_Main.asset";
        private const string UiArtFolder = "Assets/_Project/Art/UI";
        private const string KobanSpritePath = "Assets/_Project/Art/Items/Item_Koban.png";
        /// <summary>Font pixel dự án — sinh bởi <c>python3 Tools/ArtGen/edo_font.py</c> (1 em = 8 px).</summary>
        private const string PixelFontPath = UiArtFolder + "/Font_EdoPixel.ttf";
        private const string FallbackFontName = "LegacyRuntime.ttf";

        private const string HealthChannelName = "OnPlayerHealthChanged";
        private const string StaminaChannelName = "OnPlayerStaminaChanged";
        private const string KiChannelName = "OnPlayerKiChanged";
        private const string SealsChannelName = "OnPlayerSealsChanged";
        private const string CoinsChannelName = "OnCoinsChanged";
        private const string ObjectiveChannelName = "OnObjectiveProgressChanged";
        private const string LevelCompletedChannelName = "OnLevelCompleted";
        private const string LivesChannelName = "OnPlayerLivesChanged";
        private const string GameOverChannelName = "OnGameOver";
        private const string BossHealthChannelName = "OnBossHealthChanged";
        private const string BossEncounterChannelName = "OnBossEncounterChanged";
        private const string BossPhaseChannelName = "OnBossPhaseChanged";
        private const string ScrollFoundChannelName = "OnScrollFound";
        private const float ScrollToastWidth = 150f;

        internal const string SystemsSeparator = "--- SYSTEMS ---";
        internal const string UiSeparator = "--- UI ---";
        private const string HudName = "HUD_Canvas";
        private const string PauseName = "PauseMenu_Canvas";
        private const string GameOverName = "GameOver_Canvas";
        private const string EventSystemName = "EventSystem";

        // ───────────────────────────── Layout (pixel của Reference Resolution 480×270) ─────────────────────────────
        private static readonly Vector2 ReferenceResolution = new(480f, 270f);
        private const float ReferencePixelsPerUnit = 16f;   // = PPU sprite UI → 1 pixel art = 1 pixel tham chiếu
        private const float Margin = 6f;
        private const float HealthBarWidth = 80f;
        private const float StaminaBarWidth = 60f;
        private const float KiBarWidth = 60f;

        /// <summary>Số ô ấn trên HUD = chuỗi ấn dài nhất (Kuji-kiri ↑↓←→).</summary>
        private const int SealSlotCount = 4;
        private const float SealSlotSize = 14f;
        private const float SealSlotGap = 2f;
        private const float BossBarWidth = 220f;
        private const float BossBarBottom = 14f;
        internal const float BarHeight = 8f;
        internal const float BarInset = 2f;
        private const int HudSortingOrder = 10;
        private const int PauseSortingOrder = 20;
        private const int GameOverSortingOrder = 25;
        // Cỡ chữ là bội của lưới font pixel (1 em = 8 px): 8 = 1 pixel font / pixel tham chiếu, 12 = 1.5
        // (6 px màn hình ở 1080p — vẫn nguyên ô). Cỡ lẻ khác làm ô pixel to nhỏ không đều.
        internal const int SmallFontSize = 8;
        internal const int TitleFontSize = 12;
        internal const int BannerFontSize = 12;

        internal static readonly Color Paper = new(0.91f, 0.86f, 0.73f);
        internal static readonly Color Ink = new(0.08f, 0.07f, 0.11f);
        internal static readonly Color Vermilion = new(0.85f, 0.24f, 0.16f);
        internal static readonly Color Matcha = new(0.55f, 0.72f, 0.30f);
        internal static readonly Color Ai = new(0.36f, 0.45f, 0.86f);
        internal static readonly Color Dim = new(0f, 0f, 0f, 0.55f);
        internal static readonly Color ButtonSelected = new(1f, 0.85f, 0.5f);

        private static bool _warnedMissingFont;

        internal sealed class Channels
        {
            public IntIntEventChannelSO Health;
            public IntIntEventChannelSO Stamina;
            public IntIntEventChannelSO Ki;
            public StringEventChannelSO Seals;
            public IntEventChannelSO Coins;
            public IntIntEventChannelSO Objective;
            public VoidEventChannelSO LevelCompleted;
            public IntIntEventChannelSO Lives;
            public VoidEventChannelSO GameOver;
            public IntIntEventChannelSO BossHealth;
            public StringEventChannelSO BossEncounter;
            public IntEventChannelSO BossPhase;
            public StringEventChannelSO ScrollFound;
        }

        // ───────────────────────────── Entry points ─────────────────────────────

        [MenuItem(MenuPath, priority = 60)]
        private static void Run()
        {
            Channels channels = EnsureChannels();
            WirePlayerPrefab(channels);
            BuildPrefabs(channels);

            Scene scene = SceneManager.GetActiveScene();
            LevelManager manager = Object.FindAnyObjectByType<LevelManager>();
            if (manager == null)
            {
                // HUD / Pause / Game Over chỉ thuộc về stage. Chạy menu này khi đang mở MainMenu (hay Bootstrap)
                // từng làm thanh máu + khung Game Over hiện ở màn hình chính → chỉ dựng lại prefab, không đặt vào scene.
                RemoveFromScene(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.LogWarning($"[SecretMission] '{scene.name}' không có LevelManager (không phải stage) — đã dựng lại " +
                                 "prefab HUD / Pause / Game Over nhưng không đặt vào scene. Mở một Stage rồi chạy lại, " +
                                 "hoặc chạy SecretMission ▸ Level ▸ Build All Stages.");
                return;
            }
            AddToScene(scene, manager);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SecretMission] ✔ Phase 6.1–6.3: HUD + Pause Menu + Game Over → {scene.name}. Stage khác: chạy " +
                      "SecretMission ▸ Level ▸ Build All Stages.");
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Dựng lại HUD / Pause / Game Over từ code hiện tại (font, bố cục mới). Build All Stages gọi trước khi dựng stage.</summary>
        internal static void RebuildPrefabs()
        {
            Channels channels = EnsureChannels();
            WirePlayerPrefab(channels);
            BuildPrefabs(channels);
        }

        /// <summary>
        /// Đặt HUD + Pause Menu + Game Over vào scene (tạo kênh / prefab nếu thiếu, không lưu scene).
        /// <paramref name="manager"/> có thể null (scene không phải stage). <see cref="StageRespawner"/> trong scene (nếu có)
        /// được nối kênh số mạng + Game Over.
        /// </summary>
        internal static void AddToScene(Scene scene, LevelManager manager)
        {
            Channels channels = EnsureChannels();
            // Thiếu prefab Game Over = prefab HUD cũ (trước 6.3, chưa có số mạng) → dựng lại cả bộ.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPrefabPath) == null)
            {
                WirePlayerPrefab(channels);
                BuildPrefabs(channels);
            }

            Transform uiRoot = FindOrCreateRoot(scene, UiSeparator);
            ReplaceInstance(scene, uiRoot, HudName, HudPrefabPath);
            ReplaceInstance(scene, uiRoot, PauseName, PausePrefabPath);
            ReplaceInstance(scene, uiRoot, GameOverName, GameOverPrefabPath);
            EnsureEventSystem(scene);

            if (manager != null)
            {
                SetReference(manager, "_levelCompletedChannel", channels.LevelCompleted);
                SetReference(manager, "_objectiveProgressChannel", channels.Objective);
            }
            StageRespawner respawner = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<StageRespawner>(true))
                .FirstOrDefault(found => found != null);
            if (respawner != null)
            {
                SetReference(respawner, "_livesChangedChannel", channels.Lives);
                SetReference(respawner, "_gameOverChannel", channels.GameOver);
            }
            foreach (KagemushaBoss boss in scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<KagemushaBoss>(true)))
            {
                SetReference(boss, "_healthChannel", channels.BossHealth);
                SetReference(boss, "_encounterChannel", channels.BossEncounter);
                SetReference(boss, "_phaseChannel", channels.BossPhase);
            }
        }

        /// <summary>
        /// Gỡ HUD + Pause Menu + Game Over khỏi scene không phải stage (MainMenu, Bootstrap) — không lưu scene.
        /// Trả về true nếu đã gỡ ít nhất một canvas.
        /// </summary>
        internal static bool RemoveFromScene(Scene scene)
        {
            var stray = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == HudName || t.name == PauseName || t.name == GameOverName)
                .Select(t => t.gameObject)
                .ToList();
            foreach (GameObject canvas in stray)
            {
                if (canvas != null)   // canvas lồng trong canvas khác có thể đã bị hủy theo cha
                {
                    Object.DestroyImmediate(canvas);
                }
            }
            return stray.Count > 0;
        }

        // ───────────────────────────── Channels + Player ─────────────────────────────

        internal static Channels EnsureChannels()
        {
            Phase0ProjectSetup.EnsureFolder(EventsFolder);
            return new Channels
            {
                Health = EnsureChannel<IntIntEventChannelSO>(HealthChannelName),
                Stamina = EnsureChannel<IntIntEventChannelSO>(StaminaChannelName),
                Ki = EnsureChannel<IntIntEventChannelSO>(KiChannelName),
                Seals = EnsureChannel<StringEventChannelSO>(SealsChannelName),
                Coins = EnsureChannel<IntEventChannelSO>(CoinsChannelName),
                Objective = EnsureChannel<IntIntEventChannelSO>(ObjectiveChannelName),
                LevelCompleted = EnsureChannel<VoidEventChannelSO>(LevelCompletedChannelName),
                Lives = EnsureChannel<IntIntEventChannelSO>(LivesChannelName),
                GameOver = EnsureChannel<VoidEventChannelSO>(GameOverChannelName),
                BossHealth = EnsureChannel<IntIntEventChannelSO>(BossHealthChannelName),
                BossEncounter = EnsureChannel<StringEventChannelSO>(BossEncounterChannelName),
                BossPhase = EnsureChannel<IntEventChannelSO>(BossPhaseChannelName),
                ScrollFound = EnsureChannel<StringEventChannelSO>(ScrollFoundChannelName),
            };
        }

        private static T EnsureChannel<T>(string name) where T : ScriptableObject
        {
            string path = $"{EventsFolder}/{name}.asset";
            var channel = AssetDatabase.LoadAssetAtPath<T>(path);
            if (channel != null)
            {
                return channel;
            }
            channel = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(channel, path);
            return channel;
        }

        private static void WirePlayerPrefab(Channels channels)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null)
            {
                Debug.LogWarning($"[SecretMission] Thiếu {PlayerPrefabPath} — HUD không nhận được máu / thể lực / tiền.");
                return;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                SetReference(GetOrAdd<Health>(root), "_healthChangedChannel", channels.Health);
                if (root.TryGetComponent(out PlayerController controller))
                {
                    SetReference(controller, "_staminaChangedChannel", channels.Stamina);
                    SetReference(controller, "_kiChangedChannel", channels.Ki);
                    SetReference(controller, "_sealsChangedChannel", channels.Seals);
                }
                SetReference(GetOrAdd<CoinPurse>(root), "_coinsChangedChannel", channels.Coins);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ───────────────────────────── Prefabs ─────────────────────────────

        private static void BuildPrefabs(Channels channels)
        {
            Phase0ProjectSetup.EnsureFolder(UiPrefabFolder);
            SavePrefab(BuildHud(channels), HudPrefabPath);
            SavePrefab(BuildPauseMenu(), PausePrefabPath);
            SavePrefab(BuildGameOver(channels), GameOverPrefabPath);
        }

        internal static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static GameObject BuildHud(Channels channels)
        {
            GameObject canvas = CreateCanvas(HudName, HudSortingOrder, isInteractive: false);
            Transform root = canvas.transform;

            // Góc trái trên: máu + thể lực
            AddImage(root, "Icon_Health", LoadUiSprite("UI_Icon_Heart"), TopLeft(Margin, Margin), NativeSize);
            Image healthFill = Bar(root, "HealthBar", TopLeft(Margin + 16f, Margin + 2f), HealthBarWidth, Vermilion);
            Text lives = Label(root, "LivesText", "", TopLeft(Margin + 16f + HealthBarWidth + 4f, Margin),
                new Vector2(24f, 12f), TextAnchor.MiddleLeft, SmallFontSize, Paper);
            AddImage(root, "Icon_Stamina", LoadUiSprite("UI_Icon_Dash"), TopLeft(Margin, Margin + 16f), NativeSize);
            Image staminaFill = Bar(root, "StaminaBar", TopLeft(Margin + 16f, Margin + 18f), StaminaBarWidth, Matcha);

            // Thanh Ki (nhẫn thuật) + chuỗi ấn đang kết (^ v < >) bên phải thanh.
            Label(root, "KiLabel", "Ki", TopLeft(Margin, Margin + 30f), new Vector2(16f, 12f), TextAnchor.MiddleLeft,
                SmallFontSize, Paper);
            Image kiFill = Bar(root, "KiBar", TopLeft(Margin + 16f, Margin + 32f), KiBarWidth, Ai);
            // Hàng ô ấn tay (giấy washi + mũi tên mực, UI_Seal_*) — ẩn khi không kết ấn; ô trống = chỗ ấn kế.
            RectTransform sealsGroup = AddRect(root, "Seals", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(Margin + 16f + KiBarWidth + 4f, -(Margin + 29f)),
                new Vector2(SealSlotCount * (SealSlotSize + SealSlotGap) - SealSlotGap, SealSlotSize));
            Sprite sealEmpty = LoadUiSprite("UI_Seal_Empty");
            var sealSlots = new Image[SealSlotCount];
            for (int i = 0; i < SealSlotCount; i++)
            {
                sealSlots[i] = AddImage(sealsGroup, $"Seal_{i + 1}", sealEmpty,
                    TopLeft(i * (SealSlotSize + SealSlotGap), 0f), new Vector2(SealSlotSize, SealSlotSize));
            }
            sealsGroup.gameObject.SetActive(false);

            // Góc phải trên: tiền mon
            RectTransform coinIcon = AddImage(root, "Icon_Koban", AssetDatabase.LoadAssetAtPath<Sprite>(KobanSpritePath),
                TopRight(Margin + 34f, Margin), NativeSize).rectTransform;
            Text coins = Label(root, "CoinsText", "0", TopRight(Margin, Margin), new Vector2(32f, 12f),
                TextAnchor.MiddleRight, SmallFontSize, Paper);
            coinIcon.SetAsLastSibling();

            // Giữa trên: số địch còn lại (màn Purge)
            RectTransform objective = AddRect(root, "Objective", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -Margin), new Vector2(56f, 14f));
            AddImage(objective, "Icon_Ofuda", LoadUiSprite("UI_Icon_Ofuda"),
                new Placement(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero), NativeSize);
            Text objectiveText = Label(objective, "ObjectiveText", "0 / 0",
                new Placement(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero), new Vector2(42f, 12f),
                TextAnchor.MiddleLeft, SmallFontSize, Paper);

            // Giữa màn: băng mực Stage Clear
            RectTransform banner = AddRect(root, "StageClearBanner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 24f), Vector2.zero);
            Image bannerImage = AddImage(banner, "Brush", LoadUiSprite("UI_Banner_Sumi"),
                new Placement(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero), NativeSize);
            Label(banner, "Title", "STAGE CLEAR",
                new Placement(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8f, 0f)),
                new Vector2(130f, 24f), TextAnchor.MiddleCenter, BannerFontSize, Paper);
            CanvasGroup bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.interactable = false;
            bannerGroup.blocksRaycasts = false;
            banner.sizeDelta = bannerImage.rectTransform.sizeDelta;
            banner.gameObject.SetActive(false);

            BuildBossBar(canvas, channels);
            BuildScrollToast(canvas, channels);

            HudView view = canvas.AddComponent<HudView>();
            SetReference(view, "_healthChannel", channels.Health);
            SetReference(view, "_staminaChannel", channels.Stamina);
            SetReference(view, "_kiChannel", channels.Ki);
            SetReference(view, "_sealsChannel", channels.Seals);
            SetReference(view, "_kiFill", kiFill);
            SetReference(view, "_sealsGroup", sealsGroup.gameObject);
            var slotsProperty = new SerializedObject(view);
            SerializedProperty slots = slotsProperty.FindProperty("_sealSlots");
            slots.arraySize = sealSlots.Length;
            for (int i = 0; i < sealSlots.Length; i++)
            {
                slots.GetArrayElementAtIndex(i).objectReferenceValue = sealSlots[i];
            }
            slotsProperty.ApplyModifiedPropertiesWithoutUndo();
            SetReference(view, "_sealUp", LoadUiSprite("UI_Seal_Up"));
            SetReference(view, "_sealDown", LoadUiSprite("UI_Seal_Down"));
            SetReference(view, "_sealLeft", LoadUiSprite("UI_Seal_Left"));
            SetReference(view, "_sealRight", LoadUiSprite("UI_Seal_Right"));
            SetReference(view, "_sealEmpty", sealEmpty);
            SetReference(view, "_coinsChannel", channels.Coins);
            SetReference(view, "_objectiveChannel", channels.Objective);
            SetReference(view, "_levelCompletedChannel", channels.LevelCompleted);
            SetReference(view, "_livesChannel", channels.Lives);
            SetReference(view, "_livesText", lives);
            SetReference(view, "_healthFill", healthFill);
            SetReference(view, "_staminaFill", staminaFill);
            SetReference(view, "_coinsText", coins);
            SetReference(view, "_objectiveGroup", objective.gameObject);
            SetReference(view, "_objectiveText", objectiveText);
            SetReference(view, "_stageClearBanner", bannerGroup);
            return canvas;
        }

        /// <summary>
        /// Dưới thanh máu bên trái: khung washi nhỏ "SCROLL FOUND / tiêu đề / Read it in the Codex" khi nhặt cuộn makimono
        /// (Codex). Không che giữa màn để không cản tầm nhìn khi đang đánh.
        /// </summary>
        private static void BuildScrollToast(GameObject canvas, Channels channels)
        {
            RectTransform group = AddRect(canvas.transform, "ScrollToast", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(Margin, -(Margin + 46f)), new Vector2(ScrollToastWidth, 40f));
            Image paper = group.gameObject.AddComponent<Image>();
            paper.sprite = LoadUiSprite("UI_Panel_Washi");
            paper.type = UnityEngine.UI.Image.Type.Sliced;
            paper.raycastTarget = false;
            AddImage(group, "Icon_Makimono", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Items/Item_Makimono.png"),
                new Placement(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -6f)), NativeSize);
            Text header = Label(group, "Header", "SCROLL FOUND", TopLeft(26f, 4f), new Vector2(ScrollToastWidth - 30f, 10f),
                TextAnchor.MiddleLeft, SmallFontSize, Vermilion);
            Text title = Label(group, "Title", "", TopLeft(26f, 15f), new Vector2(ScrollToastWidth - 30f, 10f),
                TextAnchor.MiddleLeft, SmallFontSize, Ink);
            Text hint = Label(group, "Hint", "", TopLeft(6f, 27f), new Vector2(ScrollToastWidth - 12f, 10f),
                TextAnchor.MiddleLeft, SmallFontSize, Ink);
            CanvasGroup fade = group.gameObject.AddComponent<CanvasGroup>();
            fade.interactable = false;
            fade.blocksRaycasts = false;
            group.gameObject.SetActive(false);

            ScrollToastView view = canvas.AddComponent<ScrollToastView>();
            SetReference(view, "_scrollFoundChannel", channels.ScrollFound);
            SetReference(view, "_group", fade);
            SetReference(view, "_headerText", header);
            SetReference(view, "_titleText", title);
            SetReference(view, "_hintText", hint);
        }

        /// <summary>Đáy giữa: tên boss + phase, thanh máu dài có vệt trắng tụt chậm (Phase 5.6). Ẩn tới khi vào trận boss.</summary>
        private static void BuildBossBar(GameObject canvas, Channels channels)
        {
            RectTransform group = AddRect(canvas.transform, "BossBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, BossBarBottom), new Vector2(BossBarWidth, BarHeight + 14f));
            Text name = Label(group, "BossName", "KAGEMUSHA",
                new Placement(new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero), new Vector2(BossBarWidth - 30f, 12f),
                TextAnchor.MiddleLeft, SmallFontSize, Paper);
            Text phase = Label(group, "BossPhase", "I",
                new Placement(new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero), new Vector2(28f, 12f),
                TextAnchor.MiddleRight, SmallFontSize, Vermilion);
            Image healthFill = Bar(group, "BossHealthBar",
                new Placement(new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero), BossBarWidth, Vermilion);

            // Vệt máu vừa mất: cùng khung, nằm dưới thanh chính.
            RectTransform trailRect = AddRect(healthFill.transform.parent, "Trail", Vector2.zero, Vector2.zero,
                Vector2.zero, Vector2.zero);
            trailRect.anchorMax = Vector2.one;
            trailRect.offsetMin = new Vector2(BarInset, BarInset);
            trailRect.offsetMax = new Vector2(-BarInset, -BarInset);
            trailRect.SetSiblingIndex(healthFill.transform.GetSiblingIndex());
            Image trailFill = trailRect.gameObject.AddComponent<Image>();
            trailFill.raycastTarget = false;
            trailFill.sprite = healthFill.sprite;
            trailFill.color = Paper;
            trailFill.type = UnityEngine.UI.Image.Type.Filled;
            trailFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            trailFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            trailFill.fillAmount = 1f;
            group.gameObject.SetActive(false);

            BossBarView view = canvas.AddComponent<BossBarView>();
            SetReference(view, "_healthChannel", channels.BossHealth);
            SetReference(view, "_encounterChannel", channels.BossEncounter);
            SetReference(view, "_phaseChannel", channels.BossPhase);
            SetReference(view, "_group", group.gameObject);
            SetReference(view, "_healthFill", healthFill);
            SetReference(view, "_trailFill", trailFill);
            SetReference(view, "_nameText", name);
            SetReference(view, "_phaseText", phase);
        }

        private static GameObject BuildPauseMenu()
        {
            GameObject canvas = CreateCanvas(PauseName, PauseSortingOrder, isInteractive: true);

            // Lớp tối phủ màn hình — chặn click xuống game.
            RectTransform panel = AddRect(canvas.transform, "Panel", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.zero);
            panel.anchorMax = Vector2.one;
            panel.gameObject.AddComponent<Image>().color = Dim;

            RectTransform paper = AddRect(panel, "Washi", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(136f, 104f));
            Image paperImage = paper.gameObject.AddComponent<Image>();
            paperImage.sprite = LoadUiSprite("UI_Panel_Washi");
            paperImage.type = UnityEngine.UI.Image.Type.Sliced;

            Label(paper, "Title", "PAUSED", new Placement(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f)), new Vector2(120f, 16f), TextAnchor.MiddleCenter, TitleFontSize, Ink);

            Button resume = MenuButton(paper, "Button_Resume", "Resume", -30f);
            Button restart = MenuButton(paper, "Button_Restart", "Restart Stage", -52f);
            Button mainMenu = MenuButton(paper, "Button_MainMenu", "Main Menu", -74f);
            LinkVertical(resume, restart, mainMenu);

            PauseMenu menu = canvas.AddComponent<PauseMenu>();
            SetReference(menu, "_input", AssetDatabase.LoadAssetAtPath<InputReaderSO>(InputReaderPath));
            SetReference(menu, "_panel", panel.gameObject);
            SetReference(menu, "_resumeButton", resume);
            SetReference(menu, "_restartButton", restart);
            SetReference(menu, "_mainMenuButton", mainMenu);
            return canvas;
        }

        private static GameObject BuildGameOver(Channels channels)
        {
            GameObject canvas = CreateCanvas(GameOverName, GameOverSortingOrder, isInteractive: true);

            RectTransform panel = AddRect(canvas.transform, "Panel", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.zero);
            panel.anchorMax = Vector2.one;
            panel.gameObject.AddComponent<Image>().color = Dim;

            RectTransform paper = AddRect(panel, "Washi", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(136f, 82f));
            Image paperImage = paper.gameObject.AddComponent<Image>();
            paperImage.sprite = LoadUiSprite("UI_Panel_Washi");
            paperImage.type = UnityEngine.UI.Image.Type.Sliced;

            Label(paper, "Title", "GAME OVER", new Placement(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f)), new Vector2(120f, 16f), TextAnchor.MiddleCenter, TitleFontSize, Vermilion);

            Button retry = MenuButton(paper, "Button_Retry", "Retry Stage", -30f);
            Button mainMenu = MenuButton(paper, "Button_MainMenu", "Main Menu", -52f);
            LinkVertical(retry, mainMenu);

            GameOverMenu menu = canvas.AddComponent<GameOverMenu>();
            SetReference(menu, "_input", AssetDatabase.LoadAssetAtPath<InputReaderSO>(InputReaderPath));
            SetReference(menu, "_gameOverChannel", channels.GameOver);
            SetReference(menu, "_panel", panel.gameObject);
            SetReference(menu, "_retryButton", retry);
            SetReference(menu, "_mainMenuButton", mainMenu);
            return canvas;
        }

        internal static Button MenuButton(Transform parent, string name, string text, float y)
        {
            RectTransform rect = AddRect(parent, name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y),
                new Vector2(104f, 18f));
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = LoadUiSprite("UI_Bar_Frame");
            background.type = UnityEngine.UI.Image.Type.Sliced;
            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = ButtonSelected;
            colors.selectedColor = ButtonSelected;
            colors.pressedColor = Vermilion;
            colors.fadeDuration = 0f;   // Time.timeScale = 0 khi dừng; đổi màu tức thì cho gọn
            button.colors = colors;
            Label(rect, "Label", text, new Placement(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero),
                new Vector2(100f, 16f), TextAnchor.MiddleCenter, SmallFontSize, Paper);
            return button;
        }

        /// <summary>Điều hướng lên/xuống vòng tròn giữa các nút (bàn phím, D-pad).</summary>
        internal static void LinkVertical(params Selectable[] buttons)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Navigation navigation = buttons[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = buttons[(i - 1 + buttons.Length) % buttons.Length];
                navigation.selectOnDown = buttons[(i + 1) % buttons.Length];
                buttons[i].navigation = navigation;
            }
        }

        // ───────────────────────────── Widgets ─────────────────────────────

        internal readonly struct Placement
        {
            public readonly Vector2 Anchor;
            public readonly Vector2 Pivot;
            public readonly Vector2 Position;

            public Placement(Vector2 anchor, Vector2 pivot, Vector2 position)
            {
                Anchor = anchor;
                Pivot = pivot;
                Position = position;
            }
        }

        internal static readonly Vector2 NativeSize = new(-1f, -1f);

        internal static Placement TopLeft(float x, float y) =>
            new(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y));

        internal static Placement TopRight(float x, float y) =>
            new(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-x, -y));

        internal static GameObject CreateCanvas(string name, int sortingOrder, bool isInteractive)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = ReferencePixelsPerUnit;
            // Hệ số nguyên + lọc Point cho font: chữ pixel sắc ở mọi độ phân giải (ScaleWithScreenSize cho hệ số lẻ → nhòe).
            go.AddComponent<SecretMission.UI.PixelCanvasScaler>();

            if (isInteractive)
            {
                go.AddComponent<GraphicRaycaster>();
            }
            return go;
        }

        internal static RectTransform AddRect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position,
            Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        internal static Image AddImage(Transform parent, string name, Sprite sprite, Placement placement, Vector2 size)
        {
            RectTransform rect = AddRect(parent, name, placement.Anchor, placement.Pivot, placement.Position,
                size.x < 0f ? Vector2.one * 12f : size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.sprite = sprite;
            if (sprite != null && size.x < 0f)
            {
                // Không dùng SetNativeSize(): trong Editor ảnh chưa nằm dưới Canvas đã scale nên Unity lấy
                // reference PPU mặc định 100 thay vì 16 → icon to gấp 6.25 lần. 1 pixel sprite = 1 pixel tham chiếu.
                rect.sizeDelta = sprite.rect.size;
            }
            return image;
        }

        /// <summary>Khung sơn mài (9-slice) + phần đầy kiểu Filled ngang, tô màu.</summary>
        private static Image Bar(Transform parent, string name, Placement placement, float width, Color fillColor)
        {
            Image frame = AddImage(parent, name, LoadUiSprite("UI_Bar_Frame"), placement, new Vector2(width, BarHeight));
            frame.type = UnityEngine.UI.Image.Type.Sliced;

            RectTransform fillRect = AddRect(frame.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(BarInset, BarInset);
            fillRect.offsetMax = new Vector2(-BarInset, -BarInset);
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            fill.sprite = LoadUiSprite("UI_Bar_Fill");
            fill.color = fillColor;
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            return fill;
        }

        internal static Text Label(Transform parent, string name, string text, Placement placement, Vector2 size,
            TextAnchor alignment, int fontSize, Color color)
        {
            RectTransform rect = AddRect(parent, name, placement.Anchor, placement.Pivot, placement.Position, size);
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = LoadFont();
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color.grayscale > 0.5f ? Ink : new Color(Paper.r, Paper.g, Paper.b, 0.5f);
            shadow.effectDistance = new Vector2(1f, -1f);
            Localize(label);
            return label;
        }

        /// <summary>
        /// Chữ tĩnh có trong bảng dịch (<c>Data/Localization/.../Strings_vi.json</c>) → gắn <see cref="LocalizedText"/>
        /// để đổi theo ngôn ngữ ở Settings. Gọi lại sau khi đổi <c>label.text</c> bằng tay.
        /// </summary>
        internal static void Localize(Text label)
        {
            var localized = label.GetComponent<LocalizedText>();
            if (!Localizer.HasTranslation(label.text))
            {
                if (localized != null)
                {
                    Object.DestroyImmediate(localized);
                }
                return;
            }
            if (localized == null)
            {
                localized = label.gameObject.AddComponent<LocalizedText>();
            }
            var serialized = new SerializedObject(localized);
            serialized.FindProperty("_source").stringValue = label.text;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Chữ do script đặt lúc chạy (vd. nút New Game ⇄ "Press again to erase") — bỏ LocalizedText để không ghi đè.</summary>
        internal static void Unlocalize(Text label)
        {
            var localized = label.GetComponent<LocalizedText>();
            if (localized != null)
            {
                Object.DestroyImmediate(localized);
            }
        }

        /// <summary>Font pixel Edo; thiếu file (chưa chạy edo_font.py) thì dùng font mặc định của Unity.</summary>
        internal static Font LoadFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(PixelFontPath);
            if (font != null)
            {
                return font;
            }
            if (!_warnedMissingFont)
            {
                _warnedMissingFont = true;
                Debug.LogWarning($"[SecretMission] Thiếu {PixelFontPath} — chạy python3 Tools/ArtGen/edo_font.py. Tạm dùng {FallbackFontName}.");
            }
            return Resources.GetBuiltinResource<Font>(FallbackFontName);
        }

        internal static Sprite LoadUiSprite(string name)
        {
            string path = $"{UiArtFolder}/{name}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"[SecretMission] Thiếu {path} — chạy python3 Tools/ArtGen/edo_ui.py.");
            }
            return sprite;
        }

        // ───────────────────────────── Scene ─────────────────────────────

        internal static void ReplaceInstance(Scene scene, Transform parent, string name, string prefabPath)
        {
            foreach (GameObject old in scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                         .Where(t => t.name == name)
                         .Select(t => t.gameObject)
                         .ToList())
            {
                Object.DestroyImmediate(old);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[SecretMission] Không dựng được {prefabPath} — xem lỗi phía trên.");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetParent(parent, false);
        }

        internal static void EnsureEventSystem(Scene scene)
        {
            bool hasEventSystem = scene.GetRootGameObjects()
                .Any(root => root.GetComponentInChildren<EventSystem>(true) != null);
            if (hasEventSystem)
            {
                return;
            }
            Transform systems = FindOrCreateRoot(scene, SystemsSeparator);
            var go = new GameObject(EventSystemName, typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetParent(systems, false);
        }

        internal static Transform FindOrCreateRoot(Scene scene, string name)
        {
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == name);
            return root != null ? root.transform : Phase0ProjectSetup.CreateSeparator(name);
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        internal static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[SecretMission] {target.GetType().Name} không có field {field}.");
                return;
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

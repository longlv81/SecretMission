using System.Collections.Generic;
using System.Linq;
using SecretMission.Core;
using SecretMission.Core.Codex;
using SecretMission.Data;
using SecretMission.UI.Menus;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Phase 6.2–6.4: dựng màn hình chính trong scene <c>Scenes/MainMenu.unity</c>.
    /// <list type="number">
    /// <item>Đọc mọi <see cref="LevelDataSO"/> trong <c>Data/Levels/</c>, xếp theo chuỗi <c>Next Level</c> → danh sách stage.</item>
    /// <item>Dựng <c>Prefabs/UI/MainMenu_Canvas.prefab</c> (<see cref="MainMenu"/> + <see cref="SettingsPanel"/> +
    /// <see cref="ControlsPanel"/>): nền trời trăng, băng mực tên game, khung washi Continue · New Game · Stage Select · Codex ·
    /// Settings · Controls · Quit, bảng chọn stage, bảng âm lượng, bảng đổi phím.</item>
    /// <item>Đặt vào <c>--- UI ---</c> của scene MainMenu + EventSystem, đảm bảo Build Profiles có Bootstrap → MainMenu.</item>
    /// </list>
    /// <see cref="StageLayoutBuilder"/> (Build All Stages) gọi <see cref="Build"/> trước khi dựng stage.
    /// </summary>
    internal static class MainMenuSetup
    {
        // ───────────────────────────── Paths ─────────────────────────────
        private const string MenuPath = "SecretMission/Setup/Build Main Menu (6.2, 6.3)";
        private const string LevelsFolder = "Assets/_Project/Data/Levels";
        private const string PrefabPath = HudSetup.UiPrefabFolder + "/MainMenu_Canvas.prefab";
        private const string BackgroundPath = "Assets/_Project/Art/Environment/Backgrounds/BG_Sky_Moon.png";
        private const string CanvasName = "MainMenu_Canvas";
        private const string GameTitle = "SECRET MISSION";

        // ───────────────────────────── Layout (pixel tham chiếu 480×270) ─────────────────────────────
        private const int CanvasSortingOrder = 0;
        private const float RowStep = 22f;
        private const float FirstRowY = -12f;
        private const float WideButtonWidth = 180f;
        private const float SliderWidth = 90f;
        private const float BindingButtonWidth = 70f;
        private const float LanguageButtonWidth = 100f;
        private const float LanguageButtonX = 26f;    // tâm nút, tính từ giữa bảng (nhãn "Language" bên trái)
        private const float KeyboardColumnX = -12f;   // tâm cột, tính từ giữa bảng (cột nhãn action bên trái)
        private const float GamepadColumnX = 62f;
        private const float BindingRowStep = 20f;
        private const float CodexPanelWidth = 456f;
        private const float CodexPanelHeight = 256f;
        private const float CodexListWidth = 132f;
        private const float CodexFirstRowY = -26f;
        private const float CodexRowStep = 15f;

        /// <summary>Action đổi được phím (tên trong map Player của InputSystem_Actions) và nhãn hiển thị.</summary>
        private static readonly (string Action, string Label)[] RebindableActions =
        {
            ("Jump", "Jump"),
            ("Attack", "Attack"),
            ("Dash", "Dash"),
            ("Interact", "Interact"),
            ("Ninjutsu", "Ninjutsu"),
        };

        // ───────────────────────────── Entry points ─────────────────────────────

        [MenuItem(MenuPath, priority = 61)]
        private static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            Build();
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Dựng prefab + scene MainMenu và lưu. Scene MainMenu được để mở.</summary>
        internal static bool Build()
        {
            List<LevelDataSO> levels = OrderedLevels();
            if (levels.Count == 0)
            {
                Debug.LogWarning($"[SecretMission] Không có LevelDataSO trong {LevelsFolder} — Main Menu sẽ không có stage.");
            }

            Phase0ProjectSetup.EnsureFolder(HudSetup.UiPrefabFolder);
            HudSetup.SavePrefab(BuildCanvas(levels), PrefabPath);

            Scene scene = OpenOrCreateScene();
            Transform uiRoot = HudSetup.FindOrCreateRoot(scene, HudSetup.UiSeparator);
            HudSetup.ReplaceInstance(scene, uiRoot, CanvasName, PrefabPath);
            if (HudSetup.RemoveFromScene(scene))
            {
                Debug.Log("[SecretMission] Đã gỡ HUD / Pause / Game Over khỏi scene MainMenu (chỉ dùng trong stage).");
            }
            HudSetup.EnsureEventSystem(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            FirstScreenSetup.EnsureBuildOrder();

            Debug.Log($"[SecretMission] ✔ Phase 6.2: Main Menu với {levels.Count} stage → {Phase0CoreSetup.MainMenuScenePath}. " +
                      "Bấm Play từ scene Bootstrap để chơi từ đầu.");
            return true;
        }

        // ───────────────────────────── Stage list ─────────────────────────────

        /// <summary>Stage không là Next Level của stage nào → đầu chuỗi; đi theo Next Level; stage lạc thêm vào cuối.</summary>
        internal static List<LevelDataSO> OrderedLevels()
        {
            List<LevelDataSO> all = AssetDatabase.FindAssets("t:LevelDataSO", new[] { LevelsFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<LevelDataSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(level => level != null && !string.IsNullOrEmpty(level.StageId))
                .OrderBy(level => level.name)
                .ToList();
            var ordered = new List<LevelDataSO>();
            foreach (LevelDataSO head in all.Where(level => all.All(other => other.NextLevel != level)))
            {
                for (LevelDataSO level = head; level != null && !ordered.Contains(level); level = level.NextLevel)
                {
                    ordered.Add(level);
                }
            }
            ordered.AddRange(all.Where(level => !ordered.Contains(level)));   // vòng lặp Next Level
            return ordered;
        }

        // ───────────────────────────── Canvas ─────────────────────────────

        private static GameObject BuildCanvas(List<LevelDataSO> levels)
        {
            GameObject canvas = HudSetup.CreateCanvas(CanvasName, CanvasSortingOrder, isInteractive: true);
            Transform root = canvas.transform;

            // Nền: trời đêm + trăng (đúng 480×270 = khung tham chiếu)
            RectTransform background = Stretch(HudSetup.AddRect(root, "Background", Vector2.zero, Vector2.zero,
                Vector2.zero, Vector2.zero));
            Image backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            backgroundImage.color = backgroundImage.sprite != null ? Color.white : HudSetup.Ink;
            backgroundImage.raycastTarget = false;

            // Tên game trên băng mực sumi riêng (dài hơn băng Stage Clear: chữ không đè lên đuôi khô / dấu triện)
            var center = new Vector2(0.5f, 1f);
            Image banner = HudSetup.AddImage(root, "TitleBanner", HudSetup.LoadUiSprite("UI_Banner_Title"),
                new HudSetup.Placement(center, center, new Vector2(0f, -24f)), HudSetup.NativeSize);
            HudSetup.Label(banner.transform, "Title", GameTitle,
                new HudSetup.Placement(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12f, 0f)),
                new Vector2(140f, 24f), TextAnchor.MiddleCenter, HudSetup.BannerFontSize, HudSetup.Paper);

            // Bảng chính
            RectTransform mainPanel = Washi(root, "MainPanel", new Vector2(136f, 168f), -30f);
            Button continueButton = HudSetup.MenuButton(mainPanel, "Button_Continue", "Continue", Row(0));
            Button newGame = HudSetup.MenuButton(mainPanel, "Button_NewGame", "New Game", Row(1));
            Button stageSelect = HudSetup.MenuButton(mainPanel, "Button_StageSelect", "Stage Select", Row(2));
            Button codexButton = HudSetup.MenuButton(mainPanel, "Button_Codex", "Codex", Row(3));
            Button settingsButton = HudSetup.MenuButton(mainPanel, "Button_Settings", "Settings", Row(4));
            Button controlsButton = HudSetup.MenuButton(mainPanel, "Button_Controls", "Controls", Row(5));
            Button quit = HudSetup.MenuButton(mainPanel, "Button_Quit", "Quit", Row(6));
            HudSetup.LinkVertical(continueButton, newGame, stageSelect, codexButton, settingsButton, controlsButton, quit);

            // Bảng chọn stage
            float stageHeight = 58f + Mathf.Max(1, levels.Count) * RowStep;
            RectTransform stagePanel = Washi(root, "StageSelectPanel", new Vector2(WideButtonWidth + 24f, stageHeight), -26f);
            PanelTitle(stagePanel, "Stage Select");
            var stageButtons = new List<Button>();
            var stageLabels = new List<Text>();
            for (int i = 0; i < levels.Count; i++)
            {
                Button button = Widen(HudSetup.MenuButton(stagePanel, $"Button_Stage{i + 1:00}",
                    $"{i + 1}. {levels[i].DisplayName}", Row(i) - 18f));
                stageButtons.Add(button);
                stageLabels.Add(button.GetComponentInChildren<Text>());
            }
            Button stageBack = HudSetup.MenuButton(stagePanel, "Button_Back", "Back", Row(levels.Count) - 22f);
            stagePanel.gameObject.SetActive(false);

            // Bảng cài đặt
            RectTransform settingsPanel = Washi(root, "SettingsPanel", new Vector2(WideButtonWidth + 24f, 148f + RowStep), -26f);
            PanelTitle(settingsPanel, "Settings");
            SettingsPanel settings = settingsPanel.gameObject.AddComponent<SettingsPanel>();
            (Slider master, Text masterValue) = VolumeRow(settingsPanel, "Master", Row(0) - 18f);
            (Slider bgm, Text bgmValue) = VolumeRow(settingsPanel, "Music", Row(1) - 18f);
            (Slider sfx, Text sfxValue) = VolumeRow(settingsPanel, "Effects", Row(2) - 18f);
            (Slider ambience, Text ambienceValue) = VolumeRow(settingsPanel, "Ambience", Row(3) - 18f);
            (Button language, Text languageValue) = LanguageRow(settingsPanel, Row(4) - 18f);
            Button settingsBack = HudSetup.MenuButton(settingsPanel, "Button_Back", "Back", Row(5) - 22f);
            HudSetup.LinkVertical(new Selectable[] { master, bgm, sfx, ambience, language, settingsBack });
            HudSetup.SetReference(settings, "_masterSlider", master);
            HudSetup.SetReference(settings, "_bgmSlider", bgm);
            HudSetup.SetReference(settings, "_sfxSlider", sfx);
            HudSetup.SetReference(settings, "_ambienceSlider", ambience);
            HudSetup.SetReference(settings, "_masterValue", masterValue);
            HudSetup.SetReference(settings, "_bgmValue", bgmValue);
            HudSetup.SetReference(settings, "_sfxValue", sfxValue);
            HudSetup.SetReference(settings, "_ambienceValue", ambienceValue);
            HudSetup.SetReference(settings, "_languageButton", language);
            HudSetup.SetReference(settings, "_languageValue", languageValue);
            settingsPanel.gameObject.SetActive(false);

            // Bảng đổi phím
            (RectTransform controlsPanel, ControlsPanel controls, Button controlsBack) = BuildControlsPanel(root);
            controlsPanel.gameObject.SetActive(false);

            // Bảng Codex (cuộn makimono kiến thức Edo)
            (RectTransform codexPanel, CodexPanel codex, Button codexBack) = BuildCodexPanel(root);
            codexPanel.gameObject.SetActive(false);

            MainMenu menu = canvas.AddComponent<MainMenu>();
            HudSetup.SetReference(menu, "_input", AssetDatabase.LoadAssetAtPath<InputReaderSO>(HudSetup.InputReaderPath));
            SetStages(menu, levels);
            HudSetup.SetReference(menu, "_mainPanel", mainPanel.gameObject);
            HudSetup.SetReference(menu, "_stageSelectPanel", stagePanel.gameObject);
            HudSetup.SetReference(menu, "_settingsPanel", settingsPanel.gameObject);
            HudSetup.SetReference(menu, "_controlsPanel", controlsPanel.gameObject);
            HudSetup.SetReference(menu, "_continueButton", continueButton);
            HudSetup.SetReference(menu, "_newGameButton", newGame);
            Text newGameLabel = newGame.GetComponentInChildren<Text>();
            HudSetup.Unlocalize(newGameLabel);   // MainMenu tự đặt (New Game ⇄ Press again to erase) và tự dịch
            HudSetup.SetReference(menu, "_newGameLabel", newGameLabel);
            HudSetup.SetReference(menu, "_stageSelectButton", stageSelect);
            HudSetup.SetReference(menu, "_settingsButton", settingsButton);
            HudSetup.SetReference(menu, "_controlsButton", controlsButton);
            HudSetup.SetReference(menu, "_quitButton", quit);
            SetArray(menu, "_stageButtons", stageButtons.Cast<Object>().ToArray());
            SetArray(menu, "_stageLabels", stageLabels.Cast<Object>().ToArray());
            HudSetup.SetReference(menu, "_stageBackButton", stageBack);
            HudSetup.SetReference(menu, "_settings", settings);
            HudSetup.SetReference(menu, "_settingsBackButton", settingsBack);
            HudSetup.SetReference(menu, "_controls", controls);
            HudSetup.SetReference(menu, "_controlsBackButton", controlsBack);
            HudSetup.SetReference(menu, "_codexPanel", codexPanel.gameObject);
            HudSetup.SetReference(menu, "_codexButton", codexButton);
            HudSetup.SetReference(menu, "_codex", codex);
            HudSetup.SetReference(menu, "_codexBackButton", codexBack);
            return canvas;
        }

        /// <summary>
        /// "Jump   [Space]   [Button South]" — mỗi action một hàng, cột bàn phím + cột gamepad; dưới cùng gợi ý,
        /// Reset và Back. Điều hướng lưới: lên/xuống trong cột, trái/phải đổi cột.
        /// </summary>
        private static (RectTransform, ControlsPanel, Button) BuildControlsPanel(Transform root)
        {
            int rows = RebindableActions.Length;
            float firstRow = -42f;
            float hintY = firstRow - rows * BindingRowStep - 2f;
            float footerY = hintY - 16f;
            RectTransform panel = Washi(root, "ControlsPanel", new Vector2(WideButtonWidth + 44f, -footerY + 28f), -26f);
            PanelTitle(panel, "Controls");

            var topLeft = new Vector2(0f, 1f);
            var top = new Vector2(0.5f, 1f);
            HudSetup.Label(panel, "Header_Keyboard", "Keyboard",
                new HudSetup.Placement(top, top, new Vector2(KeyboardColumnX, -26f)), new Vector2(BindingButtonWidth, 12f),
                TextAnchor.MiddleCenter, HudSetup.SmallFontSize, HudSetup.Ink);
            HudSetup.Label(panel, "Header_Gamepad", "Gamepad",
                new HudSetup.Placement(top, top, new Vector2(GamepadColumnX, -26f)), new Vector2(BindingButtonWidth, 12f),
                TextAnchor.MiddleCenter, HudSetup.SmallFontSize, HudSetup.Ink);

            var keyboardButtons = new Button[rows];
            var keyboardLabels = new Text[rows];
            var gamepadButtons = new Button[rows];
            var gamepadLabels = new Text[rows];
            for (int i = 0; i < rows; i++)
            {
                float y = firstRow - i * BindingRowStep;
                string action = RebindableActions[i].Action;
                HudSetup.Label(panel, $"Label_{action}", RebindableActions[i].Label,
                    new HudSetup.Placement(topLeft, topLeft, new Vector2(12f, y - 2f)), new Vector2(48f, 12f),
                    TextAnchor.MiddleLeft, HudSetup.SmallFontSize, HudSetup.Ink);
                keyboardButtons[i] = BindingButton(panel, $"Button_{action}_Keyboard", KeyboardColumnX, y);
                keyboardLabels[i] = keyboardButtons[i].GetComponentInChildren<Text>();
                gamepadButtons[i] = BindingButton(panel, $"Button_{action}_Gamepad", GamepadColumnX, y);
                gamepadLabels[i] = gamepadButtons[i].GetComponentInChildren<Text>();
            }

            Text hint = HudSetup.Label(panel, "Hint", "Select a key to change it",
                new HudSetup.Placement(top, top, new Vector2(0f, hintY)), new Vector2(WideButtonWidth, 12f),
                TextAnchor.MiddleCenter, HudSetup.SmallFontSize, HudSetup.Vermilion);
            HudSetup.Unlocalize(hint);   // ControlsPanel đổi gợi ý khi đang chờ phím và tự dịch
            Button reset = BindingButton(panel, "Button_Reset", -40f, footerY);
            SetLocalizedText(reset, "Reset");
            Button back = BindingButton(panel, "Button_Back", 40f, footerY);
            SetLocalizedText(back, "Back");

            var grid = new Selectable[rows + 1][];
            for (int i = 0; i < rows; i++)
            {
                grid[i] = new Selectable[] { keyboardButtons[i], gamepadButtons[i] };
            }
            grid[rows] = new Selectable[] { reset, back };
            LinkGrid(grid);

            ControlsPanel controls = panel.gameObject.AddComponent<ControlsPanel>();
            HudSetup.SetReference(controls, "_input", AssetDatabase.LoadAssetAtPath<InputReaderSO>(HudSetup.InputReaderPath));
            SetStrings(controls, "_actionNames", RebindableActions.Select(entry => entry.Action).ToArray());
            SetArray(controls, "_keyboardButtons", keyboardButtons.Cast<Object>().ToArray());
            SetArray(controls, "_keyboardLabels", keyboardLabels.Cast<Object>().ToArray());
            SetArray(controls, "_gamepadButtons", gamepadButtons.Cast<Object>().ToArray());
            SetArray(controls, "_gamepadLabels", gamepadLabels.Cast<Object>().ToArray());
            HudSetup.SetReference(controls, "_resetButton", reset);
            HudSetup.SetReference(controls, "_hint", hint);
            return (panel, controls, back);
        }

        /// <summary>
        /// Codex: khung washi gần full màn. Trái: danh sách mục (một nút / mục, lên/xuống là đọc) + Back.
        /// Phải: tiêu đề, dòng phụ đỏ son, thân bài tự xuống dòng. Góc trên phải: "x / y scrolls".
        /// </summary>
        private static (RectTransform, CodexPanel, Button) BuildCodexPanel(Transform root)
        {
            CodexLibrarySO library = CodexSetup.LoadLibrary();
            int count = library != null ? library.Count : 0;
            RectTransform panel = Washi(root, "CodexPanel", new Vector2(CodexPanelWidth, CodexPanelHeight), 0f);
            PanelTitle(panel, "Codex - Edo Scrolls");
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);
            Text progress = HudSetup.Label(panel, "Progress", "0 / 0 scrolls",
                new HudSetup.Placement(topRight, topRight, new Vector2(-12f, -10f)), new Vector2(90f, 12f),
                TextAnchor.MiddleRight, HudSetup.SmallFontSize, HudSetup.Vermilion);

            var buttons = new List<Button>();
            var labels = new List<Text>();
            for (int i = 0; i < count; i++)
            {
                Button button = HudSetup.MenuButton(panel, $"Button_Entry{i + 1:00}", "-", 0f);
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = topLeft;
                rect.anchoredPosition = new Vector2(10f, CodexFirstRowY - i * CodexRowStep);
                rect.sizeDelta = new Vector2(CodexListWidth, CodexRowStep - 1f);
                Text label = button.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                ((RectTransform)label.transform).sizeDelta = new Vector2(CodexListWidth - 8f, CodexRowStep - 2f);
                buttons.Add(button);
                labels.Add(label);
            }
            Button back = HudSetup.MenuButton(panel, "Button_Back", "Back", 0f);
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = backRect.pivot = topLeft;
            backRect.anchoredPosition = new Vector2(10f, CodexFirstRowY - count * CodexRowStep - 4f);
            backRect.sizeDelta = new Vector2(CodexListWidth, 16f);
            buttons.Add(back);
            HudSetup.LinkVertical(buttons.Cast<Selectable>().ToArray());

            float pageX = 10f + CodexListWidth + 12f;
            float pageWidth = CodexPanelWidth - pageX - 12f;
            Text title = HudSetup.Label(panel, "PageTitle", "", new HudSetup.Placement(topLeft, topLeft, new Vector2(pageX, CodexFirstRowY)),
                new Vector2(pageWidth, 16f), TextAnchor.MiddleLeft, HudSetup.TitleFontSize, HudSetup.Ink);
            Text subtitle = HudSetup.Label(panel, "PageSubtitle", "",
                new HudSetup.Placement(topLeft, topLeft, new Vector2(pageX, CodexFirstRowY - 18f)), new Vector2(pageWidth, 12f),
                TextAnchor.MiddleLeft, HudSetup.SmallFontSize, HudSetup.Vermilion);
            Text body = HudSetup.Label(panel, "PageBody", "",
                new HudSetup.Placement(topLeft, topLeft, new Vector2(pageX, CodexFirstRowY - 34f)),
                new Vector2(pageWidth, CodexPanelHeight + CodexFirstRowY - 34f - 12f), TextAnchor.UpperLeft,
                HudSetup.SmallFontSize, HudSetup.Ink);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.15f;

            CodexPanel codex = panel.gameObject.AddComponent<CodexPanel>();
            HudSetup.SetReference(codex, "_library", library);
            SetArray(codex, "_entryButtons", buttons.Take(count).Cast<Object>().ToArray());
            SetArray(codex, "_entryLabels", labels.Cast<Object>().ToArray());
            HudSetup.SetReference(codex, "_progressText", progress);
            HudSetup.SetReference(codex, "_titleText", title);
            HudSetup.SetReference(codex, "_subtitleText", subtitle);
            HudSetup.SetReference(codex, "_bodyText", body);
            return (panel, codex, back);
        }

        private static Button BindingButton(Transform panel, string name, float x, float y)
        {
            Button button = HudSetup.MenuButton(panel, name, "-", y);
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(BindingButtonWidth, 16f);
            ((RectTransform)button.GetComponentInChildren<Text>().transform).sizeDelta =
                new Vector2(BindingButtonWidth - 4f, 14f);
            return button;
        }

        /// <summary>Lưới nút: lên/xuống vòng trong cột (hàng ngắn hơn thì lấy nút cuối), trái/phải vòng trong hàng.</summary>
        private static void LinkGrid(Selectable[][] grid)
        {
            for (int row = 0; row < grid.Length; row++)
            {
                for (int column = 0; column < grid[row].Length; column++)
                {
                    Selectable[] up = grid[(row - 1 + grid.Length) % grid.Length];
                    Selectable[] down = grid[(row + 1) % grid.Length];
                    Selectable[] line = grid[row];
                    Navigation navigation = line[column].navigation;
                    navigation.mode = Navigation.Mode.Explicit;
                    navigation.selectOnUp = up[Mathf.Min(column, up.Length - 1)];
                    navigation.selectOnDown = down[Mathf.Min(column, down.Length - 1)];
                    navigation.selectOnLeft = line[(column - 1 + line.Length) % line.Length];
                    navigation.selectOnRight = line[(column + 1) % line.Length];
                    line[column].navigation = navigation;
                }
            }
        }

        private static float Row(int index) => FirstRowY - index * RowStep;

        private static RectTransform Washi(Transform parent, string name, Vector2 size, float y)
        {
            var middle = new Vector2(0.5f, 0.5f);
            RectTransform panel = HudSetup.AddRect(parent, name, middle, middle, new Vector2(0f, y), size);
            Image image = panel.gameObject.AddComponent<Image>();
            image.sprite = HudSetup.LoadUiSprite("UI_Panel_Washi");
            image.type = Image.Type.Sliced;
            return panel;
        }

        private static void PanelTitle(Transform panel, string text)
        {
            var top = new Vector2(0.5f, 1f);
            HudSetup.Label(panel, "Title", text, new HudSetup.Placement(top, top, new Vector2(0f, -8f)),
                new Vector2(160f, 16f), TextAnchor.MiddleCenter, HudSetup.TitleFontSize, HudSetup.Ink);
        }

        private static Button Widen(Button button)
        {
            ((RectTransform)button.transform).sizeDelta = new Vector2(WideButtonWidth, 18f);
            ((RectTransform)button.GetComponentInChildren<Text>().transform).sizeDelta = new Vector2(WideButtonWidth - 4f, 16f);
            return button;
        }

        private static void SetLocalizedText(Button button, string text)
        {
            Text label = button.GetComponentInChildren<Text>();
            label.text = text;
            HudSetup.Localize(label);
        }

        /// <summary>
        /// "Language   [ Tiếng Việt ]": nhãn trái (dịch theo ngôn ngữ), nút phải hiện tên ngôn ngữ đang chọn —
        /// bấm (Enter / A / chuột) để đổi. Tên ngôn ngữ do <see cref="SettingsPanel"/> đặt, không dịch.
        /// </summary>
        private static (Button, Text) LanguageRow(Transform panel, float y)
        {
            var topLeft = new Vector2(0f, 1f);
            HudSetup.Label(panel, "Label_Language", "Language", new HudSetup.Placement(topLeft, topLeft, new Vector2(12f, y)),
                new Vector2(48f, 12f), TextAnchor.MiddleLeft, HudSetup.SmallFontSize, HudSetup.Ink);
            Button button = HudSetup.MenuButton(panel, "Button_Language", "English", y + 2f);
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(LanguageButtonX, y + 2f);
            rect.sizeDelta = new Vector2(LanguageButtonWidth, 16f);
            Text value = button.GetComponentInChildren<Text>();
            ((RectTransform)value.transform).sizeDelta = new Vector2(LanguageButtonWidth - 4f, 14f);
            HudSetup.Unlocalize(value);
            return (button, value);
        }

        /// <summary>"Master   [=====|---]  80%": nhãn trái, thanh trượt (←/→ chỉnh), phần trăm phải.</summary>
        private static (Slider, Text) VolumeRow(Transform panel, string label, float y)
        {
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);
            var top = new Vector2(0.5f, 1f);
            HudSetup.Label(panel, $"Label_{label}", label, new HudSetup.Placement(topLeft, topLeft, new Vector2(12f, y)),
                new Vector2(48f, 12f), TextAnchor.MiddleLeft, HudSetup.SmallFontSize, HudSetup.Ink);
            Text value = HudSetup.Label(panel, $"Value_{label}", "100%",
                new HudSetup.Placement(topRight, topRight, new Vector2(-12f, y)), new Vector2(28f, 12f),
                TextAnchor.MiddleRight, HudSetup.SmallFontSize, HudSetup.Ink);

            RectTransform root = HudSetup.AddRect(panel, $"Slider_{label}", top, top, new Vector2(4f, y - 2f),
                new Vector2(SliderWidth, HudSetup.BarHeight));
            Image frame = root.gameObject.AddComponent<Image>();
            frame.sprite = HudSetup.LoadUiSprite("UI_Bar_Frame");
            frame.type = Image.Type.Sliced;

            RectTransform fillArea = Inset(HudSetup.AddRect(root, "Fill Area", Vector2.zero, Vector2.zero, Vector2.zero,
                Vector2.zero), HudSetup.BarInset);
            RectTransform fill = Stretch(HudSetup.AddRect(fillArea, "Fill", Vector2.zero, Vector2.zero, Vector2.zero,
                Vector2.zero));
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = HudSetup.LoadUiSprite("UI_Bar_Fill");
            fillImage.color = HudSetup.Matcha;
            fillImage.raycastTarget = false;

            RectTransform handleArea = Inset(HudSetup.AddRect(root, "Handle Slide Area", Vector2.zero, Vector2.zero,
                Vector2.zero, Vector2.zero), HudSetup.BarInset);
            RectTransform handle = HudSetup.AddRect(handleArea, "Handle", Vector2.zero, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(4f, 6f));
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.sprite = HudSetup.LoadUiSprite("UI_Bar_Fill");
            handleImage.color = HudSetup.Paper;

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            ColorBlock colors = slider.colors;
            colors.highlightedColor = HudSetup.ButtonSelected;
            colors.selectedColor = HudSetup.ButtonSelected;
            colors.fadeDuration = 0f;
            slider.colors = colors;
            return (slider, value);
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Inset(RectTransform rect, float inset)
        {
            Stretch(rect);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        private static void SetStages(MainMenu menu, List<LevelDataSO> levels)
        {
            var serialized = new SerializedObject(menu);
            SerializedProperty stages = serialized.FindProperty("_stages");
            stages.arraySize = levels.Count;
            for (int i = 0; i < levels.Count; i++)
            {
                SerializedProperty entry = stages.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_stageId").stringValue = levels[i].StageId;
                entry.FindPropertyRelative("_displayName").stringValue = levels[i].DisplayName;
                entry.FindPropertyRelative("_sceneName").stringValue = levels[i].SceneName;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetStrings(Object target, string field, string[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).stringValue = values[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───────────────────────────── Scene + Build Profiles ─────────────────────────────

        private static Scene OpenOrCreateScene()
        {
            string path = Phase0CoreSetup.MainMenuScenePath;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform systems = Phase0ProjectSetup.CreateSeparator(HudSetup.SystemsSeparator);
            Phase0ProjectSetup.CreateMainCamera(Phase0ProjectSetup.CreateChild("CameraRig", systems));
            Phase0ProjectSetup.CreateGlobalLight(systems);
            Phase0ProjectSetup.CreateSeparator(HudSetup.UiSeparator);
            Phase0ProjectSetup.CreateSeparator("--- AUDIO ---");
            EditorSceneManager.SaveScene(scene, path);
            return scene;
        }
    }
}

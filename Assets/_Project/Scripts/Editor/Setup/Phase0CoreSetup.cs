using SecretMission.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 0.7 (CLAUDE.md – Roadmap): tạo scene Bootstrap (build index 0) + MainMenu
    /// (placeholder trống) và đặt Build Settings = [Bootstrap, MainMenu].
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Setup Bootstrap (0.7).
    /// Idempotent: scene đã tồn tại thì giữ nguyên, chỉ cập nhật Build Settings.
    /// </summary>
    public static class Phase0CoreSetup
    {
        private const string MenuPath = "SecretMission/Setup/Setup Bootstrap (0.7)";

        private const string ScenesFolder = "Assets/_Project/Scenes";
        internal const string BootstrapScenePath = ScenesFolder + "/Bootstrap.unity";
        internal const string MainMenuScenePath = ScenesFolder + "/MainMenu.unity";

        [MenuItem(MenuPath, priority = 3)]
        private static void RunAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Phase0ProjectSetup.EnsureFolder(ScenesFolder);
            CreateBootstrapScene();
            CreateMainMenuScene();
            SetBuildScenes();

            EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[SecretMission] ✔ Phase 0.7 hoàn tất: Bootstrap → MainMenu. Bấm Play trong Bootstrap để kiểm tra.");
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRunAll() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void CreateBootstrapScene()
        {
            if (SceneExists(BootstrapScenePath))
            {
                Debug.Log($"[SecretMission] Scene đã tồn tại, bỏ qua: {BootstrapScenePath}");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Manager Singleton (GameManager, AudioManager, SceneLoader...) sẽ được thêm dưới SYSTEMS.
            Transform systems = Phase0ProjectSetup.CreateSeparator("--- SYSTEMS ---");
            Transform loader = Phase0ProjectSetup.CreateChild("BootstrapLoader", systems);
            loader.gameObject.AddComponent<BootstrapLoader>();
            SaveSetup.EnsureSaveManager(scene);

            EditorSceneManager.SaveScene(scene, BootstrapScenePath);
            Debug.Log($"[SecretMission] ✔ Tạo scene: {BootstrapScenePath}");
        }

        private static void CreateMainMenuScene()
        {
            if (SceneExists(MainMenuScenePath))
            {
                Debug.Log($"[SecretMission] Scene đã tồn tại, bỏ qua: {MainMenuScenePath}");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Placeholder cho Phase 6.2 — chỉ có camera + ánh sáng để không báo "No cameras rendering".
            Transform systems = Phase0ProjectSetup.CreateSeparator("--- SYSTEMS ---");
            Transform cameraRig = Phase0ProjectSetup.CreateChild("CameraRig", systems);
            Phase0ProjectSetup.CreateMainCamera(cameraRig);
            Phase0ProjectSetup.CreateGlobalLight(systems);
            Phase0ProjectSetup.CreateSeparator("--- UI ---");
            Phase0ProjectSetup.CreateSeparator("--- AUDIO ---");

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            Debug.Log($"[SecretMission] ✔ Tạo scene: {MainMenuScenePath}");
        }

        /// <summary>Bootstrap phải là index 0. Sandbox không vào build (CLAUDE.md mục 5.1).</summary>
        private static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
            };
            Debug.Log("[SecretMission] ✔ Build Settings: [0] Bootstrap, [1] MainMenu");
        }

        private static bool SceneExists(string path) => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null;
    }
}

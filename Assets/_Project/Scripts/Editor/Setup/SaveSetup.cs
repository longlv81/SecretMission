using System.IO;
using System.Linq;
using SecretMission.Core.Save;
using SecretMission.Core.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ cho hệ thống save (menu SecretMission ▸ Save):
    /// gắn <see cref="SaveManager"/> vào scene Bootstrap, mở thư mục save, in nội dung, xóa save / cài đặt.
    /// </summary>
    public static class SaveSetup
    {
        private const string MenuRoot = "SecretMission/Save/";
        private const string SystemsSeparator = "--- SYSTEMS ---";
        private const string SaveManagerName = "SaveManager";

        [MenuItem(MenuRoot + "Add SaveManager To Bootstrap", priority = 60)]
        private static void AddToBootstrapMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Phase0CoreSetup.BootstrapScenePath) == null)
            {
                Debug.LogError("[SecretMission] Chưa có Bootstrap.unity — chạy SecretMission ▸ Setup ▸ Setup Bootstrap (0.7) trước.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(Phase0CoreSetup.BootstrapScenePath, OpenSceneMode.Single);
            if (EnsureSaveManager(scene))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[SecretMission] ✔ Đã thêm SaveManager vào Bootstrap (--- SYSTEMS ---).");
            }
            else
            {
                Debug.Log("[SecretMission] Bootstrap đã có SaveManager, bỏ qua.");
            }
        }

        [MenuItem(MenuRoot + "Add SaveManager To Bootstrap", validate = true)]
        private static bool ValidateAddToBootstrap() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuRoot + "Open Save Folder", priority = 70)]
        private static void OpenSaveFolder() => EditorUtility.RevealInFinder(
            File.Exists(SaveManager.SaveFilePath) ? SaveManager.SaveFilePath : Application.persistentDataPath);

        [MenuItem(MenuRoot + "Print Save File", priority = 71)]
        private static void PrintSaveFile()
        {
            string path = SaveManager.SaveFilePath;
            Debug.Log(File.Exists(path)
                ? $"[SecretMission] {path}\n{File.ReadAllText(path)}"
                : $"[SecretMission] Chưa có file save: {path}");
        }

        [MenuItem(MenuRoot + "Delete Save File", priority = 90)]
        private static void DeleteSaveFile()
        {
            if (!EditorUtility.DisplayDialog("Xóa file save?",
                    $"Xóa tiến trình (checkpoint, màn đã qua, mở khóa):\n{SaveManager.SaveFilePath}", "Xóa", "Hủy"))
            {
                return;
            }

            // Đang Play → xóa qua SaveManager để dữ liệu trong bộ nhớ cũng reset.
            if (SaveManager.HasInstance)
            {
                SaveManager.Instance.Service.DeleteSave();
            }
            else
            {
                new FileSaveStorage(Application.persistentDataPath, SaveManager.SaveFileName).Delete();
            }
            Debug.Log("[SecretMission] ✔ Đã xóa file save.");
        }

        [MenuItem(MenuRoot + "Reset Settings (PlayerPrefs)", priority = 91)]
        private static void ResetSettings()
        {
            new SettingsStore().Reset();
            Debug.Log("[SecretMission] ✔ Đã đặt lại cài đặt (âm lượng, phím) về mặc định.");
        }

        /// <summary>Thêm GameObject SaveManager dưới <c>--- SYSTEMS ---</c> nếu scene chưa có.</summary>
        /// <returns>true nếu scene bị thay đổi.</returns>
        internal static bool EnsureSaveManager(Scene scene)
        {
            bool exists = scene.GetRootGameObjects()
                .Any(root => root.GetComponentInChildren<SaveManager>(true) != null);
            if (exists)
            {
                return false;
            }

            GameObject systems = scene.GetRootGameObjects().FirstOrDefault(root => root.name == SystemsSeparator);
            Transform parent = systems != null ? systems.transform : Phase0ProjectSetup.CreateSeparator(SystemsSeparator);
            Transform manager = Phase0ProjectSetup.CreateChild(SaveManagerName, parent);
            manager.gameObject.AddComponent<SaveManager>();
            return true;
        }
    }
}

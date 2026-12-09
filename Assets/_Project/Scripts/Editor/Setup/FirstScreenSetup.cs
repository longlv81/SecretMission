using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Main Menu là màn hình đầu tiên của game:
    /// <list type="bullet">
    /// <item><b>Play trong Editor:</b> dù đang mở scene nào (vd. Stage 01 sau Build All Stages), bấm Play luôn bắt đầu từ
    /// <c>Bootstrap</c> → <c>MainMenu</c> (qua <see cref="EditorSceneManager.playModeStartScene"/>). Tắt bằng menu
    /// <b>SecretMission ▸ Play From Main Menu</b> khi muốn chơi thử thẳng scene đang mở.</item>
    /// <item><b>Bản build:</b> Build Profiles luôn giữ [0] Bootstrap, [1] MainMenu ở đầu danh sách (stage xếp sau).</item>
    /// </list>
    /// </summary>
    [InitializeOnLoad]
    internal static class FirstScreenSetup
    {
        private const string MenuPath = "SecretMission/Play From Main Menu";
        private const string PrefsKey = "SecretMission.PlayFromMainMenu";

        static FirstScreenSetup()
        {
            // Đợi AssetDatabase sẵn sàng (InitializeOnLoad chạy rất sớm khi mở project).
            EditorApplication.delayCall += Apply;
        }

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(PrefsKey, true);
            set => EditorPrefs.SetBool(PrefsKey, value);
        }

        [MenuItem(MenuPath, priority = 0)]
        private static void Toggle()
        {
            IsEnabled = !IsEnabled;
            Apply();
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(MenuPath, IsEnabled);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static void Apply()
        {
            EnsureBuildOrder();
            EditorSceneManager.playModeStartScene = IsEnabled ? FirstScene() : null;
        }

        /// <summary>Bootstrap (khởi tạo Manager rồi tự load MainMenu); thiếu Bootstrap thì vào thẳng MainMenu.</summary>
        private static SceneAsset FirstScene()
        {
            return AssetDatabase.LoadAssetAtPath<SceneAsset>(Phase0CoreSetup.BootstrapScenePath)
                ?? AssetDatabase.LoadAssetAtPath<SceneAsset>(Phase0CoreSetup.MainMenuScenePath);
        }

        /// <summary>
        /// Đưa Bootstrap, MainMenu lên đầu Build Profiles (bật), giữ nguyên thứ tự các scene còn lại.
        /// Chỉ ghi khi thứ tự sai, để không làm bẩn ProjectSettings mỗi lần compile.
        /// </summary>
        internal static void EnsureBuildOrder()
        {
            string[] head = new[] { Phase0CoreSetup.BootstrapScenePath, Phase0CoreSetup.MainMenuScenePath }
                .Where(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                .ToArray();
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            bool isOrdered = current.Length >= head.Length
                && head.Select((path, i) => current[i].path == path && current[i].enabled).All(ok => ok);
            if (isOrdered)
            {
                return;
            }

            List<EditorBuildSettingsScene> scenes = head.Select(path => new EditorBuildSettingsScene(path, true)).ToList();
            scenes.AddRange(current.Where(scene => !head.Contains(scene.path)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

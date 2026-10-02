using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 0.3 (CLAUDE.md – Roadmap): cài bộ package 2D + Cinemachine.
    /// Dùng Package Manager Client API (không sửa tay manifest.json) để UPM tự chọn
    /// phiên bản tương thích với Editor hiện tại.
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Install 2D Packages (0.3).
    /// Idempotent: package đã có sẽ được giữ nguyên.
    /// </summary>
    public static class Phase0PackageInstaller
    {
        private const string MenuPath = "SecretMission/Setup/Install 2D Packages (0.3)";
        private const double TimeoutSeconds = 600;

        private static readonly string[] PackagesToAdd =
        {
            "com.unity.2d.sprite",          // Sprite Editor (slice sprite sheet)
            "com.unity.2d.animation",       // Sprite Library / Skin, animation 2D
            "com.unity.2d.tilemap",         // Tile Palette editor
            "com.unity.2d.tilemap.extras",  // Rule Tile, Animated Tile
            "com.unity.2d.aseprite",        // Import trực tiếp file .aseprite
            "com.unity.cinemachine",        // Camera follow + Confiner2D (Phase 1.6)
        };

        private static AddAndRemoveRequest _request;
        private static double _deadline;

        [MenuItem(MenuPath, priority = 1)]
        private static void Install()
        {
            if (_request != null && !_request.IsCompleted)
            {
                Debug.LogWarning("[SecretMission] Đang cài package, vui lòng chờ...");
                return;
            }

            Debug.Log($"[SecretMission] Đang cài: {string.Join(", ", PackagesToAdd)}");
            _request = Client.AddAndRemove(packagesToAdd: PackagesToAdd);
            _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            EditorApplication.update += Poll;
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateInstall() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Poll()
        {
            if (!_request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup > _deadline)
                {
                    EditorApplication.update -= Poll;
                    Debug.LogError("[SecretMission] Hết thời gian chờ Package Manager. Kiểm tra kết nối mạng rồi chạy lại.");
                }
                return;
            }

            EditorApplication.update -= Poll;

            if (_request.Status == StatusCode.Success)
            {
                var installed = _request.Result
                    .Where(p => PackagesToAdd.Contains(p.name))
                    .Select(p => $"{p.name}@{p.version}");
                Debug.Log($"[SecretMission] ✔ Phase 0.3 hoàn tất: {string.Join(", ", installed)}");
            }
            else
            {
                Debug.LogError($"[SecretMission] Cài package thất bại: {_request.Error?.message}");
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using SecretMission.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 0.5 (CLAUDE.md – Roadmap): Physics Layers, Sorting Layers, Layer Collision Matrix 2D.
    /// Tên &amp; index lấy từ <see cref="GameLayers"/> — sửa ở đó rồi chạy lại menu.
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Setup Layers (0.5).
    /// Idempotent: chạy lại không tạo trùng; layer đã có tên khác ở cùng slot sẽ KHÔNG bị ghi đè.
    /// </summary>
    public static class Phase0LayerSetup
    {
        private const string MenuPath = "SecretMission/Setup/Setup Layers (0.5)";
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";
        private const string Physics2DSettingsPath = "ProjectSettings/Physics2DSettings.asset";
        private const string DefaultSortingLayer = "Default";
        private const int MaxLayers = 32;

        private static readonly (int Index, string Name)[] PhysicsLayers =
        {
            (GameLayers.Player, GameLayers.PlayerName),
            (GameLayers.Enemy, GameLayers.EnemyName),
            (GameLayers.PlayerHitbox, GameLayers.PlayerHitboxName),
            (GameLayers.EnemyHitbox, GameLayers.EnemyHitboxName),
            (GameLayers.Ground, GameLayers.GroundName),
            (GameLayers.OneWayPlatform, GameLayers.OneWayPlatformName),
            (GameLayers.Trap, GameLayers.TrapName),
            (GameLayers.Interactable, GameLayers.InteractableName),
        };

        // Từ sau ra trước (CLAUDE.md mục 5.3). "Default" bắt buộc tồn tại trong Unity — đặt giữa
        // Midground và Props để object quên gán sorting layer vẫn hiện ra, dễ phát hiện khi test.
        private static readonly string[] SortingLayerOrder =
        {
            GameLayers.Sorting.Background,
            GameLayers.Sorting.Midground,
            DefaultSortingLayer,
            GameLayers.Sorting.Props,
            GameLayers.Sorting.Enemies,
            GameLayers.Sorting.Player,
            GameLayers.Sorting.Vfx,
            GameLayers.Sorting.Foreground,
            GameLayers.Sorting.UI,
        };

        // Whitelist va chạm 2D cho các layer của dự án; mọi cặp khác có dính layer dự án đều bị tắt.
        // - Hitbox chỉ chạm đối phương (CLAUDE.md 3.6): PlayerHitbox ↔ Enemy, EnemyHitbox ↔ Player.
        // - Player ↔ Enemy KHÔNG va chạm thân: tránh đẩy nhau / kẹt; sát thương chạm do EnemyHitbox lo.
        // - Enemy ↔ Enemy tắt để địch không chặn nhau khi Chase.
        // - Trap, Interactable chỉ phản ứng với Player.
        private static readonly (int A, int B)[] CollidingPairs =
        {
            (GameLayers.Default, GameLayers.Player),
            (GameLayers.Default, GameLayers.Enemy),
            (GameLayers.Default, GameLayers.Ground),
            (GameLayers.Default, GameLayers.OneWayPlatform),

            (GameLayers.Player, GameLayers.Ground),
            (GameLayers.Player, GameLayers.OneWayPlatform),
            (GameLayers.Player, GameLayers.Trap),
            (GameLayers.Player, GameLayers.Interactable),
            (GameLayers.Player, GameLayers.EnemyHitbox),

            (GameLayers.Enemy, GameLayers.Ground),
            (GameLayers.Enemy, GameLayers.OneWayPlatform),
            (GameLayers.Enemy, GameLayers.PlayerHitbox),
        };

        // Tên object do Phase0ProjectSetup tạo trong Sandbox_Main → (physics layer, sorting layer).
        private static readonly (string ObjectName, int Layer, string SortingLayer)[] SandboxTilemaps =
        {
            ("Tilemap_Background", GameLayers.Default, GameLayers.Sorting.Background),
            ("Tilemap_Ground", GameLayers.Ground, GameLayers.Sorting.Midground),
            ("Tilemap_Foreground", GameLayers.Default, GameLayers.Sorting.Foreground),
        };

        // ───────────────────────────── Menu ─────────────────────────────

        [MenuItem(MenuPath, priority = 2)]
        private static void RunAll()
        {
            bool hasErrors = !SetupPhysicsLayers();
            SetupSortingLayers();
            SetupCollisionMatrix();
            ApplyToOpenScenes();

            AssetDatabase.SaveAssets();

            if (hasErrors)
            {
                Debug.LogError("[SecretMission] Phase 0.5 xong nhưng có layer bị bỏ qua — xem lỗi phía trên.");
                return;
            }
            Debug.Log("[SecretMission] ✔ Phase 0.5 hoàn tất: Physics Layers, Sorting Layers, Collision Matrix.");
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRunAll() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────────────────────────── Steps ─────────────────────────────

        /// <returns>false nếu có slot đã bị layer khác chiếm.</returns>
        private static bool SetupPhysicsLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(TagManagerPath)[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            bool isSuccess = true;

            foreach ((int index, string layerName) in PhysicsLayers)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(index);
                if (slot.stringValue == layerName)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(slot.stringValue))
                {
                    Debug.LogError($"[SecretMission] Layer {index} đang là \"{slot.stringValue}\", không ghi đè thành \"{layerName}\". Đổi tay rồi chạy lại.");
                    isSuccess = false;
                    continue;
                }
                slot.stringValue = layerName;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[SecretMission] ✔ Physics Layers: " + string.Join(", ", PhysicsLayers.Select(l => $"{l.Index}:{l.Name}")));
            return isSuccess;
        }

        private static void SetupSortingLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(TagManagerPath)[0]);
            SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");

            // Giữ nguyên uniqueID của layer đã có để không làm mất tham chiếu trong scene/prefab.
            var existing = new Dictionary<string, (uint UniqueId, bool IsLocked)>();
            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(i);
                existing[entry.FindPropertyRelative("name").stringValue] =
                    (entry.FindPropertyRelative("uniqueID").uintValue, entry.FindPropertyRelative("locked").boolValue);
            }

            // Layer lạ (không có trong danh sách) được giữ lại ở cuối thay vì xóa.
            List<string> ordered = SortingLayerOrder.Concat(existing.Keys.Except(SortingLayerOrder)).ToList();

            sortingLayers.arraySize = ordered.Count;
            for (int i = 0; i < ordered.Count; i++)
            {
                string layerName = ordered[i];
                (uint uniqueId, bool isLocked) = existing.TryGetValue(layerName, out var found)
                    ? found
                    : (StableUniqueId(layerName), false);

                SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("name").stringValue = layerName;
                entry.FindPropertyRelative("uniqueID").uintValue = uniqueId;
                entry.FindPropertyRelative("locked").boolValue = isLocked;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[SecretMission] ✔ Sorting Layers (sau → trước): " + string.Join(" → ", ordered));
        }

        private static void SetupCollisionMatrix()
        {
            var projectLayers = new HashSet<int>(PhysicsLayers.Select(l => l.Index));
            var allowed = new HashSet<(int, int)>();
            foreach ((int a, int b) in CollidingPairs)
            {
                allowed.Add((a, b));
                allowed.Add((b, a));
            }

            // Chỉ đụng tới hàng/cột của layer dự án; cặp built-in ↔ built-in giữ mặc định của Unity.
            foreach (int layer in projectLayers)
            {
                for (int other = 0; other < MaxLayers; other++)
                {
                    Physics2D.IgnoreLayerCollision(layer, other, !allowed.Contains((layer, other)));
                }
            }

            // Ground check / tường bằng Raycast bắn từ tâm Player: không cho trúng chính collider của Player.
            Physics2D.queriesStartInColliders = false;

            Object physics2DSettings = AssetDatabase.LoadAllAssetsAtPath(Physics2DSettingsPath)[0];
            EditorUtility.SetDirty(physics2DSettings);

            Debug.Log("[SecretMission] ✔ Layer Collision Matrix 2D: " +
                      string.Join(", ", CollidingPairs.Select(p => $"{LayerMask.LayerToName(p.A)}↔{LayerMask.LayerToName(p.B)}")) +
                      " | queriesStartInColliders = false");
        }

        /// <summary>Gán layer cho Tilemap của Sandbox nếu scene đang mở. Không tự lưu scene.</summary>
        private static void ApplyToOpenScenes()
        {
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                {
                    continue;
                }

                int changed = 0;
                foreach (Tilemap tilemap in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)))
                {
                    int match = System.Array.FindIndex(SandboxTilemaps, t => t.ObjectName == tilemap.name);
                    if (match < 0)
                    {
                        continue;
                    }

                    (string _, int layer, string sortingLayer) = SandboxTilemaps[match];
                    tilemap.gameObject.layer = layer;
                    if (tilemap.TryGetComponent(out TilemapRenderer tilemapRenderer))
                    {
                        tilemapRenderer.sortingLayerName = sortingLayer;
                    }
                    changed++;
                }

                if (changed > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    Debug.Log($"[SecretMission] ✔ Gán layer cho {changed} Tilemap trong scene \"{scene.name}\" — nhớ Ctrl+S để lưu.");
                }
            }
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        /// <summary>
        /// ID cố định theo tên (FNV-1a) để chạy trên máy nào cũng ra cùng giá trị → không tạo diff
        /// TagManager khác nhau giữa các thành viên. 0 dành riêng cho "Default".
        /// </summary>
        private static uint StableUniqueId(string layerName)
        {
            const uint FnvOffsetBasis = 2166136261;
            const uint FnvPrime = 16777619;

            uint hash = FnvOffsetBasis;
            foreach (char c in layerName)
            {
                hash = (hash ^ c) * FnvPrime;
            }
            return hash == 0 ? 1 : hash;
        }
    }
}

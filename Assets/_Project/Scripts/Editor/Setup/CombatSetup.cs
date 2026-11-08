using SecretMission.Core;
using SecretMission.Gameplay.Combat;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 2.1 (CLAUDE.md – Roadmap): gắn <see cref="Health"/>, <see cref="Hurtbox"/>, <see cref="Hitbox"/>
    /// lên root của <c>Player.prefab</c>, <c>Enemy_Ashigaru.prefab</c> và <c>Enemy_Kumigashira.prefab</c>, đặt layer mục tiêu cho hitbox.
    /// Không bắt buộc — controller tự gắn lúc chạy nếu thiếu — nhưng lưu vào prefab thì gán được Event Channel
    /// (OnPlayerHealthChanged...) trong Inspector. Chạy qua menu: SecretMission ▸ Setup ▸ Setup Combat (2.1). Idempotent.
    /// </summary>
    public static class CombatSetup
    {
        private const string MenuPath = "SecretMission/Setup/Setup Combat (2.1)";

        [MenuItem(MenuPath, priority = 13)]
        private static void Run()
        {
            AddCombatComponents(PlayerArtSetup.PrefabPath, GameLayers.EnemyMask);
            AddCombatComponents(AshigaruArtSetup.PrefabPath, GameLayers.PlayerMask);
            AddCombatComponents(AshigaruArtSetup.KumigashiraPrefabPath, GameLayers.PlayerMask);
            AssetDatabase.SaveAssets();
        }

        private static void AddCombatComponents(string prefabPath, int targetMask)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning($"[SecretMission] Không tìm thấy {prefabPath} — bỏ qua.");
                return;
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                EnsureComponent<Health>(contents);
                EnsureComponent<Hurtbox>(contents);
                var serializedHitbox = new SerializedObject(EnsureComponent<Hitbox>(contents));
                serializedHitbox.FindProperty("_targetMask").intValue = targetMask;
                serializedHitbox.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                Debug.Log($"[SecretMission] ✔ Gắn Health + Hurtbox + Hitbox: {prefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static T EnsureComponent<T>(GameObject root) where T : Component =>
            root.TryGetComponent(out T component) ? component : root.AddComponent<T>();
    }
}

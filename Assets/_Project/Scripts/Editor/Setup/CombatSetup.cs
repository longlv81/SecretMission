using SecretMission.Core;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 2.1 (CLAUDE.md – Roadmap): gắn <see cref="Health"/>, <see cref="Hurtbox"/>, <see cref="Hitbox"/>
    /// lên root của <c>Player.prefab</c>, <c>Enemy_Ashigaru.prefab</c> và <c>Enemy_Kumigashira.prefab</c>, đặt layer mục tiêu cho hitbox.
    /// Phase 2.3: thêm <see cref="HitFlash"/> (kèm tham chiếu shader flash để shader vào bản build) cho cả ba, và
    /// <see cref="PlayerCombatFeedback"/> + <see cref="CinemachineImpulseSource"/> (Hit-Stop, rung camera) cho Player.
    /// Không bắt buộc — controller tự gắn lúc chạy nếu thiếu — nhưng lưu vào prefab thì gán được Event Channel
    /// (OnPlayerHealthChanged...) trong Inspector. Chạy qua menu: SecretMission ▸ Setup ▸ Setup Combat (2.1). Idempotent.
    /// </summary>
    public static class CombatSetup
    {
        private const string MenuPath = "SecretMission/Setup/Setup Combat (2.1)";
        public const string HitFlashShaderPath = "Assets/_Project/Materials/Shaders/Sprite_HitFlash.shader";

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
                AssignFlashShader(EnsureComponent<HitFlash>(contents));
                if (contents.TryGetComponent(out PlayerController _))
                {
                    bool hasImpulse = contents.TryGetComponent(out CinemachineImpulseSource _);
                    CinemachineImpulseSource impulse = EnsureComponent<CinemachineImpulseSource>(contents);
                    if (!hasImpulse)
                    {
                        PlayerCombatFeedback.ConfigureImpulse(impulse);
                    }
                    EnsureComponent<PlayerCombatFeedback>(contents);
                }

                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                Debug.Log($"[SecretMission] ✔ Gắn Health + Hurtbox + Hitbox + HitFlash: {prefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>Gán shader flash trắng vào <see cref="HitFlash"/> (tham chiếu từ prefab → shader có trong bản build).</summary>
        public static void AssignFlashShader(HitFlash flash)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(HitFlashShaderPath);
            if (shader == null)
            {
                Debug.LogWarning($"[SecretMission] Không tìm thấy {HitFlashShaderPath} — HitFlash sẽ tự tìm shader theo tên.");
                return;
            }
            var serialized = new SerializedObject(flash);
            serialized.FindProperty("_flashShader").objectReferenceValue = shader;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T EnsureComponent<T>(GameObject root) where T : Component =>
            root.TryGetComponent(out T component) ? component : root.AddComponent<T>();
    }
}

using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Enemies.Bosses;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Phase 5.6: dựng <c>Prefabs/Enemies/Katana/Boss_Kagemusha.prefab</c> từ animation đã sinh bởi
    /// <c>python3 Tools/ArtGen/kagemusha_moveset.py</c> và tạo <c>Data/Enemies/Katana/BossData_Kagemusha.asset</c>
    /// (<see cref="KagemushaDataSO"/>, <b>chỉ khi chưa có</b> — số liệu designer chỉnh không bị ghi đè).
    /// Root: Rigidbody2D + CapsuleCollider2D (layer Enemy) + <see cref="Health"/> / <see cref="Hurtbox"/> /
    /// <see cref="Hitbox"/> / <see cref="HitFlash"/> + <see cref="KagemushaBoss"/>; con <c>Visual</c>: SpriteRenderer +
    /// Animator (<c>Kagemusha_AC</c>) + <see cref="KagemushaAnimationEvents"/> + <see cref="KagemushaTraceVisual"/>
    /// (con <c>SlashTrace</c>) + <see cref="KagemushaAnimator"/>. Prefab dựng lại mỗi lần chạy (code sinh ra, không chỉnh tay).
    /// Build Stage 03 tự gọi menu này.
    /// </summary>
    internal static class KagemushaBossSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Kagemusha Boss (5.6)";
        internal const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Katana/Boss_Kagemusha.prefab";
        internal const string DataPath = "Assets/_Project/Data/Enemies/Katana/BossData_Kagemusha.asset";
        private const string AnimationFolder = "Assets/_Project/Animations/Enemies/Katana/Kagemusha";
        private const string BodyControllerPath = AnimationFolder + "/Kagemusha_AC.controller";
        internal const string FxControllerPath = AnimationFolder + "/Effects/KagemushaFX_AC.controller";
        private const string IdleSheetPath = "Assets/_Project/Art/Characters/Enemies/Katana/Kagemusha/Boss_Kagemusha_ArmoredIdle.png";
        private const string NoFrictionPath = "Assets/_Project/Materials/PhysicsMaterial2D_NoFriction.physicsMaterial2D";

        /// <summary>Thân cao ~2.8 unit (art 416×272, PPU 48, nhân vật chiếm ~135 px).</summary>
        private static readonly Vector2 BodySize = new(1.1f, 2.8f);

        [MenuItem(MenuPath, priority = 58)]
        private static void Run()
        {
            if (Build() != null)
            {
                Debug.Log($"[SecretMission] ✔ Kagemusha: {PrefabPath} + {DataPath}");
            }
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Dựng prefab (và data nếu thiếu). Thiếu animation → null (lỗi đã log).</summary>
        internal static GameObject Build()
        {
            var bodyController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BodyControllerPath);
            var fxController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FxControllerPath);
            if (bodyController == null || fxController == null)
            {
                Debug.LogError($"[SecretMission] Thiếu {BodyControllerPath} / {FxControllerPath} — chạy " +
                               "python3 Tools/ArtGen/kagemusha_moveset.py rồi mở lại Unity.");
                return null;
            }
            KagemushaDataSO data = EnsureData();

            var root = new GameObject("Boss_Kagemusha") { layer = GameLayers.Enemy };
            try
            {
                var body = root.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.freezeRotation = true;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                var capsule = root.AddComponent<CapsuleCollider2D>();
                capsule.direction = CapsuleDirection2D.Vertical;
                capsule.size = BodySize;
                capsule.offset = new Vector2(0f, BodySize.y * 0.5f);
                capsule.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);

                var visual = new GameObject("Visual") { layer = GameLayers.Enemy };
                visual.transform.SetParent(root.transform, false);
                var renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sprite = LoadFirstSprite(IdleSheetPath);
                renderer.sortingLayerName = GameLayers.Sorting.Enemies;
                var animator = visual.AddComponent<Animator>();
                animator.runtimeAnimatorController = bodyController;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                visual.AddComponent<KagemushaAnimationEvents>();
                // Con SlashTrace có sẵn trong prefab để curve SlashTrace/m_Sprite của clip bind ngay từ đầu.
                var trace = new GameObject("SlashTrace") { layer = GameLayers.Enemy };
                trace.transform.SetParent(visual.transform, false);
                var traceRenderer = trace.AddComponent<SpriteRenderer>();
                traceRenderer.sortingLayerName = GameLayers.Sorting.Enemies;
                traceRenderer.sortingOrder = 1;
                visual.AddComponent<KagemushaTraceVisual>();
                KagemushaAnimator kagemushaAnimator = visual.AddComponent<KagemushaAnimator>();

                root.AddComponent<Health>();
                root.AddComponent<Hurtbox>();
                root.AddComponent<Hitbox>();
                HitFlash flash = root.AddComponent<HitFlash>();
                CombatSetup.AssignFlashShader(flash);

                KagemushaBoss boss = root.AddComponent<KagemushaBoss>();
                var serialized = new SerializedObject(boss);
                serialized.FindProperty("_data").objectReferenceValue = data;
                serialized.FindProperty("_animator").objectReferenceValue = kagemushaAnimator;
                serialized.FindProperty("_fxController").objectReferenceValue = fxController;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Phase0ProjectSetup.EnsureFolder(System.IO.Path.GetDirectoryName(PrefabPath)?.Replace('\\', '/'));
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static KagemushaDataSO EnsureData()
        {
            var data = AssetDatabase.LoadAssetAtPath<KagemushaDataSO>(DataPath);
            if (data != null)
            {
                return data;
            }
            Phase0ProjectSetup.EnsureFolder(System.IO.Path.GetDirectoryName(DataPath)?.Replace('\\', '/'));
            data = ScriptableObject.CreateInstance<KagemushaDataSO>();
            AssetDatabase.CreateAsset(data, DataPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SecretMission] ✔ Tạo {DataPath} (số liệu mặc định từ Boss_Kagemusha_Moveset.json).");
            return data;
        }

        private static Sprite LoadFirstSprite(string sheetPath)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(sheetPath))
            {
                if (asset is Sprite sprite && sprite.name.EndsWith("_0"))
                {
                    return sprite;
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(sheetPath);
        }
    }
}

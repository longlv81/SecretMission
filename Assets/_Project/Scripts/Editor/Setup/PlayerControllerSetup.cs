using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Player;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 1.2 (CLAUDE.md – Roadmap): tạo <c>Data/Player/PlayerStats_Ninja.asset</c>,
    /// vật liệu vật lý không ma sát (tránh dính tường khi nhảy sát), rồi gắn <see cref="PlayerController"/>
    /// vào <c>Player.prefab</c> và nối sẵn tham chiếu (Stats, InputReader, PlayerAnimator).
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Setup Player Controller (1.2).
    /// Idempotent: asset đã có thì giữ nguyên số liệu designer đã chỉnh.
    /// </summary>
    public static class PlayerControllerSetup
    {
        private const string MenuPath = "SecretMission/Setup/Setup Player Controller (1.2)";

        private const string ProjectRoot = "Assets/_Project";
        private const string StatsFolder = ProjectRoot + "/Data/Player";
        private const string StatsPath = StatsFolder + "/PlayerStats_Ninja.asset";
        private const string MaterialsFolder = ProjectRoot + "/Materials";
        private const string NoFrictionPath = MaterialsFolder + "/PhysicsMaterial2D_NoFriction.physicsMaterial2D";
        private const string InputReaderPath = ProjectRoot + "/Input/InputReader_Main.asset";

        [MenuItem(MenuPath, priority = 12)]
        private static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerArtSetup.PrefabPath) == null)
            {
                Debug.LogError("[SecretMission] Chưa có Player.prefab — chạy SecretMission ▸ Setup ▸ Build Player Animations (5.1) trước.");
                return;
            }

            var input = AssetDatabase.LoadAssetAtPath<InputReaderSO>(InputReaderPath);
            if (input == null)
            {
                Debug.LogError($"[SecretMission] Không tìm thấy {InputReaderPath} (Phase 1.1).");
                return;
            }

            PlayerStatsSO stats = EnsureStats();
            PhysicsMaterial2D noFriction = EnsureNoFrictionMaterial();
            WirePrefab(stats, input, noFriction);

            AssetDatabase.SaveAssets();
            Debug.Log("[SecretMission] ✔ Phase 1.2: PlayerController đã gắn vào Player.prefab. Chỉnh số liệu ở " + StatsPath);
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static PlayerStatsSO EnsureStats()
        {
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStatsSO>(StatsPath);
            if (stats != null)
            {
                return stats;
            }

            Phase0ProjectSetup.EnsureFolder(StatsFolder);
            stats = ScriptableObject.CreateInstance<PlayerStatsSO>();
            AssetDatabase.CreateAsset(stats, StatsPath);
            Debug.Log($"[SecretMission] ✔ Tạo {StatsPath}");
            return stats;
        }

        private static PhysicsMaterial2D EnsureNoFrictionMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);
            if (material != null)
            {
                return material;
            }

            Phase0ProjectSetup.EnsureFolder(MaterialsFolder);
            material = new PhysicsMaterial2D { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(material, NoFrictionPath);
            Debug.Log($"[SecretMission] ✔ Tạo {NoFrictionPath}");
            return material;
        }

        private static void WirePrefab(PlayerStatsSO stats, InputReaderSO input, PhysicsMaterial2D noFriction)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(PlayerArtSetup.PrefabPath);
            try
            {
                if (!contents.TryGetComponent(out PlayerController controller))
                {
                    controller = contents.AddComponent<PlayerController>();
                }

                var serializedController = new SerializedObject(controller);
                serializedController.FindProperty("_stats").objectReferenceValue = stats;
                serializedController.FindProperty("_input").objectReferenceValue = input;
                serializedController.FindProperty("_animator").objectReferenceValue = contents.GetComponentInChildren<PlayerAnimator>();
                serializedController.ApplyModifiedPropertiesWithoutUndo();

                if (contents.TryGetComponent(out Collider2D body))
                {
                    body.sharedMaterial = noFriction;
                }

                PrefabUtility.SaveAsPrefabAsset(contents, PlayerArtSetup.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }
}

using System.Linq;
using SecretMission.Core;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 1.6 (CLAUDE.md – Roadmap): đặt <c>Player.prefab</c> vào scene đang mở tại <c>PlayerSpawn</c>
    /// và dựng camera Cinemachine theo hierarchy chuẩn (mục 5.2):
    /// <c>CameraRig/Main Camera</c> (+ CinemachineBrain) và <c>CameraRig/CM_FollowPlayer</c>
    /// (PositionComposer + Confiner2D + PixelPerfect), giới hạn bởi <c>Bounds/CameraConfiner</c>.
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Add Player + Camera To Scene (1.6).
    /// Idempotent: thành phần đã có thì giữ nguyên, chỉ thêm phần còn thiếu.
    /// </summary>
    public static class PlayerCameraSetup
    {
        private const string MenuPath = "SecretMission/Setup/Add Player + Camera To Scene (1.6)";

        private const string SystemsSeparator = "--- SYSTEMS ---";
        private const string EnvironmentSeparator = "--- ENVIRONMENT ---";
        private const string EntitiesSeparator = "--- ENTITIES ---";

        private const string PlayerSpawnName = "PlayerSpawn";
        private const string CameraRigName = "CameraRig";
        private const string FollowCameraName = "CM_FollowPlayer";
        private const string BoundsName = "Bounds";
        private const string ConfinerName = "CameraConfiner";
        private const string GreyboxFloorName = "Greybox_Floor";
        private const string GreyboxFloorSprite = "UI/Skin/UISprite.psd";

        // Tinh chỉnh camera — giá trị khởi điểm, chỉnh tiếp trên CM_FollowPlayer trong Inspector.
        private const float CameraDistance = 10f;
        private static readonly Vector3 FollowDamping = new(0.35f, 0.5f, 0f);
        private static readonly Vector2 DeadZoneSize = new(0.1f, 0.15f);

        /// <summary>Nhìn cao hơn chân nhân vật để thấy nhiều khoảng trời/bục phía trên hơn mặt đất.</summary>
        private static readonly Vector3 FollowTargetOffset = new(0f, 1.5f, 0f);

        // Vùng camera được phép nhìn (world unit) — phải ≥ khung nhìn 30 × 16.875 (480×270 @ PPU 16).
        private static readonly Rect DefaultCameraBounds = new(-30f, -6f, 60f, 30f);

        // Sàn tạm cho Sandbox khi Tilemap_Ground chưa có tile nào.
        private static readonly Vector2 GreyboxFloorSize = new(56f, 2f);
        private static readonly Color GreyboxFloorColor = new(0.36f, 0.25f, 0.18f); // gỗ sẫm

        [MenuItem(MenuPath, priority = 11)]
        private static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            Transform player = AddPlayerAndCamera(scene);
            if (player == null)
            {
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = player.gameObject;
            Debug.Log($"[SecretMission] ✔ Phase 1.6: Player + camera Cinemachine đã có trong {scene.name}. Bấm Play để xem.");
        }

        /// <summary>
        /// Đặt Player tại PlayerSpawn và dựng camera follow + confiner trong <paramref name="scene"/> (không lưu scene).
        /// Dùng chung cho menu 1.6 và công cụ dựng stage (<see cref="StageLayoutBuilder"/>).
        /// </summary>
        /// <returns>Transform của Player, hoặc null nếu thiếu prefab / Main Camera.</returns>
        internal static Transform AddPlayerAndCamera(Scene scene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerArtSetup.PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[SecretMission] Chưa có Player.prefab — chạy SecretMission ▸ Setup ▸ Build Player Animations (5.1) trước.");
                return null;
            }

            Camera mainCamera = FindMainCamera(scene);
            if (mainCamera == null)
            {
                Debug.LogError("[SecretMission] Scene không có Main Camera (tag MainCamera) — tạo scene bằng menu Setup trước.");
                return null;
            }

            Transform environment = FindOrCreateRoot(scene, EnvironmentSeparator);
            Transform entities = FindOrCreateRoot(scene, EntitiesSeparator);

            Transform player = PlacePlayer(scene, prefab, entities);
            EnsureGreyboxFloor(scene, environment);
            EnsureGlobalLightCoversAllSortingLayers(scene);
            PolygonCollider2D confiner = EnsureCameraBounds(environment);
            SetupCinemachine(scene, mainCamera, player, confiner);
            return player;
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────────────────────────── Player ─────────────────────────────

        private static Transform PlacePlayer(Scene scene, GameObject prefab, Transform entities)
        {
            Transform spawn = FindInScene(scene, PlayerSpawnName);
            if (spawn == null)
            {
                spawn = Phase0ProjectSetup.CreateChild(PlayerSpawnName, entities);
            }

            GameObject existing = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .FirstOrDefault(go => PrefabUtility.GetCorrespondingObjectFromSource(go) == prefab);
            if (existing != null)
            {
                Debug.Log("[SecretMission] Scene đã có Player, giữ nguyên.");
                return existing.transform;
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            player.transform.SetParent(entities, false);
            player.transform.position = spawn.position;
            Undo.RegisterCreatedObjectUndo(player, "Add Player");
            return player.transform;
        }

        private static void EnsureGreyboxFloor(Scene scene, Transform environment)
        {
            bool hasGroundTiles = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Tilemap>(true))
                .Any(tilemap => tilemap.gameObject.layer == GameLayers.Ground && tilemap.GetUsedTilesCount() > 0);
            if (hasGroundTiles || FindInScene(scene, GreyboxFloorName) != null)
            {
                return;
            }

            // Mặt sàn trùng y = 0 (vị trí PlayerSpawn mặc định) để Player đứng ngay khi Play.
            Transform floor = Phase0ProjectSetup.CreateChild(GreyboxFloorName, environment);
            floor.gameObject.layer = GameLayers.Ground;
            floor.localPosition = new Vector3(0f, -GreyboxFloorSize.y * 0.5f, 0f);

            var renderer = floor.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(GreyboxFloorSprite);
            renderer.color = GreyboxFloorColor;
            renderer.sortingLayerName = GameLayers.Sorting.Midground;

            // Scale thay vì DrawMode.Sliced: sprite built-in không phải Full Rect nên Sliced báo warning.
            Vector2 spriteSize = renderer.sprite.bounds.size;
            floor.localScale = new Vector3(GreyboxFloorSize.x / spriteSize.x, GreyboxFloorSize.y / spriteSize.y, 1f);

            // BoxCollider2D tự khớp bounds của sprite khi được thêm sau SpriteRenderer.
            floor.gameObject.AddComponent<BoxCollider2D>();

            Debug.Log("[SecretMission] Tilemap_Ground chưa có tile → thêm Greybox_Floor tạm. Xóa khi đã vẽ tilemap.");
        }

        /// <summary>
        /// Global Light2D tạo trước khi có Sorting Layer (Phase 0.4 &lt; 0.5) chỉ chiếu layer Default →
        /// sprite Lit ở layer Player/Midground... hiện đen. Gán lại cho mọi Sorting Layer.
        /// </summary>
        private static void EnsureGlobalLightCoversAllSortingLayers(Scene scene)
        {
            int[] allLayerIds = SortingLayer.layers.Select(layer => layer.id).ToArray();
            foreach (Light2D light in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light2D>(true)))
            {
                if (light.lightType != Light2D.LightType.Global)
                {
                    continue;
                }

                var serializedLight = new SerializedObject(light);
                SerializedProperty targets = serializedLight.FindProperty("m_ApplyToSortingLayers");
                if (targets.arraySize == allLayerIds.Length)
                {
                    continue;
                }

                targets.arraySize = allLayerIds.Length;
                for (int i = 0; i < allLayerIds.Length; i++)
                {
                    targets.GetArrayElementAtIndex(i).intValue = allLayerIds[i];
                }
                serializedLight.ApplyModifiedProperties();
                Debug.Log($"[SecretMission] ✔ {light.name} giờ chiếu sáng {allLayerIds.Length} Sorting Layer.");
            }
        }

        // ───────────────────────────── Camera ─────────────────────────────

        private static PolygonCollider2D EnsureCameraBounds(Transform environment)
        {
            Transform bounds = FindOrCreateChild(environment, BoundsName);
            Transform confinerTransform = FindOrCreateChild(bounds, ConfinerName);
            if (confinerTransform.TryGetComponent(out PolygonCollider2D existing))
            {
                return existing;
            }

            // Layer Ignore Raycast không va chạm với layer dự án nào → trigger này không ảnh hưởng gameplay.
            confinerTransform.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            var polygon = confinerTransform.gameObject.AddComponent<PolygonCollider2D>();
            polygon.isTrigger = true;
            Rect r = DefaultCameraBounds;
            polygon.points = new[]
            {
                new Vector2(r.xMin, r.yMin),
                new Vector2(r.xMax, r.yMin),
                new Vector2(r.xMax, r.yMax),
                new Vector2(r.xMin, r.yMax),
            };
            return polygon;
        }

        private static void SetupCinemachine(Scene scene, Camera mainCamera, Transform player, PolygonCollider2D confiner)
        {
            if (!mainCamera.TryGetComponent(out CinemachineBrain _))
            {
                mainCamera.gameObject.AddComponent<CinemachineBrain>();
            }

            Transform cameraRig = mainCamera.transform.parent;
            if (cameraRig == null)
            {
                cameraRig = Phase0ProjectSetup.CreateChild(CameraRigName, FindOrCreateRoot(scene, SystemsSeparator));
                mainCamera.transform.SetParent(cameraRig, true);
            }

            GameObject follow = FindOrCreateChild(cameraRig, FollowCameraName).gameObject;
            follow.transform.position = new Vector3(player.position.x, player.position.y, -CameraDistance);

            CinemachineCamera virtualCamera = GetOrAdd<CinemachineCamera>(follow);
            virtualCamera.Follow = player;
            LensSettings lens = virtualCamera.Lens;
            lens.OrthographicSize = Phase0ProjectSetup.ReferenceResolutionY / (2f * Phase0ProjectSetup.AssetsPixelsPerUnit);
            virtualCamera.Lens = lens;

            CinemachinePositionComposer composer = GetOrAdd<CinemachinePositionComposer>(follow);
            composer.CameraDistance = CameraDistance;
            composer.Damping = FollowDamping;
            composer.TargetOffset = FollowTargetOffset;
            ScreenComposerSettings composition = composer.Composition;
            composition.DeadZone.Enabled = true;
            composition.DeadZone.Size = DeadZoneSize;
            composer.Composition = composition;

            CinemachineConfiner2D confiner2D = GetOrAdd<CinemachineConfiner2D>(follow);
            confiner2D.BoundingShape2D = confiner;
            confiner2D.InvalidateBoundingShapeCache();

            // Giữ chuyển động camera bám lưới pixel, tránh rung sprite (cần PixelPerfectCamera trên Main Camera).
            GetOrAdd<CinemachinePixelPerfect>(follow);
            // Phase 2.3: nhận rung camera (Cinemachine Impulse) từ PlayerCombatFeedback khi chém trúng / bị đánh.
            GetOrAdd<CinemachineImpulseListener>(follow);

            EditorUtility.SetDirty(follow);
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        private static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        private static Camera FindMainCamera(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(camera => camera.CompareTag("MainCamera"));

        private static Transform FindOrCreateRoot(Scene scene, string name)
        {
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == name);
            return root != null ? root.transform : Phase0ProjectSetup.CreateSeparator(name);
        }

        private static Transform FindOrCreateChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            return child != null ? child : Phase0ProjectSetup.CreateChild(name, parent);
        }

        private static Transform FindInScene(Scene scene, string name) =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == name);
    }
}

using System.Collections.Generic;
using System.Linq;
using SecretMission.Core;
using SecretMission.Gameplay.Enemies.Bosses;
using SecretMission.Gameplay.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Phần màn boss của <see cref="StageLayoutBuilder"/> (Phase 5.6): Stage 03 "Kagemusha Courtyard".
    /// Layout có <c>@arena</c> thì đặt <c>Boss_Kagemusha</c> (prefab từ <see cref="KagemushaBossSetup"/>) ở ô <c>B</c>, dựng
    /// <see cref="KagemushaArena"/> (biên mặt sân, chỗ trú <c>@refuge</c>, cổng chắn kekkai ở cột ngay trước đấu trường,
    /// đèn lồng nguy hiểm <c>!</c> + dây treo) và hạ Global Light cho đêm trăng.
    /// </summary>
    public static partial class StageLayoutBuilder
    {
        private const string Stage03MenuPath = "SecretMission/Level/Build Stage 03 (Kagemusha Courtyard)";
        internal const string Stage03LayoutPath = "Assets/_Project/Data/Levels/Stage03_KagemushaCourtyard_Layout.txt";
        internal const string Stage03ScenePath = "Assets/_Project/Scenes/Stages/Stage_03_KagemushaCourtyard.unity";
        internal const string Stage03LevelDataPath = "Assets/_Project/Data/Levels/Level_Stage03.asset";

        private const string CourtyardManifestPath =
            "Assets/_Project/Art/Environment/Backgrounds/Courtyard/Background_KagemushaCourtyard.json";

        private const string BossName = "Boss_Kagemusha";
        private const string BossArenaName = "Arena_Kagemusha";
        private const string KekkaiName = "KekkaiBarrier";
        private const string RopeName = "LanternRope";
        private const string KekkaiSpritePath = "Assets/_Project/Art/Environment/Props/Prop_KekkaiGate.png";
        private const string RopeSpritePath = "Assets/_Project/Art/Environment/Props/Prop_LanternRope.png";
        private const string DangerZoneSpritePath = "Assets/_Project/Art/VFX/VFX_Kagemusha_DangerZone.png";
        private const string MarkerSpritePath = "Assets/_Project/Art/VFX/VFX_Kagemusha_Marker.png";
        private const string ArenaControllerPath =
            "Assets/_Project/Animations/Environment/KagemushaArena/KagemushaArena_AC.controller";
        private const string LanternWarningSheetPath =
            "Assets/_Project/Art/Environment/KagemushaArena/Arena_Kagemusha_LanternWarning.png";

        /// <summary>Neo nền sân chùa: giữa đấu trường, độ cao camera lúc đánh boss (confiner kẹp đáy ≈ 4.5).</summary>
        private static readonly Vector3 CourtyardParallaxAnchor = new(30f, 4.5f, 0f);

        /// <summary>Đêm trăng: hạ Global Light để tōrō + đèn lồng nổi bật.</summary>
        private const float BossArenaGlobalLight = 0.55f;

        /// <summary>Đỉnh dây đèn trong art cao hơn gốc sprite 55 px (PPU 48) — gốc đặt sao cho đỉnh dây chạm điểm treo.</summary>
        private const float HazardLanternTopAboveFeet = 55f / 48f;

        /// <summary>Tâm thân đèn lồng so với gốc sprite (unit) — chỗ đặt Light2D.</summary>
        private static readonly Vector2 HazardLanternLightOffset = new(0f, 30f / 48f);

        private const float HazardLanternLightRadius = 2.5f;
        private const float RopeThickness = 6f / 16f;

        /// <summary>Rào kết giới: cao quá đỉnh màn hình để không nhảy qua được.</summary>
        private static readonly Vector2 KekkaiColliderSize = new(0.5f, 14f);

        // ───────────────────────────── Entry points ─────────────────────────────

        [MenuItem(Stage03MenuPath, priority = 42)]
        private static void BuildStage03Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            Build(Stage03LayoutPath, Stage03ScenePath, Stage03LevelDataPath);
        }

        [MenuItem(Stage03MenuPath, validate = true)]
        private static bool ValidateBuildStage03() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Gọi từ dòng lệnh (-executeMethod); thoát mã 1 nếu lỗi.</summary>
        public static void BuildStage03() => ExitBatch(Build(Stage03LayoutPath, Stage03ScenePath, Stage03LevelDataPath));

        // ───────────────────────────── Boss arena ─────────────────────────────

        private static void PlaceBossArena(Scene scene, StageLayout layout, Transform entities, StageRespawner respawner,
            Vector3 spawnPosition)
        {
            foreach (string oldName in new[] { BossName, BossArenaName })
            {
                Transform existing = entities.Find(oldName);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }
            }
            if (!layout.HasArena || !CellsOf(layout, StageLayout.Boss).Any())
            {
                return;
            }

            GameObject prefab = KagemushaBossSetup.Build();
            if (prefab == null)
            {
                return;
            }

            Vector2Int bossCell = FirstCellOf(layout, StageLayout.Boss);
            var bossObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            bossObject.name = BossName;
            bossObject.transform.SetParent(entities, false);
            bossObject.transform.position = CellToFeet(bossCell);
            var boss = bossObject.GetComponent<KagemushaBoss>();
            // Quay mặt về phía người chơi bước vào (KagemushaAnimator đọc flipX lúc khởi tạo).
            SpriteRenderer bossRenderer = bossObject.GetComponentInChildren<KagemushaAnimator>().GetComponent<SpriteRenderer>();
            bossRenderer.flipX = spawnPosition.x < bossObject.transform.position.x;

            Transform arenaRoot = Phase0ProjectSetup.CreateChild(BossArenaName, entities);
            var arena = arenaRoot.gameObject.AddComponent<KagemushaArena>();
            FindArenaFloor(layout, bossCell, out int floorMinX, out int floorMaxX);

            GameObject barrier = CreateKekkaiBarrier(layout, arenaRoot, layout.Arena.start - 1);
            KagemushaLanternHazard[] lanterns = CreateHazardLanterns(layout, arenaRoot, floorMinX, floorMaxX);

            var serialized = new SerializedObject(arena);
            serialized.FindProperty("_boss").objectReferenceValue = boss;
            serialized.FindProperty("_respawner").objectReferenceValue = respawner;
            serialized.FindProperty("_barrier").objectReferenceValue = barrier;
            // Bước qua cột đầu tiên của đấu trường một ô mới vào trận — để rào kết giới bật lên không đè người chơi.
            serialized.FindProperty("_encounterStartX").floatValue = layout.Arena.start + 1f;
            serialized.FindProperty("_floorMinX").floatValue = floorMinX;
            serialized.FindProperty("_floorMaxX").floatValue = floorMaxX;
            serialized.FindProperty("_floorY").floatValue = bossCell.y;
            serialized.FindProperty("_dangerSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(DangerZoneSpritePath);
            serialized.FindProperty("_markerSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(MarkerSpritePath);

            SerializedProperty refuges = serialized.FindProperty("_refuges");
            refuges.arraySize = layout.Refuges.Count;
            for (int i = 0; i < layout.Refuges.Count; i++)
            {
                RectInt r = layout.Refuges[i];
                refuges.GetArrayElementAtIndex(i).rectValue = new Rect(r.x, r.y, r.width, r.height);
            }
            SerializedProperty lanternArray = serialized.FindProperty("_lanterns");
            lanternArray.arraySize = lanterns.Length;
            for (int i = 0; i < lanterns.Length; i++)
            {
                lanternArray.GetArrayElementAtIndex(i).objectReferenceValue = lanterns[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetReference(boss, "_arena", arena);

            DimGlobalLight(scene);
        }

        /// <summary>Mặt sân = dải ô liền nhau quanh boss có nền rắn ngay dưới và trống ngang thân. [min, max) theo world x.</summary>
        private static void FindArenaFloor(StageLayout layout, Vector2Int bossCell, out int floorMinX, out int floorMaxX)
        {
            bool IsFloor(int x) => StageLayout.IsSolid(layout.GetCell(x, bossCell.y - 1))
                && !StageLayout.IsSolid(layout.GetCell(x, bossCell.y));

            floorMinX = bossCell.x;
            while (IsFloor(floorMinX - 1))
            {
                floorMinX--;
            }
            floorMaxX = bossCell.x;
            while (IsFloor(floorMaxX + 1))
            {
                floorMaxX++;
            }
            floorMaxX++;
        }

        /// <summary>Độ cao mặt đất (đỉnh ô rắn cao nhất) ở cột <paramref name="x"/>.</summary>
        private static int SurfaceY(StageLayout layout, int x)
        {
            for (int y = layout.Bounds.yMax - 1; y >= layout.Bounds.yMin; y--)
            {
                if (StageLayout.IsStandable(layout.GetCell(x, y)))
                {
                    return y + 1;
                }
            }
            return layout.Bounds.yMin;
        }

        /// <summary>Cổng kết giới (sprite + collider rắn cao, layer Default — không bám mép được). Tắt sẵn, bật khi vào trận.</summary>
        private static GameObject CreateKekkaiBarrier(StageLayout layout, Transform arenaRoot, int column)
        {
            Transform barrier = Phase0ProjectSetup.CreateChild(KekkaiName, arenaRoot);
            barrier.position = new Vector3(column + 0.5f, SurfaceY(layout, column), 0f);
            barrier.gameObject.layer = GameLayers.Default;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(KekkaiSpritePath);
            if (sprite != null)
            {
                CreateSprite(barrier, "Sprite", sprite, GameLayers.Sorting.Props, 3);
            }
            else
            {
                Debug.LogWarning($"[SecretMission] Thiếu {KekkaiSpritePath} — chạy python3 Tools/ArtGen/kagemusha_courtyard.py.");
            }
            var box = barrier.gameObject.AddComponent<BoxCollider2D>();
            box.size = KekkaiColliderSize;
            box.offset = new Vector2(0f, KekkaiColliderSize.y * 0.5f);
            barrier.gameObject.SetActive(false);
            return barrier.gameObject;
        }

        private static KagemushaLanternHazard[] CreateHazardLanterns(StageLayout layout, Transform arenaRoot, int floorMinX,
            int floorMaxX)
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ArenaControllerPath);
            Sprite firstFrame = AssetDatabase.LoadAllAssetRepresentationsAtPath(LanternWarningSheetPath)
                .OfType<Sprite>()
                .FirstOrDefault(sprite => sprite.name.EndsWith("_0"));
            List<Vector2Int> cells = CellsOf(layout, StageLayout.HazardLantern).ToList();
            if (cells.Count > 0 && controller == null)
            {
                Debug.LogError($"[SecretMission] Thiếu {ArenaControllerPath} — chạy python3 Tools/ArtGen/kagemusha_moveset.py.");
                return new KagemushaLanternHazard[0];
            }

            var placed = new List<KagemushaLanternHazard>();
            int index = 0;
            float hangY = float.NaN;
            foreach (Vector2Int cell in cells)
            {
                Vector3 hangPoint = CellToCeiling(cell);
                hangY = hangPoint.y;
                Transform lantern = Phase0ProjectSetup.CreateChild($"Lantern_Hazard_{++index:00}", arenaRoot);
                lantern.position = new Vector3(hangPoint.x, hangPoint.y - HazardLanternTopAboveFeet, 0f);
                var spriteRenderer = lantern.gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = firstFrame;
                spriteRenderer.sortingLayerName = GameLayers.Sorting.Props;
                spriteRenderer.sortingOrder = 1;
                var animator = lantern.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                var hazard = lantern.gameObject.AddComponent<KagemushaLanternHazard>();
                Light2D light = CreateLanternLight(lantern, HazardLanternLightOffset, HazardLanternLightRadius, true);
                SetReference(hazard, "_light", light);
                placed.Add(hazard);
            }

            // Dây treo ngang sân (vẽ sau đèn).
            var rope = AssetDatabase.LoadAssetAtPath<Sprite>(RopeSpritePath);
            if (rope != null && placed.Count > 0)
            {
                SpriteRenderer ropeRenderer = CreateSprite(arenaRoot, RopeName, rope, GameLayers.Sorting.Props, 0);
                ropeRenderer.transform.position = new Vector3((floorMinX + floorMaxX) * 0.5f, hangY, 0f);
                ropeRenderer.drawMode = SpriteDrawMode.Tiled;
                ropeRenderer.size = new Vector2(floorMaxX - floorMinX, RopeThickness);
            }
            return placed.ToArray();
        }

        private static void DimGlobalLight(Scene scene)
        {
            foreach (Light2D light in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light2D>(true)))
            {
                if (light.lightType == Light2D.LightType.Global)
                {
                    light.intensity = BossArenaGlobalLight;
                }
            }
        }
    }
}

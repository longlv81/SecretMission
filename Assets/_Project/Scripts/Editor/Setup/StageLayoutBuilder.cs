using System.Collections.Generic;
using System.IO;
using System.Linq;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Level;
using SecretMission.Gameplay.Player;
using SecretMission.Gameplay.Traps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Dựng scene stage từ file layout ký tự (<see cref="StageLayout"/>, sinh bởi <c>Tools/LevelGen/*.py</c>):
    /// vẽ Tilemap_Ground / Tilemap_OneWayPlatform / Tilemap_Background, đặt PlayerSpawn, địch (Ashigaru, Kumigashira, Samurai),
    /// checkpoint Hokora, cổng ra (mật đạo / torii), bẫy + vật phẩm (prefab menu 4.4/4.5), đèn chōchin / tōrō có Light2D (5.3),
    /// KillZone đáy hố; rồi gắn Player + camera (menu 1.6), nền parallax (menu 5.3), <see cref="StageProgress"/>
    /// (lưu hokora vào file save) và <see cref="LevelManager"/> (điều kiện thắng theo <c>Level_StageXX.asset</c>).
    /// Menu: SecretMission ▸ Level ▸ Build Stage 01 (Castle Gate) / Build Stage 02 (Bamboo Forest) / Build Stage 03
    /// (Kagemusha Courtyard — màn boss, phần đấu trường ở <c>StageLayoutBuilder.BossArena.cs</c>).
    /// Batch:  Unity -batchmode -quit -projectPath . -executeMethod SecretMission.Editor.Setup.StageLayoutBuilder.BuildStage01
    /// (hoặc .BuildStage02 / .BuildStage03)
    /// Idempotent: chạy lại sẽ vẽ lại tile và tạo lại entity theo layout; chỉnh tay trong scene sẽ bị ghi đè
    /// (sửa ở script Python rồi chạy lại).
    /// </summary>
    public static partial class StageLayoutBuilder
    {
        private const string Stage01MenuPath = "SecretMission/Level/Build Stage 01 (Castle Gate)";
        internal const string Stage01LayoutPath = "Assets/_Project/Data/Levels/Stage01_CastleGate_Layout.txt";
        internal const string Stage01ScenePath = "Assets/_Project/Scenes/Stages/Stage_01_CastleGate.unity";
        internal const string Stage01LevelDataPath = "Assets/_Project/Data/Levels/Level_Stage01.asset";
        private const string Stage02MenuPath = "SecretMission/Level/Build Stage 02 (Bamboo Forest)";
        private const string AllStagesMenuPath = "SecretMission/Level/Build All Stages";
        internal const string Stage02LayoutPath = "Assets/_Project/Data/Levels/Stage02_BambooForest_Layout.txt";
        internal const string Stage02ScenePath = "Assets/_Project/Scenes/Stages/Stage_02_BambooForest.unity";
        internal const string Stage02LevelDataPath = "Assets/_Project/Data/Levels/Level_Stage02.asset";
        private const string AshigaruPrefabPath = "Assets/_Project/Prefabs/Enemies/Yari/Enemy_Ashigaru.prefab";
        private const string KumigashiraPrefabPath = "Assets/_Project/Prefabs/Enemies/Yari/Enemy_Kumigashira.prefab";
        private const string SamuraiPrefabPath = "Assets/_Project/Prefabs/Enemies/Katana/Enemy_Samurai.prefab";
        private const string GreyboxSprite = "UI/Skin/UISprite.psd";

        private const string SystemsSeparator = "--- SYSTEMS ---";
        private const string EnvironmentSeparator = "--- ENVIRONMENT ---";
        private const string EntitiesSeparator = "--- ENTITIES ---";
        private const string UiSeparator = "--- UI ---";
        private const string AudioSeparator = "--- AUDIO ---";

        private const string GridName = "Grid";
        private const string BackgroundTilemapName = "Tilemap_Background";
        private const string GroundTilemapName = "Tilemap_Ground";
        private const string ForegroundTilemapName = "Tilemap_Foreground";
        private const string RespawnerName = "StageRespawner";
        private const string StageProgressName = "StageProgress";
        private const string LevelManagerName = "LevelManager";
        private const string InputReaderPath = "Assets/_Project/Input/InputReader_Main.asset";
        private const string GateSealSpritePath = "Assets/_Project/Art/Environment/Props/Prop_GateSeal.png";
        private const string PlayerSpawnName = "PlayerSpawn";
        private const string EnemiesName = "Enemies";
        private const string CheckpointsName = "Checkpoints";
        private const string ExitName = "ExitGate_SecretPassage";
        private const string ToriiExitName = "ExitGate_Torii";
        private const string ToriiSpritePath = "Assets/_Project/Art/Environment/Props/Prop_Torii.png";
        private const string TrapsName = "Traps";
        private const string ItemsName = "Items";
        private const string PropsName = "Props";
        private const string LanternsName = "Lanterns";
        private const string ChochinSpritePath = "Assets/_Project/Art/Environment/Props/Prop_Chochin.png";
        private const string ToroSpritePath = "Assets/_Project/Art/Environment/Props/Prop_Toro.png";
        private const string BoundsName = "Bounds";
        private const string ConfinerName = "CameraConfiner";
        private const string KillZoneName = "KillZone";
        private const string ParallaxName = "Parallax";

        /// <summary>
        /// Vị trí nền parallax đã căn tay trong scene Stage 01 — dùng cho mọi stage (spawn đều ở x ≈ 5, mặt đất y = 0) (nhóm <c>Parallax</c> + offset từng lớp <c>BG_*</c>).
        /// Điểm neo world của mỗi lớp = Root + LayerOffset = (46.1, 12.4); <see cref="ParallaxLayer"/> đọc nó lúc Awake.
        /// Căn lại trong scene thì cập nhật 2 giá trị này để lần build sau không ghi đè.
        /// </summary>
        private static readonly Vector3 Stage01ParallaxRootPosition = new(81.1f, 21.7f, 0f);
        private static readonly Vector3 Stage01ParallaxLayerOffset = new(-35f, -9.3f, 0f);

        /// <summary>Vách trong thành tô tối để đọc rõ là nền (khớp BACKWALL_TINT trong layout_preview.py).</summary>
        private static readonly Color BackwallTint = new(0.38f, 0.34f, 0.42f);

        private const int BackgroundSortingOrder = -10;

        /// <summary>KillZone nằm dưới mặt đất thấp nhất này (unit) — rơi quá đó coi như rơi xuống hào.</summary>
        private const float KillZoneDepthBelowSurface = 5f;
        private const float KillZoneHeight = 6f;

        private const string HokoraSpritePath = "Assets/_Project/Art/Environment/Props/Prop_Hokora.png";
        private const string HokoraLanternSpritePath = "Assets/_Project/Art/Environment/Props/Prop_Hokora_Lantern.png";

        // ── Đèn (5.3). Vị trí tâm lửa khớp Tools/ArtGen/edo_props.py (CHOCHIN_LIGHT_Y, TORO_LIGHT_Y, hokora LANTERN_Y). ──
        private const float PixelsPerUnit = 16f;
        private static readonly Vector2 ChochinLightOffset = new(0f, -9f / PixelsPerUnit);
        private static readonly Vector2 ToroLightOffset = new(0f, 20f / PixelsPerUnit);
        private static readonly Vector2 HokoraLightOffset = new(0f, 17.5f / PixelsPerUnit);
        private static readonly Color LanternLightColor = new(1f, 0.66f, 0.36f);
        private const float ChochinLightRadius = 3.5f;
        private const float ToroLightRadius = 3f;
        private const float HokoraLightRadius = 3.5f;
        private const float LanternLightIntensity = 0.9f;
        private const float LanternLightInnerRadius = 0.3f;
        private const float LanternLightFalloff = 0.6f;

        // Hình khối tạm (greybox): cổng ra (chờ art Phase 5) và hokora khi thiếu sprite.
        private static readonly Vector2 CheckpointTriggerSize = new(2f, 3f);
        private static readonly Color HokoraWood = new(0.55f, 0.4f, 0.26f);
        private static readonly Color HokoraRoof = new(0.24f, 0.27f, 0.35f);
        private static readonly Color DoorFrameWood = new(0.36f, 0.25f, 0.18f);
        private static readonly Color DoorDark = new(0.05f, 0.04f, 0.07f);

        // ───────────────────────────── Entry points ─────────────────────────────

        [MenuItem(Stage01MenuPath, priority = 40)]
        private static void BuildStage01Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            Build(Stage01LayoutPath, Stage01ScenePath, Stage01LevelDataPath);
        }

        [MenuItem(Stage01MenuPath, validate = true)]
        private static bool ValidateBuildStage01() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Stage02MenuPath, priority = 41)]
        private static void BuildStage02Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            Build(Stage02LayoutPath, Stage02ScenePath, Stage02LevelDataPath);
        }

        [MenuItem(Stage02MenuPath, validate = true)]
        private static bool ValidateBuildStage02() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>
        /// Dựng mọi stage (đưa hết vào Build Profiles, để LevelManager chuyển màn được) rồi mở lại Stage 01.
        /// Chạy sau mỗi lần pull code mới: scene trong repo có thể đã dựng từ trước khi có LevelManager / cổng ra mới.
        /// </summary>
        [MenuItem(AllStagesMenuPath, priority = 39)]
        private static void BuildAllStagesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            BuildAll();
        }

        [MenuItem(AllStagesMenuPath, validate = true)]
        private static bool ValidateBuildAllStages() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Gọi từ dòng lệnh (-executeMethod); thoát mã 1 nếu lỗi.</summary>
        public static void BuildAllStages() => ExitBatch(BuildAll());

        private static bool BuildAll()
        {
            // Main Menu + prefab UI trước (danh sách stage + Build Profiles [Bootstrap, MainMenu]), rồi Stage 03, 02, cuối cùng
            // Stage 01: lần dựng cuối để lại scene đang mở là Stage 01 — nơi bắt đầu chơi thử.
            bool ok = MainMenuSetup.Build();
            HudSetup.RebuildPrefabs();   // HUD / Pause / Game Over theo font + bố cục mới nhất
            ok &= Build(Stage03LayoutPath, Stage03ScenePath, Stage03LevelDataPath);
            ok &= Build(Stage02LayoutPath, Stage02ScenePath, Stage02LevelDataPath);
            ok &= Build(Stage01LayoutPath, Stage01ScenePath, Stage01LevelDataPath);
            return ok;
        }

        /// <summary>Gọi từ dòng lệnh (-executeMethod); thoát mã 1 nếu lỗi.</summary>
        public static void BuildStage01() => ExitBatch(Build(Stage01LayoutPath, Stage01ScenePath, Stage01LevelDataPath));

        /// <summary>Gọi từ dòng lệnh (-executeMethod); thoát mã 1 nếu lỗi.</summary>
        public static void BuildStage02() => ExitBatch(Build(Stage02LayoutPath, Stage02ScenePath, Stage02LevelDataPath));

        private static void ExitBatch(bool ok)
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        internal static bool Build(string layoutPath, string scenePath, string levelDataPath)
        {
            // Mở scene TRƯỚC khi load asset: OpenScene (Single) dỡ các asset không còn ai tham chiếu, nên LevelDataSO /
            // tile / prefab load trước đó thành object đã hủy → SetReference ghi null vào scene (LevelManager /
            // StageProgress mất Level, không lưu tiến trình). Scene đã lưu null thì lần build sau lại mất tiếp.
            Scene scene = OpenOrCreateScene(scenePath);

            var levelData = AssetDatabase.LoadAssetAtPath<LevelDataSO>(levelDataPath);
            if (levelData == null)
            {
                Debug.LogWarning($"[SecretMission] Thiếu {levelDataPath} — stage vẫn dựng nhưng không lưu checkpoint vào save.");
            }

            var layoutAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(layoutPath);
            if (layoutAsset == null)
            {
                Debug.LogError($"[SecretMission] Thiếu {layoutPath} — chạy python3 Tools/LevelGen/stage0X_*.py.");
                return false;
            }

            StageLayout layout = StageLayout.Parse(layoutAsset.text);
            Dictionary<char, TileBase> tiles = LoadTiles();
            if (tiles == null)
            {
                Debug.LogError("[SecretMission] Thiếu RuleTile — chạy menu Build Edo Tiles + Palette (5.2) trước.");
                return false;
            }
            Dictionary<char, GameObject> enemyPrefabs = LoadEnemyPrefabs(layout);
            Dictionary<char, GameObject> objectPrefabs = LoadObjectPrefabs(layout);
            if (enemyPrefabs == null || objectPrefabs == null)
            {
                return false;
            }

            Transform systems = FindOrCreateRoot(scene, SystemsSeparator);
            Transform environment = FindOrCreateRoot(scene, EnvironmentSeparator);
            Transform entities = FindOrCreateRoot(scene, EntitiesSeparator);

            PaintTilemaps(layout, tiles, environment);

            Transform spawn = FindOrCreateChild(entities, PlayerSpawnName);
            spawn.position = CellToFeet(FirstCellOf(layout, StageLayout.PlayerSpawn));

            StageRespawner respawner = EnsureRespawner(systems, spawn);
            PlaceEnemies(layout, enemyPrefabs, entities);
            PlaceTrapsAndItems(layout, objectPrefabs, entities);
            PlaceLoreScrolls(layout, entities);   // cuộn makimono Codex (@scroll) — StageLayoutBuilder.Scrolls.cs
            PlaceLanterns(layout, environment);
            Checkpoint[] checkpoints = PlaceCheckpoints(layout, entities, respawner);
            ExitGate exitGate = PlaceExit(layout, entities);
            // Màn boss (@arena): Kagemusha + đấu trường (cổng chắn, chỗ trú Tempest, đèn lồng rơi lửa).
            PlaceBossArena(scene, layout, entities, respawner, spawn.position);
            EnsureKillZone(layout, environment, respawner);

            Transform player = PlayerCameraSetup.AddPlayerAndCamera(scene);
            if (player == null)
            {
                return false;
            }
            player.position = spawn.position;
            StageProgress progress = EnsureStageProgress(systems, levelData, respawner, player, checkpoints);
            LevelManager levelManager = EnsureLevelManager(systems, levelData, exitGate, progress);
            // Phase 6.1 / 6.2: HUD + Pause Menu + EventSystem, nối kênh OnLevelCompleted / OnObjectiveProgressChanged.
            HudSetup.AddToScene(scene, levelManager);
            FitCameraConfiner(layout, environment);

            // Đặt Main Camera về chỗ camera follow sẽ nhìn lúc bắt đầu.
            Camera mainCamera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .First(camera => camera.CompareTag("MainCamera"));
            mainCamera.transform.position = new Vector3(spawn.position.x, spawn.position.y, mainCamera.transform.position.z);
            if (layout.Background == StageLayout.BackgroundCourtyard)
            {
                // Sân chùa đêm (Tools/ArtGen/kagemusha_courtyard.py), neo giữa đấu trường.
                if (EnvironmentArtSetup.AddParallax(scene, CourtyardManifestPath, recreate: true))
                {
                    PlaceParallax(environment, CourtyardParallaxAnchor, Vector3.zero);
                }
            }
            else if (EnvironmentArtSetup.AddParallax(scene))
            {
                PlaceParallax(environment, Stage01ParallaxRootPosition, Stage01ParallaxLayerOffset);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            AddToBuildSettings(scenePath);

            var symbols = layout.NonEmptyCells().Select(c => c.Symbol).ToList();
            Debug.Log($"[SecretMission] ✔ {layout.Name}: {layout.Width}×{layout.Height} ô, {layout.Acts.Count} hồi, " +
                      $"{symbols.Count(StageLayout.IsEnemy)} địch, {symbols.Count(StageLayout.IsTrap)} ô bẫy, " +
                      $"{symbols.Count(StageLayout.IsItem)} vật phẩm, {layout.Scrolls.Count} cuộn Codex, " +
                      $"{symbols.Count(StageLayout.IsLight)} đèn → {scenePath}. " +
                      "Bấm Play để chơi thử.");
            return true;
        }

        // ───────────────────────────── Scene ─────────────────────────────

        private static Scene OpenOrCreateScene(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
            {
                return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            Phase0ProjectSetup.EnsureFolder(Path.GetDirectoryName(scenePath)?.Replace('\\', '/'));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Hierarchy chuẩn — CLAUDE.md mục 5.2
            Transform systems = Phase0ProjectSetup.CreateSeparator(SystemsSeparator);
            Phase0ProjectSetup.CreateSeparator(EnvironmentSeparator);
            Phase0ProjectSetup.CreateSeparator(EntitiesSeparator);
            Phase0ProjectSetup.CreateSeparator(UiSeparator);
            Phase0ProjectSetup.CreateSeparator(AudioSeparator);

            Phase0ProjectSetup.CreateMainCamera(Phase0ProjectSetup.CreateChild("CameraRig", systems));
            Phase0ProjectSetup.CreateGlobalLight(systems);
            EditorSceneManager.SaveScene(scene, scenePath);
            return scene;
        }

        private static void AddToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == scenePath))
            {
                return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            FirstScreenSetup.EnsureBuildOrder();
        }

        // ───────────────────────────── Tilemaps ─────────────────────────────

        private static Dictionary<char, TileBase> LoadTiles()
        {
            var tiles = new Dictionary<char, TileBase>
            {
                [StageLayout.Earth] = AssetDatabase.LoadAssetAtPath<TileBase>(EnvironmentArtSetup.RuleTilePath("Earth")),
                [StageLayout.Ishigaki] = AssetDatabase.LoadAssetAtPath<TileBase>(EnvironmentArtSetup.RuleTilePath("Ishigaki")),
                [StageLayout.Kawara] = AssetDatabase.LoadAssetAtPath<TileBase>(EnvironmentArtSetup.RuleTilePath("Kawara")),
                [StageLayout.Plank] = AssetDatabase.LoadAssetAtPath<TileBase>(EnvironmentArtSetup.RuleTilePath("WoodPlatform")),
            };
            return tiles.Values.Any(tile => tile == null) ? null : tiles;
        }

        private static void PaintTilemaps(StageLayout layout, Dictionary<char, TileBase> tiles, Transform environment)
        {
            Transform grid = FindOrCreateChild(environment, GridName);
            if (!grid.TryGetComponent(out Grid _))
            {
                grid.gameObject.AddComponent<Grid>();
            }

            Tilemap background = EnsureTilemap(grid, BackgroundTilemapName, GameLayers.Sorting.Background, BackgroundSortingOrder);
            background.color = BackwallTint;
            Tilemap ground = EnsureGroundTilemap(grid);
            Tilemap oneWay = EnvironmentArtSetup.EnsureOneWayTilemap(grid);
            EnsureTilemap(grid, ForegroundTilemapName, GameLayers.Sorting.Foreground, 0);

            var groundCells = new List<Vector3Int>();
            var groundTiles = new List<TileBase>();
            var plankCells = new List<Vector3Int>();
            foreach ((Vector2Int cell, char symbol) in layout.NonEmptyCells())
            {
                if (StageLayout.IsSolid(symbol))
                {
                    groundCells.Add((Vector3Int)cell);
                    groundTiles.Add(tiles[symbol]);
                }
                else if (symbol == StageLayout.Plank)
                {
                    plankCells.Add((Vector3Int)cell);
                }
            }

            var backCells = new HashSet<Vector3Int>();
            foreach (RectInt rect in layout.Backwalls)
            {
                foreach (Vector2Int cell in rect.allPositionsWithin)
                {
                    backCells.Add((Vector3Int)cell);
                }
            }

            Paint(ground, groundCells, groundTiles);
            Paint(oneWay, plankCells, Enumerable.Repeat(tiles[StageLayout.Plank], plankCells.Count).ToList());
            Paint(background, backCells.ToList(), Enumerable.Repeat(tiles[StageLayout.Ishigaki], backCells.Count).ToList());
            RebuildColliders(ground);
            RebuildColliders(oneWay);
        }

        private static void Paint(Tilemap tilemap, List<Vector3Int> cells, List<TileBase> tiles)
        {
            tilemap.ClearAllTiles();
            tilemap.SetTiles(cells.ToArray(), tiles.ToArray());
            tilemap.CompressBounds();
            EditorUtility.SetDirty(tilemap);
        }

        /// <summary>
        /// CompositeCollider2D lưu sẵn hình va chạm (m_ColliderPaths) vào scene. TilemapCollider2D chỉ dựng lại hình ở
        /// frame Editor kế tiếp, mà builder vẽ tile rồi lưu scene ngay trong cùng frame → scene mới (Stage 02 dựng lần đầu)
        /// bị lưu với composite rỗng, Ninja rơi xuyên đất. Ép dựng hình trước khi lưu.
        /// </summary>
        private static void RebuildColliders(Tilemap tilemap)
        {
            if (tilemap.TryGetComponent(out TilemapCollider2D tilemapCollider))
            {
                tilemapCollider.ProcessTilemapChanges();
                EditorUtility.SetDirty(tilemapCollider);
            }
            if (tilemap.TryGetComponent(out CompositeCollider2D composite))
            {
                composite.GenerateGeometry();
                EditorUtility.SetDirty(composite);
            }
        }

        private static Tilemap EnsureTilemap(Transform grid, string name, string sortingLayer, int sortingOrder)
        {
            GameObject tilemapObject = FindOrCreateChild(grid, name).gameObject;
            Tilemap tilemap = GetOrAdd<Tilemap>(tilemapObject);
            TilemapRenderer tilemapRenderer = GetOrAdd<TilemapRenderer>(tilemapObject);
            tilemapRenderer.sortingLayerName = sortingLayer;
            tilemapRenderer.sortingOrder = sortingOrder;
            return tilemap;
        }

        /// <summary>Địa hình rắn: layer Ground + collider gộp (Composite) để nhân vật không vấp mép ô.</summary>
        private static Tilemap EnsureGroundTilemap(Transform grid)
        {
            Tilemap tilemap = EnsureTilemap(grid, GroundTilemapName, GameLayers.Sorting.Midground, 0);
            GameObject tilemapObject = tilemap.gameObject;
            tilemapObject.layer = GameLayers.Ground;
            if (!tilemapObject.TryGetComponent(out Rigidbody2D _))
            {
                tilemapObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            }
            if (!tilemapObject.TryGetComponent(out CompositeCollider2D _))
            {
                tilemapObject.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            }
            if (!tilemapObject.TryGetComponent(out TilemapCollider2D _))
            {
                tilemapObject.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
            }
            return tilemap;
        }

        // ───────────────────────────── Entities ─────────────────────────────

        private static StageRespawner EnsureRespawner(Transform systems, Transform spawn)
        {
            StageRespawner respawner = GetOrAdd<StageRespawner>(FindOrCreateChild(systems, RespawnerName).gameObject);
            SetReference(respawner, "_initialPoint", spawn);
            return respawner;
        }

        /// <summary>
        /// Ký hiệu địch → prefab. Mỗi prefab đã mang sẵn <c>EnemyData_*.asset</c> (chỉ số + moveset) trong
        /// <c>EnemyController._data</c>, nên builder chỉ cần đặt instance.
        /// </summary>
        private static Dictionary<char, GameObject> LoadEnemyPrefabs(StageLayout layout) =>
            LoadPrefabsFor(layout, new Dictionary<char, string>
            {
                [StageLayout.Ashigaru] = AshigaruPrefabPath,
                [StageLayout.Kumigashira] = KumigashiraPrefabPath,
                [StageLayout.Samurai] = SamuraiPrefabPath,
            }, "chạy Build Ashigaru / Kumigashira Animations (5.4) hoặc python3 Tools/ArtGen/samurai_sprites.py");

        /// <summary>Prefab bẫy + vật phẩm (menu 4.4/4.5). Thiếu thì tự dựng một lần rồi đọc lại.</summary>
        private static Dictionary<char, GameObject> LoadObjectPrefabs(StageLayout layout)
        {
            var paths = new Dictionary<char, string>
            {
                [StageLayout.Makibishi] = LevelObjectsSetup.TrapPrefabPath("Makibishi"),
                [StageLayout.Trapdoor] = LevelObjectsSetup.TrapPrefabPath("BambooTrapdoor"),
                [StageLayout.SwingingLog] = LevelObjectsSetup.TrapPrefabPath("SwingingLog"),
                [StageLayout.Onigiri] = LevelObjectsSetup.ItemPrefabPath("Onigiri"),
                [StageLayout.Sake] = LevelObjectsSetup.ItemPrefabPath("Sake"),
                [StageLayout.Koban] = LevelObjectsSetup.ItemPrefabPath("Koban"),
            };
            var used = new HashSet<char>(layout.NonEmptyCells().Select(c => c.Symbol));
            if (paths.Any(pair => used.Contains(pair.Key) && AssetDatabase.LoadAssetAtPath<GameObject>(pair.Value) == null))
            {
                Debug.Log("[SecretMission] Chưa có prefab bẫy / vật phẩm → chạy Build Traps + Items (4.4, 4.5).");
                LevelObjectsSetup.BuildAll();
            }
            return LoadPrefabsFor(layout, paths, "chạy menu Build Traps + Items (4.4, 4.5)");
        }

        /// <summary>Chỉ đòi prefab của những ký hiệu layout thực sự dùng. Thiếu → log lỗi, trả về null.</summary>
        private static Dictionary<char, GameObject> LoadPrefabsFor(StageLayout layout, Dictionary<char, string> paths, string hint)
        {
            var used = new HashSet<char>(layout.NonEmptyCells().Select(c => c.Symbol));
            var prefabs = new Dictionary<char, GameObject>();
            foreach ((char symbol, string path) in paths)
            {
                if (!used.Contains(symbol))
                {
                    continue;
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError($"[SecretMission] Layout dùng '{symbol}' nhưng thiếu {path} — {hint}.");
                    return null;
                }
                prefabs[symbol] = prefab;
            }
            return prefabs;
        }

        private static void PlaceEnemies(StageLayout layout, Dictionary<char, GameObject> prefabs, Transform entities)
        {
            Transform enemies = RecreateChild(entities, EnemiesName);
            foreach ((char symbol, GameObject prefab) in prefabs)
            {
                // Đánh số riêng theo loại (Enemy_Ashigaru_01…, Enemy_Kumigashira_01…), trái → phải.
                int index = 0;
                foreach (Vector2Int cell in CellsOf(layout, symbol))
                {
                    Transform act = FindOrCreateChild(enemies, layout.ActAt(cell.x).Name ?? "Act");
                    var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, entities.gameObject.scene);
                    enemy.name = $"{prefab.name}_{++index:00}";
                    enemy.transform.SetParent(act, false);
                    enemy.transform.position = CellToFeet(cell);
                }
            }
        }

        /// <summary>
        /// Bẫy → <c>--- ENTITIES ---/Traps</c>, vật phẩm → <c>/Items</c>. Gốc prefab (LevelObjectsSetup):
        /// makibishi + vật phẩm = chân ô; cửa sập = bản lề trái ở mặt sàn (đỉnh ô 'D'); khúc gỗ = điểm treo (đỉnh ô 'L').
        /// </summary>
        private static void PlaceTrapsAndItems(StageLayout layout, Dictionary<char, GameObject> prefabs, Transform entities)
        {
            Transform traps = RecreateChild(entities, TrapsName);
            Transform items = RecreateChild(entities, ItemsName);
            foreach ((char symbol, GameObject prefab) in prefabs)
            {
                Transform group = StageLayout.IsItem(symbol) ? items : traps;
                int index = 0;
                foreach (Vector2Int cell in CellsOf(layout, symbol))
                {
                    Vector3 position;
                    if (symbol == StageLayout.Trapdoor)
                    {
                        // Mỗi cửa rộng TrapdoorWidth ô: chỉ đặt ở ô đầu của từng cặp trong dải 'D' liền nhau.
                        int runStart = cell.x;
                        while (layout.GetCell(runStart - 1, cell.y) == StageLayout.Trapdoor)
                        {
                            runStart--;
                        }
                        if ((cell.x - runStart) % StageLayout.TrapdoorWidth != 0)
                        {
                            continue;
                        }
                        position = new Vector3(cell.x, cell.y + 1, 0f);
                    }
                    else if (StageLayout.IsHanging(symbol))
                    {
                        position = CellToCeiling(cell);
                    }
                    else
                    {
                        position = CellToFeet(cell);
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, entities.gameObject.scene);
                    instance.name = $"{prefab.name}_{++index:00}";
                    instance.transform.SetParent(group, false);
                    instance.transform.position = position;
                    if (symbol == StageLayout.SwingingLog && instance.TryGetComponent(out SwingingLog log))
                    {
                        // Khúc gỗ kề nhau lắc ngược pha: luôn có một nhịp để đi qua.
                        SetFloat(log, "_phase", (index - 1) % 2 * 0.5f);
                    }
                }
            }
        }

        /// <summary>Đèn chōchin (treo) / tōrō (đứng) → <c>--- ENVIRONMENT ---/Props/Lanterns</c>, mỗi đèn một Light2D chập chờn.</summary>
        private static void PlaceLanterns(StageLayout layout, Transform environment)
        {
            Transform lanterns = RecreateChild(FindOrCreateChild(environment, PropsName), LanternsName);
            var chochin = AssetDatabase.LoadAssetAtPath<Sprite>(ChochinSpritePath);
            var toro = AssetDatabase.LoadAssetAtPath<Sprite>(ToroSpritePath);
            if (layout.NonEmptyCells().Any(c => StageLayout.IsLight(c.Symbol)) && (chochin == null || toro == null))
            {
                Debug.LogWarning("[SecretMission] Thiếu Prop_Chochin / Prop_Toro — đèn chỉ có Light2D. " +
                                 "Chạy python3 Tools/ArtGen/edo_props.py.");
            }

            int chochinIndex = 0;
            foreach (Vector2Int cell in CellsOf(layout, StageLayout.Chochin))
            {
                Transform lantern = Phase0ProjectSetup.CreateChild($"Chochin_{++chochinIndex:00}", lanterns);
                lantern.position = CellToCeiling(cell);
                if (chochin != null)
                {
                    CreateSprite(lantern, "Sprite", chochin, GameLayers.Sorting.Props, 0);
                }
                CreateLanternLight(lantern, ChochinLightOffset, ChochinLightRadius, true);
            }

            int toroIndex = 0;
            foreach (Vector2Int cell in CellsOf(layout, StageLayout.Toro))
            {
                Transform lantern = Phase0ProjectSetup.CreateChild($"Toro_{++toroIndex:00}", lanterns);
                lantern.position = CellToFeet(cell);
                if (toro != null)
                {
                    CreateSprite(lantern, "Sprite", toro, GameLayers.Sorting.Props, 0);
                }
                CreateLanternLight(lantern, ToroLightOffset, ToroLightRadius, true);
            }
        }

        /// <summary>Point Light2D ấm tại tâm lửa, chiếu mọi Sorting Layer; <see cref="LanternFlicker"/> làm chập chờn.</summary>
        internal static Light2D CreateLanternLight(Transform parent, Vector2 offset, float radius, bool enabled)
        {
            Transform lightTransform = Phase0ProjectSetup.CreateChild("Light2D", parent);
            lightTransform.localPosition = offset;
            var light = lightTransform.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = LanternLightColor;
            light.intensity = LanternLightIntensity;
            light.pointLightInnerRadius = LanternLightInnerRadius;
            light.pointLightOuterRadius = radius;
            light.falloffIntensity = LanternLightFalloff;
            light.enabled = enabled;

            var serializedLight = new SerializedObject(light);
            SerializedProperty targets = serializedLight.FindProperty("m_ApplyToSortingLayers");
            int[] allLayerIds = SortingLayer.layers.Select(layer => layer.id).ToArray();
            targets.arraySize = allLayerIds.Length;
            for (int i = 0; i < allLayerIds.Length; i++)
            {
                targets.GetArrayElementAtIndex(i).intValue = allLayerIds[i];
            }
            serializedLight.ApplyModifiedPropertiesWithoutUndo();

            lightTransform.gameObject.AddComponent<LanternFlicker>();
            return light;
        }

        private static Checkpoint[] PlaceCheckpoints(StageLayout layout, Transform entities, StageRespawner respawner)
        {
            Transform checkpoints = RecreateChild(entities, CheckpointsName);
            var shrineSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HokoraSpritePath);
            var lanternSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HokoraLanternSpritePath);
            if (shrineSprite == null || lanternSprite == null)
            {
                Debug.LogWarning($"[SecretMission] Thiếu {HokoraSpritePath} — hokora dùng greybox. Chạy python3 Tools/ArtGen/edo_props.py.");
            }
            var placed = new List<Checkpoint>();
            int index = 0;
            foreach (Vector2Int cell in CellsOf(layout, StageLayout.Hokora))
            {
                Transform hokora = Phase0ProjectSetup.CreateChild($"Checkpoint_Hokora_{++index:00}", checkpoints);
                hokora.position = CellToFeet(cell);
                hokora.gameObject.layer = GameLayers.Interactable;

                var trigger = hokora.gameObject.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = CheckpointTriggerSize;
                trigger.offset = new Vector2(0f, CheckpointTriggerSize.y * 0.5f);

                SpriteRenderer lantern = CreateHokoraVisual(hokora, shrineSprite, lanternSprite);
                // Đèn hokora chỉ sáng khi là điểm hồi sinh hiện tại (Checkpoint bật / tắt).
                Light2D lanternLight = CreateLanternLight(hokora, HokoraLightOffset, HokoraLightRadius, false);

                var checkpoint = hokora.gameObject.AddComponent<Checkpoint>();
                SetReference(checkpoint, "_respawner", respawner);
                SetReference(checkpoint, "_lantern", lantern);
                SetReference(checkpoint, "_lanternLight", lanternLight);
                // Id cố định theo thứ tự trái → phải trong layout: build lại scene không làm mất save.
                SetString(checkpoint, "_checkpointId", hokora.name);
                placed.Add(checkpoint);
            }
            return placed.ToArray();
        }

        /// <summary>
        /// Art hokora (Tools/ArtGen/edo_props.py): thân đền + lớp đèn lồng chōchin cùng canvas, cùng pivot đáy giữa
        /// → đặt chồng tại chân ô. Đèn lồng là sprite giấy trắng riêng để <see cref="Checkpoint"/> tô màu tắt/bật.
        /// Thiếu PNG thì quay về khối greybox cũ. Trả về SpriteRenderer của đèn lồng.
        /// </summary>
        private static SpriteRenderer CreateHokoraVisual(Transform hokora, Sprite shrineSprite, Sprite lanternSprite)
        {
            if (shrineSprite == null || lanternSprite == null)
            {
                CreateBox(hokora, "Body", new Rect(-0.6f, 0f, 1.2f, 1.3f), HokoraWood, GameLayers.Sorting.Props, 0);
                CreateBox(hokora, "Roof", new Rect(-0.85f, 1.3f, 1.7f, 0.35f), HokoraRoof, GameLayers.Sorting.Props, 1);
                return CreateBox(hokora, "Lantern", new Rect(-0.2f, 0.35f, 0.4f, 0.5f),
                    Color.white, GameLayers.Sorting.Props, 2);
            }

            CreateSprite(hokora, "Shrine", shrineSprite, GameLayers.Sorting.Props, 0);
            return CreateSprite(hokora, "Lantern", lanternSprite, GameLayers.Sorting.Props, 1);
        }

        private static StageProgress EnsureStageProgress(Transform systems, LevelDataSO levelData, StageRespawner respawner,
            Transform player, Checkpoint[] checkpoints)
        {
            StageProgress progress = GetOrAdd<StageProgress>(FindOrCreateChild(systems, StageProgressName).gameObject);
            SetReference(progress, "_level", levelData);
            SetReference(progress, "_respawner", respawner);
            SetReference(progress, "_player", player.GetComponent<Rigidbody2D>());
            // Phase 2.5: Ninja tử trận → StageRespawner hồi sinh tại hokora gần nhất.
            SetReference(respawner, "_player", player.GetComponent<PlayerController>());

            var serialized = new SerializedObject(progress);
            SerializedProperty array = serialized.FindProperty("_checkpoints");
            array.arraySize = checkpoints.Length;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = checkpoints[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return progress;
        }

        /// <summary>Phase 4.1: LevelManager chọn điều kiện thắng theo LevelDataSO (Journey / Purge).</summary>
        private static LevelManager EnsureLevelManager(Transform systems, LevelDataSO levelData, ExitGate exitGate,
            StageProgress progress)
        {
            LevelManager manager = GetOrAdd<LevelManager>(FindOrCreateChild(systems, LevelManagerName).gameObject);
            SetReference(manager, "_level", levelData);
            SetReference(manager, "_exitGate", exitGate);
            SetReference(manager, "_stageProgress", progress);
            SetReference(manager, "_input", AssetDatabase.LoadAssetAtPath<InputReaderSO>(InputReaderPath));
            return manager;
        }

        /// <summary>
        /// Điểm B (Phase 4.2): trigger <see cref="ExitGate"/> trên layer Interactable. Hình: mật đạo (khung gỗ + lối tối,
        /// mặc định) hoặc cổng torii (<c>@exit torii</c>, sprite Prop_Torii). Con <c>Seal</c> (bùa niêm phong) chỉ hiện
        /// khi màn Purge khóa cổng.
        /// </summary>
        private static ExitGate PlaceExit(StageLayout layout, Transform entities)
        {
            foreach (string oldName in new[] { ExitName, ToriiExitName })
            {
                Transform existing = entities.Find(oldName);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }
            }

            bool isTorii = layout.ExitStyle == StageLayout.ExitStyleTorii;
            var toriiSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ToriiSpritePath);
            if (isTorii && toriiSprite == null)
            {
                Debug.LogWarning($"[SecretMission] Thiếu {ToriiSpritePath} — cổng ra dùng khung mật đạo. Chạy python3 Tools/ArtGen/edo_props.py.");
            }
            var sealSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GateSealSpritePath);
            ExitGate gate = null;
            foreach (Vector2Int cell in CellsOf(layout, StageLayout.Exit))
            {
                Transform exit = Phase0ProjectSetup.CreateChild(isTorii ? ToriiExitName : ExitName, entities);
                exit.position = CellToFeet(cell);
                exit.gameObject.layer = GameLayers.Interactable;
                if (isTorii && toriiSprite != null)
                {
                    CreateSprite(exit, "Torii", toriiSprite, GameLayers.Sorting.Props, 0);
                }
                else
                {
                    CreateBox(exit, "Opening", new Rect(-1f, 0f, 2f, 3f), DoorDark, GameLayers.Sorting.Props, 0);
                    CreateBox(exit, "Post_L", new Rect(-1.3f, 0f, 0.3f, 3.3f), DoorFrameWood, GameLayers.Sorting.Props, 1);
                    CreateBox(exit, "Post_R", new Rect(1f, 0f, 0.3f, 3.3f), DoorFrameWood, GameLayers.Sorting.Props, 1);
                    CreateBox(exit, "Lintel", new Rect(-1.5f, 3f, 3f, 0.35f), DoorFrameWood, GameLayers.Sorting.Props, 1);
                }

                var trigger = exit.gameObject.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.offset = new Vector2(0f, 1.5f);
                trigger.size = new Vector2(2f, 3f);
                gate = exit.gameObject.AddComponent<ExitGate>();
                SetReference(gate, "_input", AssetDatabase.LoadAssetAtPath<InputReaderSO>(InputReaderPath));

                GameObject seal = sealSprite != null
                    ? CreateSprite(exit, "Seal", sealSprite, GameLayers.Sorting.Props, 2).gameObject
                    : CreateBox(exit, "Seal", new Rect(-1f, 0f, 2f, 3f), DoorFrameWood, GameLayers.Sorting.Props, 2).gameObject;
                seal.SetActive(false);
                SetReference(gate, "_sealVisual", seal);
            }
            return gate;
        }

        private static void EnsureKillZone(StageLayout layout, Transform environment, StageRespawner respawner)
        {
            Transform bounds = FindOrCreateChild(environment, BoundsName);
            GameObject zone = FindOrCreateChild(bounds, KillZoneName).gameObject;
            zone.layer = GameLayers.Trap;

            RectInt area = layout.Bounds;
            float top = -KillZoneDepthBelowSurface;
            zone.transform.position = new Vector3(area.center.x, top - KillZoneHeight * 0.5f, 0f);

            BoxCollider2D box = GetOrAdd<BoxCollider2D>(zone);
            box.isTrigger = true;
            box.offset = Vector2.zero;
            box.size = new Vector2(area.width + 2f, KillZoneHeight);

            SetReference(GetOrAdd<KillZone>(zone), "_respawner", respawner);
        }

        private static void FitCameraConfiner(StageLayout layout, Transform environment)
        {
            Transform confiner = environment.Find($"{BoundsName}/{ConfinerName}");
            if (confiner == null || !confiner.TryGetComponent(out PolygonCollider2D polygon))
            {
                return;
            }

            RectInt r = layout.Bounds;
            confiner.position = Vector3.zero;
            polygon.points = new[]
            {
                new Vector2(r.xMin, r.yMin),
                new Vector2(r.xMax, r.yMin),
                new Vector2(r.xMax, r.yMax),
                new Vector2(r.xMin, r.yMax),
            };
            EditorUtility.SetDirty(polygon);
        }

        /// <summary>
        /// AddParallax neo mọi lớp tại Main Camera; ghi đè bằng vị trí đã căn tay để build lại giữ nguyên bố cục nền.
        /// </summary>
        private static void PlaceParallax(Transform environment, Vector3 rootPosition, Vector3 layerOffset)
        {
            Transform parallax = environment.Find(ParallaxName);
            if (parallax == null)
            {
                return;
            }

            parallax.localPosition = rootPosition;
            foreach (Transform layer in parallax)
            {
                layer.localPosition = layerOffset;
            }
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        /// <summary>Chân nhân vật / đáy vật thể: giữa ô theo X, mép dưới ô theo Y.</summary>
        private static Vector3 CellToFeet(Vector2Int cell) => new(cell.x + 0.5f, cell.y, 0f);

        /// <summary>Điểm treo của vật treo trần: giữa ô theo X, mép trên ô (= đáy ô trần) theo Y.</summary>
        private static Vector3 CellToCeiling(Vector2Int cell) => new(cell.x + 0.5f, cell.y + 1, 0f);

        private static IEnumerable<Vector2Int> CellsOf(StageLayout layout, char symbol) =>
            layout.NonEmptyCells().Where(c => c.Symbol == symbol).Select(c => c.Cell).OrderBy(c => c.x).ThenBy(c => c.y);

        private static Vector2Int FirstCellOf(StageLayout layout, char symbol) => CellsOf(layout, symbol).First();

        private static SpriteRenderer CreateBox(Transform parent, string name, Rect rect, Color color,
            string sortingLayer, int sortingOrder)
        {
            Transform box = Phase0ProjectSetup.CreateChild(name, parent);
            var spriteRenderer = box.gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(GreyboxSprite);
            spriteRenderer.color = color;
            spriteRenderer.sortingLayerName = sortingLayer;
            spriteRenderer.sortingOrder = sortingOrder;

            // Scale thay vì DrawMode.Sliced (sprite built-in không Full Rect — xem PlayerCameraSetup).
            Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
            box.localPosition = rect.center;
            box.localScale = new Vector3(rect.width / spriteSize.x, rect.height / spriteSize.y, 1f);
            return spriteRenderer;
        }

        private static SpriteRenderer CreateSprite(Transform parent, string name, Sprite sprite, string sortingLayer,
            int sortingOrder)
        {
            Transform child = Phase0ProjectSetup.CreateChild(name, parent);
            var spriteRenderer = child.gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingLayerName = sortingLayer;
            spriteRenderer.sortingOrder = sortingOrder;
            return spriteRenderer;
        }

        private static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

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

        /// <summary>Xóa nhóm cũ rồi tạo lại — đảm bảo entity khớp layout sau mỗi lần build.</summary>
        private static Transform RecreateChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
            return Phase0ProjectSetup.CreateChild(name, parent);
        }
    }
}

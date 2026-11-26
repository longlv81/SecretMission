using System;
using System.Collections.Generic;
using System.Linq;
using SecretMission.Core;
using SecretMission.Gameplay.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 5.2 + 5.3 (CLAUDE.md – Roadmap): từ tileset / nền parallax và manifest
    /// <c>Art/Environment/Environment_Edo.json</c> (sinh bởi <c>Tools/ArtGen/edo_environment.py</c>):
    /// <list type="bullet">
    /// <item>SecretMission ▸ Setup ▸ Build Edo Tiles + Palette (5.2): sinh <c>RuleTile_&lt;Name&gt;.asset</c> (auto-tile
    /// blob 47 cho địa hình, trái/phải cho ván một chiều) và Tile Palette <c>Palette_Edo</c>.</item>
    /// <item>SecretMission ▸ Setup ▸ Add Edo Background + Terrain To Scene (5.3): dựng <c>Parallax</c> với các lớp
    /// <see cref="ParallaxLayer"/>; nếu <c>Tilemap_Ground</c> còn trống thì vẽ sẵn địa hình mẫu thay cho Greybox_Floor.</item>
    /// </list>
    /// Idempotent: chạy lại sau khi build lại art sẽ cập nhật asset tại chỗ (giữ GUID, không mất tham chiếu).
    /// </summary>
    public static class EnvironmentArtSetup
    {
        private const string TilesMenuPath = "SecretMission/Setup/Build Edo Tiles + Palette (5.2)";
        private const string SceneMenuPath = "SecretMission/Setup/Add Edo Background + Terrain To Scene (5.3)";

        private const string EnvironmentFolder = "Assets/_Project/Art/Environment";
        private const string TilesetFolder = EnvironmentFolder + "/Tilesets";
        private const string BackgroundFolder = EnvironmentFolder + "/Backgrounds";
        internal const string ManifestPath = EnvironmentFolder + "/Environment_Edo.json";
        internal const string RuleTileFolder = TilesetFolder + "/Tiles";
        private const string PaletteName = "Palette_Edo";
        internal const string PalettePath = TilesetFolder + "/" + PaletteName + ".prefab";
        private const string UnlitSpriteMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        internal const string TerrainKind = "Terrain";
        internal const string OneWayPlatformKind = "OneWayPlatform";

        private const string EnvironmentSeparator = "--- ENVIRONMENT ---";
        private const string ParallaxName = "Parallax";
        private const string GridName = "Grid";
        private const string GroundTilemapName = "Tilemap_Ground";
        private const string OneWayTilemapName = "Tilemap_OneWayPlatform";
        private const string GreyboxFloorName = "Greybox_Floor";

        /// <summary>Số lần lặp sprite trong SpriteRenderer Tiled — 3 ô đủ phủ camera khi lớp dời từng bước 1 ô.</summary>
        private const int ParallaxTileCount = 3;

        /// <summary>Góc chấp nhận đứng trên ván một chiều (độ) — rộng để đáp từ cạnh vẫn đứng được.</summary>
        private const float OneWaySurfaceArc = 160f;

        /// <summary>Trùng thứ tự <c>RULE_ORDER</c> trong edo_environment.py (và mặc định của RuleTile).</summary>
        private static readonly Vector3Int[] NeighborPositions =
        {
            new(-1, 1, 0), new(0, 1, 0), new(1, 1, 0),
            new(-1, 0, 0), new(1, 0, 0),
            new(-1, -1, 0), new(0, -1, 0), new(1, -1, 0),
        };

        // Địa hình mẫu (ô lưới, 1 ô = 1 unit). Mặt đất trùng y = 0 như Greybox_Floor của menu 1.6.
        private static readonly (string Tileset, RectInt Cells)[] DemoTerrain =
        {
            ("Earth", new RectInt(-30, -6, 60, 6)),
            ("Ishigaki", new RectInt(14, 0, 8, 2)),
            ("Kawara", new RectInt(-15, 4, 8, 2)),
        };

        private static readonly (string Tileset, RectInt Cells)[] DemoOneWay =
        {
            ("WoodPlatform", new RectInt(-5, 2, 4, 1)),
            ("WoodPlatform", new RectInt(4, 3, 4, 1)),
        };

        // ───────────────────────────── 5.2: RuleTile + Palette ─────────────────────────────

        [MenuItem(TilesMenuPath, priority = 20)]
        private static void BuildTiles()
        {
            Manifest manifest = LoadManifest();
            if (manifest == null)
            {
                return;
            }

            Phase0ProjectSetup.EnsureFolder(RuleTileFolder);
            var tiles = new List<(TilesetEntry Set, RuleTile Tile)>();
            foreach (TilesetEntry set in manifest.tilesets)
            {
                RuleTile tile = BuildRuleTile(set);
                if (tile != null)
                {
                    tiles.Add((set, tile));
                }
            }

            AssetDatabase.SaveAssets();
            BuildPalette(tiles);
            Debug.Log($"[SecretMission] ✔ Phase 5.2: {tiles.Count} RuleTile + {PaletteName} sẵn sàng " +
                      "(Window ▸ 2D ▸ Tile Palette).");
        }

        [MenuItem(TilesMenuPath, validate = true)]
        private static bool ValidateBuildTiles() => !EditorApplication.isPlayingOrWillChangePlaymode;

        internal static string RuleTilePath(string tilesetName) => $"{RuleTileFolder}/RuleTile_{tilesetName}.asset";

        private static RuleTile BuildRuleTile(TilesetEntry set)
        {
            string sheetPath = $"{TilesetFolder}/{set.sheet}";
            Dictionary<string, Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .ToDictionary(sprite => sprite.name);
            string missing = set.tiles.Select(t => t.sprite).FirstOrDefault(name => !sprites.ContainsKey(name));
            if (missing != null)
            {
                Debug.LogError($"[SecretMission] {sheetPath} thiếu sprite {missing} — chạy python3 Tools/ArtGen/edo_environment.py.");
                return null;
            }

            string path = RuleTilePath(set.name);
            var tile = AssetDatabase.LoadAssetAtPath<RuleTile>(path);
            bool isNew = tile == null;
            if (isNew)
            {
                tile = ScriptableObject.CreateInstance<RuleTile>();
            }

            // Tile đầu tiên của mỗi sheet là tile đứng một mình (không láng giềng) → hiển thị trong Palette/Inspector.
            tile.m_DefaultSprite = sprites[set.tiles[0].sprite];
            tile.m_DefaultColliderType = Tile.ColliderType.Grid;
            tile.m_TilingRules.Clear();

            // Các tile cùng tổ hợp láng giềng (biến thể của tile đặc) gộp thành 1 rule Random.
            int ruleId = 0;
            foreach (IGrouping<string, TileEntry> group in set.tiles.GroupBy(t => string.Join(",", t.neighbors)))
            {
                TileEntry first = group.First();
                var rule = new RuleTile.TilingRule
                {
                    m_Id = ruleId++,
                    m_Sprites = group.Select(t => sprites[t.sprite]).ToArray(),
                    m_ColliderType = Tile.ColliderType.Grid,
                    m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
                    m_Output = group.Count() > 1
                        ? RuleTile.TilingRuleOutput.OutputSprite.Random
                        : RuleTile.TilingRuleOutput.OutputSprite.Single,
                    m_NeighborPositions = new List<Vector3Int>(),
                    m_Neighbors = new List<int>(),
                };

                // Bỏ ô "don't care" (0) để Inspector của RuleTile gọn, chỉ hiện các ô có điều kiện.
                for (int i = 0; i < NeighborPositions.Length; i++)
                {
                    if (first.neighbors[i] == 0)
                    {
                        continue;
                    }
                    rule.m_NeighborPositions.Add(NeighborPositions[i]);
                    rule.m_Neighbors.Add(first.neighbors[i]);
                }
                tile.m_TilingRules.Add(rule);
            }

            if (isNew)
            {
                AssetDatabase.CreateAsset(tile, path);
            }
            else
            {
                EditorUtility.SetDirty(tile);
            }
            return tile;
        }

        private static void BuildPalette(IReadOnlyList<(TilesetEntry Set, RuleTile Tile)> tiles)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath) == null)
            {
                GridPaletteUtility.CreateNewPalette(TilesetFolder, PaletteName, GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PalettePath);
            try
            {
                Tilemap tilemap = root.GetComponentInChildren<Tilemap>();
                tilemap.ClearAllTiles();

                // Mỗi RuleTile vẽ thành một khối nhỏ để thấy ngay cách nối; bấm ô nào cũng chọn đúng RuleTile đó.
                int x = 0;
                foreach ((TilesetEntry set, RuleTile tile) in tiles)
                {
                    Vector2Int size = set.kind == OneWayPlatformKind ? new Vector2Int(3, 1) : new Vector2Int(3, 3);
                    for (int dx = 0; dx < size.x; dx++)
                    {
                        for (int dy = 0; dy < size.y; dy++)
                        {
                            tilemap.SetTile(new Vector3Int(x + dx, dy, 0), tile);
                        }
                    }
                    x += size.x + 1;
                }

                PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ───────────────────────────── 5.3: Parallax + địa hình mẫu ─────────────────────────────

        [MenuItem(SceneMenuPath, priority = 21)]
        private static void AddToScene()
        {
            Manifest manifest = LoadManifest();
            if (manifest == null)
            {
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Camera mainCamera = FindInScene<Camera>(scene, camera => camera.CompareTag("MainCamera"));
            if (mainCamera == null)
            {
                Debug.LogError("[SecretMission] Scene không có Main Camera (tag MainCamera) — tạo scene bằng menu Setup trước.");
                return;
            }

            Transform environment = FindOrCreateRoot(scene, EnvironmentSeparator);
            BuildParallax(manifest, environment, mainCamera);
            PaintDemoTerrain(scene, environment);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SecretMission] ✔ Phase 5.3: nền parallax Edo đã có trong {scene.name}. Bấm Play để xem.");
        }

        [MenuItem(SceneMenuPath, validate = true)]
        private static bool ValidateAddToScene() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>
        /// Dựng/cập nhật các lớp <see cref="ParallaxLayer"/>, neo tại vị trí hiện tại của Main Camera (không lưu scene).
        /// Dùng cho công cụ dựng stage (<see cref="StageLayoutBuilder"/>), nơi địa hình đã được vẽ từ layout.
        /// </summary>
        internal static bool AddParallax(Scene scene) => AddParallax(scene, ManifestPath, recreate: false);

        /// <summary>
        /// Như <see cref="AddParallax(Scene)"/> nhưng đọc bộ nền từ <paramref name="manifestPath"/> (cùng định dạng
        /// <c>backgrounds[]</c>, đường dẫn sprite tương đối thư mục <c>Backgrounds/</c>) — vd. sân chùa đêm của Stage 03
        /// (<c>Tools/ArtGen/kagemusha_courtyard.py</c>). <paramref name="recreate"/> xóa nhóm Parallax cũ trước (bỏ lớp thừa).
        /// </summary>
        internal static bool AddParallax(Scene scene, string manifestPath, bool recreate)
        {
            Manifest manifest = LoadManifest(manifestPath);
            Camera mainCamera = FindInScene<Camera>(scene, camera => camera.CompareTag("MainCamera"));
            if (manifest == null || mainCamera == null)
            {
                return false;
            }

            Transform environment = FindOrCreateRoot(scene, EnvironmentSeparator);
            Transform old = environment.Find(ParallaxName);
            if (recreate && old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            BuildParallax(manifest, environment, mainCamera);
            return true;
        }

        private static void BuildParallax(Manifest manifest, Transform environment, Camera mainCamera)
        {
            Transform parallax = FindOrCreateChild(environment, ParallaxName);
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterialPath);
            Vector3 anchor = mainCamera.transform.position;

            foreach (BackgroundEntry entry in manifest.backgrounds)
            {
                string path = $"{BackgroundFolder}/{entry.sprite}";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    Debug.LogError($"[SecretMission] Thiếu {path} — chạy python3 Tools/ArtGen/edo_environment.py.");
                    continue;
                }

                GameObject layer = FindOrCreateChild(parallax, sprite.name).gameObject;
                layer.transform.position = new Vector3(anchor.x, anchor.y, 0f);

                SpriteRenderer spriteRenderer = GetOrAdd<SpriteRenderer>(layer);
                spriteRenderer.sprite = sprite;
                spriteRenderer.drawMode = SpriteDrawMode.Tiled;
                spriteRenderer.tileMode = SpriteTileMode.Continuous;
                spriteRenderer.size = new Vector2(sprite.bounds.size.x * ParallaxTileCount, sprite.bounds.size.y);
                spriteRenderer.sortingLayerName = GameLayers.Sorting.Background;
                spriteRenderer.sortingOrder = entry.sortingOrder;
                // Nền tự phát sáng (trời đêm, trăng) — không tối đi khi màn chỉnh Global Light2D cho đèn lồng.
                if (unlit != null)
                {
                    spriteRenderer.sharedMaterial = unlit;
                }

                var serializedLayer = new SerializedObject(GetOrAdd<ParallaxLayer>(layer));
                serializedLayer.FindProperty("_camera").objectReferenceValue = mainCamera;
                serializedLayer.FindProperty("_horizontalFactor").floatValue = entry.horizontalFactor;
                serializedLayer.FindProperty("_verticalFactor").floatValue = entry.verticalFactor;
                serializedLayer.FindProperty("_driftSpeed").floatValue = entry.driftSpeed;
                serializedLayer.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PaintDemoTerrain(Scene scene, Transform environment)
        {
            Transform grid = FindInScene<Grid>(scene, _ => true)?.transform;
            Tilemap ground = grid != null ? grid.Find(GroundTilemapName)?.GetComponent<Tilemap>() : null;
            if (ground == null)
            {
                Debug.LogWarning($"[SecretMission] Không thấy {GridName}/{GroundTilemapName} — bỏ qua địa hình mẫu.");
                return;
            }
            if (ground.GetUsedTilesCount() > 0)
            {
                Debug.Log($"[SecretMission] {GroundTilemapName} đã có tile, giữ nguyên.");
                return;
            }

            if (!PaintCells(ground, DemoTerrain))
            {
                return;
            }
            PaintCells(EnsureOneWayTilemap(grid), DemoOneWay);

            Transform greybox = environment.Find(GreyboxFloorName);
            if (greybox != null)
            {
                greybox.gameObject.SetActive(false);
                Debug.Log($"[SecretMission] Đã vẽ địa hình mẫu → tắt {GreyboxFloorName} (xóa khi không cần).");
            }
        }

        private static bool PaintCells(Tilemap tilemap, IEnumerable<(string Tileset, RectInt Cells)> regions)
        {
            foreach ((string tileset, RectInt cells) in regions)
            {
                var tile = AssetDatabase.LoadAssetAtPath<RuleTile>(RuleTilePath(tileset));
                if (tile == null)
                {
                    Debug.LogError($"[SecretMission] Chưa có {RuleTilePath(tileset)} — chạy {TilesMenuPath} trước.");
                    return false;
                }
                foreach (Vector2Int cell in cells.allPositionsWithin)
                {
                    tilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), tile);
                }
            }
            return true;
        }

        /// <summary>Tilemap ván một chiều (CLAUDE.md 5.2): PlatformEffector2D, layer OneWayPlatform.</summary>
        internal static Tilemap EnsureOneWayTilemap(Transform grid)
        {
            Transform existing = grid.Find(OneWayTilemapName);
            if (existing != null && existing.TryGetComponent(out Tilemap found))
            {
                return found;
            }

            GameObject tilemapObject = Phase0ProjectSetup.CreateChild(OneWayTilemapName, grid).gameObject;
            tilemapObject.layer = GameLayers.OneWayPlatform;
            var tilemap = tilemapObject.AddComponent<Tilemap>();
            var tilemapRenderer = tilemapObject.AddComponent<TilemapRenderer>();
            tilemapRenderer.sortingLayerName = GameLayers.Sorting.Midground;

            var body = tilemapObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var composite = tilemapObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.usedByEffector = true;
            var tilemapCollider = tilemapObject.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            var effector = tilemapObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = OneWaySurfaceArc;
            return tilemap;
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        private static Manifest LoadManifest() => LoadManifest(ManifestPath);

        private static Manifest LoadManifest(string manifestPath)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(manifestPath);
            if (json == null)
            {
                Debug.LogError($"[SecretMission] Thiếu {manifestPath} — chạy python3 Tools/ArtGen/edo_environment.py " +
                               "(nền sân chùa: Tools/ArtGen/kagemusha_courtyard.py).");
                return null;
            }
            return JsonUtility.FromJson<Manifest>(json.text);
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        private static T FindInScene<T>(Scene scene, Func<T, bool> predicate) where T : Component =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .FirstOrDefault(predicate);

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

        // DTO cho JsonUtility: tên field phải trùng key JSON do edo_environment.py ghi ra.
#pragma warning disable 0649
        [Serializable]
        internal sealed class Manifest
        {
            public TilesetEntry[] tilesets;
            public BackgroundEntry[] backgrounds;
        }

        [Serializable]
        internal sealed class TilesetEntry
        {
            public string name;
            public string sheet;
            public string kind;
            public TileEntry[] tiles;
        }

        [Serializable]
        internal sealed class TileEntry
        {
            public string sprite;
            public int[] neighbors;
        }

        [Serializable]
        internal sealed class BackgroundEntry
        {
            public string sprite;
            public float horizontalFactor;
            public float verticalFactor;
            public int sortingOrder;
            public float driftSpeed;
        }
#pragma warning restore 0649
    }
}

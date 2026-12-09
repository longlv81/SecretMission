using System;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Items;
using SecretMission.Gameplay.Traps;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 4.4 + 4.5: tạo số liệu và prefab cho bẫy và vật phẩm.
    /// <list type="bullet">
    /// <item><c>Data/Items/ItemData_{Onigiri,Sake,Koban}.asset</c>, <c>Data/Traps/TrapData_{Makibishi,BambooTrapdoor,SwingingLog}.asset</c>
    /// — <b>chỉ tạo khi chưa có</b> (không ghi đè số designer đã chỉnh).</item>
    /// <item><c>Prefabs/Items/Item_*.prefab</c>, <c>Prefabs/Traps/Trap_*.prefab</c> — dựng lại mỗi lần chạy (giữ GUID).</item>
    /// </list>
    /// Sprite sinh bằng <c>python3 Tools/ArtGen/edo_level_objects.py</c>; thiếu PNG thì prefab vẫn chạy, chỉ không có hình.
    /// </summary>
    public static class LevelObjectsSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Traps + Items (4.4, 4.5)";
        private const string ItemDataFolder = "Assets/_Project/Data/Items";
        private const string TrapDataFolder = "Assets/_Project/Data/Traps";
        private const string ItemPrefabFolder = "Assets/_Project/Prefabs/Items";
        private const string TrapPrefabFolder = "Assets/_Project/Prefabs/Traps";
        private const string ItemArtFolder = "Assets/_Project/Art/Items";
        private const string PropArtFolder = "Assets/_Project/Art/Environment/Props";
        private const string VisualName = "Visual";

        /// <summary>Kích thước ô cửa sập (unit) — khớp sprite 32×6 px ở PPU 16.</summary>
        private static readonly Vector2 TrapdoorSize = new(2f, 0.375f);

        [MenuItem(MenuPath, priority = 16)]
        private static void Run() => BuildAll();

        internal static string ItemPrefabPath(string name) => $"{ItemPrefabFolder}/Item_{name}.prefab";

        internal static string TrapPrefabPath(string name) => $"{TrapPrefabFolder}/Trap_{name}.prefab";

        /// <summary>Dựng mọi số liệu + prefab bẫy / vật phẩm (menu 4.4 + 4.5; StageLayoutBuilder gọi khi thiếu prefab).</summary>
        internal static void BuildAll()
        {
            foreach (string folder in new[] { ItemDataFolder, TrapDataFolder, ItemPrefabFolder, TrapPrefabFolder })
            {
                Phase0ProjectSetup.EnsureFolder(folder);
            }

            BuildItem("Onigiri", "Cơm nắm onigiri", heal: 25, stamina: 0f, coins: 0, triggerSize: new Vector2(0.8f, 0.8f));
            BuildItem("Sake", "Bình sake", heal: 50, stamina: 0f, coins: 0, triggerSize: new Vector2(0.7f, 0.9f));
            BuildItem("Koban", "Thỏi vàng koban", heal: 0, stamina: 0f, coins: 10, triggerSize: new Vector2(0.8f, 0.6f));

            TrapDataSO makibishi = LoadOrCreateTrapData("Makibishi", data => SetHit(data, 15, false, 6f, 9f));
            TrapDataSO trapdoor = LoadOrCreateTrapData("BambooTrapdoor", null);
            TrapDataSO log = LoadOrCreateTrapData("SwingingLog", data => SetHit(data, 25, true, 12f, 6f));
            BuildMakibishi(makibishi);
            BuildTrapdoor(trapdoor);
            BuildSwingingLog(log);

            AssetDatabase.SaveAssets();
            Debug.Log("[SecretMission] ✔ Phase 4.4 + 4.5: dựng Items/Item_* và Traps/Trap_* — kéo prefab vào " +
                      "--- ENTITIES ---/Items hoặc /Traps của stage.");
        }

        // ───────────────────────────── Items ─────────────────────────────

        private static void BuildItem(string name, string displayName, int heal, float stamina, int coins, Vector2 triggerSize)
        {
            string dataPath = $"{ItemDataFolder}/ItemData_{name}.asset";
            var data = AssetDatabase.LoadAssetAtPath<ItemDataSO>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ItemDataSO>();
                AssetDatabase.CreateAsset(data, dataPath);
                var serialized = new SerializedObject(data);
                serialized.FindProperty("_displayName").stringValue = displayName;
                serialized.FindProperty("_healAmount").intValue = heal;
                serialized.FindProperty("_staminaAmount").floatValue = stamina;
                serialized.FindProperty("_coinValue").intValue = coins;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            BuildPrefab(ItemPrefabPath(name), $"Item_{name}", root =>
            {
                root.layer = GameLayers.Interactable;
                var trigger = GetOrAdd<BoxCollider2D>(root);
                trigger.isTrigger = true;
                trigger.size = triggerSize;
                trigger.offset = new Vector2(0f, triggerSize.y * 0.5f);
                Transform visual = EnsureVisual(root, $"{ItemArtFolder}/Item_{name}.png", GameLayers.Sorting.Props);
                Pickup pickup = GetOrAdd<Pickup>(root);
                SetReference(pickup, "_item", data);
                SetReference(pickup, "_visual", visual);
            });
        }

        // ───────────────────────────── Traps ─────────────────────────────

        private static TrapDataSO LoadOrCreateTrapData(string name, Action<SerializedObject> configure)
        {
            string path = $"{TrapDataFolder}/TrapData_{name}.asset";
            var data = AssetDatabase.LoadAssetAtPath<TrapDataSO>(path);
            if (data != null)
            {
                return data;
            }
            data = ScriptableObject.CreateInstance<TrapDataSO>();
            AssetDatabase.CreateAsset(data, path);
            if (configure != null)
            {
                var serialized = new SerializedObject(data);
                configure(serialized);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            return data;
        }

        private static void SetHit(SerializedObject data, int damage, bool isHeavy, float knockback, float lift)
        {
            SerializedProperty hit = data.FindProperty("_hit");
            hit.FindPropertyRelative("_damage").intValue = damage;
            hit.FindPropertyRelative("_poiseDamage").floatValue = 0f;
            hit.FindPropertyRelative("_isHeavy").boolValue = isHeavy;
            hit.FindPropertyRelative("_knockbackForce").floatValue = knockback;
            hit.FindPropertyRelative("_knockbackLift").floatValue = lift;
        }

        private static void BuildMakibishi(TrapDataSO data)
        {
            BuildPrefab(TrapPrefabPath("Makibishi"), "Trap_Makibishi", root =>
            {
                root.layer = GameLayers.Trap;
                var trigger = GetOrAdd<BoxCollider2D>(root);
                trigger.isTrigger = true;
                trigger.size = new Vector2(0.9f, 0.3f);
                trigger.offset = new Vector2(0f, 0.15f);
                EnsureVisual(root, $"{PropArtFolder}/Trap_Makibishi.png", GameLayers.Sorting.Props);
                SetReference(GetOrAdd<MakibishiTrap>(root), "_data", data);
            });
        }

        private static void BuildTrapdoor(TrapDataSO data)
        {
            BuildPrefab(TrapPrefabPath("BambooTrapdoor"), "Trap_BambooTrapdoor", root =>
            {
                // Gốc prefab = mép trái mặt ván (bản lề); ván nằm về bên phải, mặt trên ở y = 0.
                root.layer = GameLayers.Ground;
                var box = GetOrAdd<BoxCollider2D>(root);
                box.isTrigger = false;
                box.size = TrapdoorSize;
                box.offset = new Vector2(TrapdoorSize.x * 0.5f, -TrapdoorSize.y * 0.5f);
                Transform panel = EnsureVisual(root, $"{PropArtFolder}/Trap_BambooTrapdoor.png", GameLayers.Sorting.Props);
                panel.gameObject.layer = GameLayers.Ground;
                BambooTrapdoor trapdoor = GetOrAdd<BambooTrapdoor>(root);
                SetReference(trapdoor, "_data", data);
                SetReference(trapdoor, "_panel", panel);
            });
        }

        private static void BuildSwingingLog(TrapDataSO data)
        {
            BuildPrefab(TrapPrefabPath("SwingingLog"), "Trap_SwingingLog", root =>
            {
                // Gốc prefab = điểm treo (đặt dưới xà / mái); khúc gỗ treo dài 3 unit bên dưới.
                root.layer = GameLayers.Trap;
                var body = GetOrAdd<Rigidbody2D>(root);
                body.bodyType = RigidbodyType2D.Kinematic;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                Transform visual = EnsureVisual(root, $"{PropArtFolder}/Trap_SwingingLog.png", GameLayers.Sorting.Props);
                visual.gameObject.layer = GameLayers.Trap;
                var trigger = GetOrAdd<BoxCollider2D>(visual.gameObject);
                trigger.isTrigger = true;
                // Chỉ khúc gỗ (14×18 px cuối sprite 48 px) gây sát thương, dây thừng thì không.
                trigger.size = new Vector2(0.8f, 1.1f);
                trigger.offset = new Vector2(0f, -2.4f);
                SetReference(GetOrAdd<SwingingLog>(root), "_data", data);
            });
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        private static void BuildPrefab(string path, string name, Action<GameObject> build)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            try
            {
                build(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
                else
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static Transform EnsureVisual(GameObject root, string spritePath, string sortingLayer)
        {
            Transform visual = root.transform.Find(VisualName);
            if (visual == null)
            {
                visual = new GameObject(VisualName).transform;
                visual.SetParent(root.transform, false);
            }
            SpriteRenderer spriteRenderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
            spriteRenderer.sortingLayerName = sortingLayer;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
            else
            {
                Debug.LogWarning($"[SecretMission] Thiếu {spritePath} — chạy python3 Tools/ArtGen/edo_level_objects.py.");
            }
            return visual;
        }

        private static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();
    }
}

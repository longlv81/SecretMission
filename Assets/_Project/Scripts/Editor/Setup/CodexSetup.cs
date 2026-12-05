using SecretMission.Core;
using SecretMission.Core.Codex;
using SecretMission.Gameplay.Items;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Codex "Edo Scrolls" (mục đích giáo dục): dựng <c>Prefabs/Items/Item_LoreScroll.prefab</c> — cuộn makimono nhặt
    /// được (trigger layer Interactable + <see cref="LoreScroll"/>, sprite <c>Art/Items/Item_Makimono.png</c>), nối
    /// <c>Data/Codex/CodexLibrary_Edo.asset</c> và kênh <c>OnScrollFound</c>. Nội dung các mục sửa trực tiếp trong asset
    /// Library (Inspector). Builder stage tự gọi khi thiếu prefab; HUD (thông báo) + Main Menu (bảng Codex) dựng ở
    /// <see cref="HudSetup"/> / <see cref="MainMenuSetup"/>. Build All Stages là đủ.
    /// </summary>
    internal static class CodexSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Lore Scroll (Codex)";
        internal const string LibraryPath = "Assets/_Project/Data/Codex/CodexLibrary_Edo.asset";
        internal const string ScrollPrefabPath = "Assets/_Project/Prefabs/Items/Item_LoreScroll.prefab";
        private const string SpritePath = "Assets/_Project/Art/Items/Item_Makimono.png";
        private const string VisualName = "Visual";
        private static readonly Vector2 TriggerSize = new(1f, 0.9f);

        [MenuItem(MenuPath, priority = 17)]
        private static void Run() => BuildPrefab();

        internal static CodexLibrarySO LoadLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<CodexLibrarySO>(LibraryPath);
            if (library == null)
            {
                Debug.LogWarning($"[SecretMission] Thiếu {LibraryPath} — Codex sẽ trống.");
            }
            return library;
        }

        /// <summary>Dựng lại prefab cuộn (giữ GUID).</summary>
        internal static GameObject BuildPrefab()
        {
            Phase0ProjectSetup.EnsureFolder("Assets/_Project/Prefabs/Items");
            HudSetup.Channels channels = HudSetup.EnsureChannels();
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(ScrollPrefabPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(ScrollPrefabPath) : new GameObject("Item_LoreScroll");
            try
            {
                root.layer = GameLayers.Interactable;
                BoxCollider2D trigger = root.TryGetComponent(out BoxCollider2D box) ? box : root.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = TriggerSize;
                trigger.offset = new Vector2(0f, TriggerSize.y * 0.5f);

                Transform visual = root.transform.Find(VisualName);
                if (visual == null)
                {
                    visual = new GameObject(VisualName).transform;
                    visual.SetParent(root.transform, false);
                }
                // Nổi 2 px trên mặt đất để đọc rõ là vật nhặt được (không phải đồ trang trí).
                visual.localPosition = new Vector3(0f, 2f / 16f, 0f);
                SpriteRenderer spriteRenderer = visual.TryGetComponent(out SpriteRenderer existing)
                    ? existing
                    : visual.gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sortingLayerName = GameLayers.Sorting.Props;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
                if (sprite != null)
                {
                    spriteRenderer.sprite = sprite;
                }
                else
                {
                    Debug.LogWarning($"[SecretMission] Thiếu {SpritePath} — chạy python3 Tools/ArtGen/edo_level_objects.py.");
                }

                LoreScroll scroll = root.TryGetComponent(out LoreScroll found) ? found : root.AddComponent<LoreScroll>();
                var serialized = new SerializedObject(scroll);
                serialized.FindProperty("_library").objectReferenceValue = LoadLibrary();
                serialized.FindProperty("_scrollFoundChannel").objectReferenceValue = channels.ScrollFound;
                serialized.FindProperty("_visual").objectReferenceValue = spriteRenderer;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, ScrollPrefabPath);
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
            Debug.Log($"[SecretMission] ✔ Codex: dựng {ScrollPrefabPath}.");
            return AssetDatabase.LoadAssetAtPath<GameObject>(ScrollPrefabPath);
        }
    }
}

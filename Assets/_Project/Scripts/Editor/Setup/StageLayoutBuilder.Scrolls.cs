using SecretMission.Core.Codex;
using SecretMission.Gameplay.Level;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>Cuộn makimono (Codex) từ header <c>@scroll x y id</c> → <c>--- ENTITIES ---/LoreScrolls</c>.</summary>
    public static partial class StageLayoutBuilder
    {
        private const string LoreScrollsName = "LoreScrolls";

        private static void PlaceLoreScrolls(StageLayout layout, Transform entities)
        {
            Transform group = RecreateChild(entities, LoreScrollsName);
            if (layout.Scrolls.Count == 0)
            {
                return;
            }
            // Luôn dựng lại prefab: nối Library + kênh OnScrollFound mới nhất (rẻ, giữ GUID).
            GameObject prefab = CodexSetup.BuildPrefab();
            CodexLibrarySO library = CodexSetup.LoadLibrary();
            foreach (StageLayout.ScrollInfo info in layout.Scrolls)
            {
                if (library != null && library.Find(info.EntryId) == null)
                {
                    Debug.LogWarning($"[SecretMission] {layout.Name}: @scroll '{info.EntryId}' không có trong {CodexSetup.LibraryPath}.");
                }
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, entities.gameObject.scene);
                instance.name = $"LoreScroll_{info.EntryId}";
                instance.transform.SetParent(group, false);
                instance.transform.position = CellToFeet(info.Cell);
                SetString(instance.GetComponent<SecretMission.Gameplay.Items.LoreScroll>(), "_entryId", info.EntryId);
            }
        }
    }
}

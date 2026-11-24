using SecretMission.Core;
using SecretMission.Gameplay.Combat;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 3.4: dựng / cập nhật <c>Prefabs/Projectiles/Projectile_Shuriken.prefab</c> — root (layer EnemyHitbox,
    /// <see cref="Projectile"/>) + con <c>Visual</c> (SpriteRenderer <c>Art/VFX/Projectile_Shuriken.png</c>, sorting VFX).
    /// Gán prefab này vào <c>EnemyDataSO</c> ▸ <i>Ranged</i> ▸ <i>Projectile Prefab</i> để kẻ địch biết ném.
    /// Sprite sinh bằng <c>python3 Tools/ArtGen/edo_projectiles.py</c>. Chạy lại an toàn (giữ GUID prefab).
    /// </summary>
    public static class ProjectileSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Shuriken Projectile (3.4)";
        private const string FolderPath = "Assets/_Project/Prefabs/Projectiles";
        private const string PrefabPath = FolderPath + "/Projectile_Shuriken.prefab";
        private const string SpritePath = "Assets/_Project/Art/VFX/Projectile_Shuriken.png";
        private const string VisualName = "Visual";

        [MenuItem(MenuPath, priority = 15)]
        private static void Run()
        {
            Phase0ProjectSetup.EnsureFolder(FolderPath);
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("Projectile_Shuriken");
            try
            {
                Build(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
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

            AssetDatabase.SaveAssets();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Debug.Log($"[SecretMission] ✔ Phase 3.4: {(exists ? "cập nhật" : "tạo")} {PrefabPath}. " +
                "Gán vào EnemyDataSO ▸ Ranged ▸ Projectile Prefab của Ninja đối thủ.");
        }

        private static void Build(GameObject root)
        {
            root.layer = GameLayers.EnemyHitbox;
            Projectile projectile = root.TryGetComponent(out Projectile existing) ? existing : root.AddComponent<Projectile>();

            Transform visual = root.transform.Find(VisualName);
            if (visual == null)
            {
                visual = new GameObject(VisualName).transform;
                visual.SetParent(root.transform, false);
            }
            visual.gameObject.layer = GameLayers.EnemyHitbox;
            SpriteRenderer spriteRenderer = visual.TryGetComponent(out SpriteRenderer renderer)
                ? renderer
                : visual.gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingLayerName = GameLayers.Sorting.Vfx;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
            else
            {
                Debug.LogWarning($"[SecretMission] Thiếu {SpritePath} — chạy python3 Tools/ArtGen/edo_projectiles.py.");
            }

            var serialized = new SerializedObject(projectile);
            serialized.FindProperty("_visual").objectReferenceValue = visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

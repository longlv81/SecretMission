using SecretMission.Core;
using SecretMission.Gameplay.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 2.3 (CLAUDE.md – Roadmap, DoD Phase 2): đặt một bù nhìn rơm tập kiếm (<see cref="TrainingDummy"/>)
    /// vào scene đang mở, cách <c>PlayerSpawn</c> vài bước về bên phải (hoặc ở gốc toạ độ nếu scene không có PlayerSpawn).
    /// Hierarchy: <c>--- ENTITIES ---/TrainingDummy_WaraNingyo</c> (layer Enemy, BoxCollider2D, Health, Hurtbox, HitFlash,
    /// TrainingDummy) với con <c>Visual</c> (SpriteRenderer <c>Prop_WaraNingyo</c>, pivot ở chân để lắc quanh chân cọc).
    /// Chạy lại thì cập nhật bù nhìn đã có (giữ vị trí). Sprite sinh bằng <c>python3 Tools/ArtGen/edo_props.py</c>.
    /// </summary>
    public static class TrainingDummySetup
    {
        private const string MenuPath = "SecretMission/Setup/Add Training Dummy To Scene (2.3)";
        private const string SpritePath = "Assets/_Project/Art/Environment/Props/Prop_WaraNingyo.png";
        private const string EntitiesSeparator = "--- ENTITIES ---";
        private const string PlayerSpawnName = "PlayerSpawn";
        private const string DummyName = "TrainingDummy_WaraNingyo";
        private const string VisualName = "Visual";

        /// <summary>Đặt cách PlayerSpawn bấy nhiêu unit về bên phải — đủ chỗ chạy đà + Dash tới.</summary>
        private const float SpawnOffsetX = 5f;

        /// <summary>Collider thân (unit) — hẹp hơn sprite 24×40 px (1.5 × 2.5 unit) vì tay tre không tính là trúng.</summary>
        private static readonly Vector2 BodySize = new Vector2(0.9f, 2.2f);

        [MenuItem(MenuPath, priority = 14)]
        private static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            Transform entities = FindOrCreateRoot(scene, EntitiesSeparator);

            Transform dummy = entities.Find(DummyName);
            bool isNew = dummy == null;
            if (isNew)
            {
                dummy = new GameObject(DummyName).transform;
                Undo.RegisterCreatedObjectUndo(dummy.gameObject, "Add Training Dummy");
                dummy.SetParent(entities, false);
                dummy.position = GetSpawnPosition(scene);
            }

            GameObject root = dummy.gameObject;
            root.layer = GameLayers.Enemy;
            BoxCollider2D body = GetOrAdd<BoxCollider2D>(root);
            body.size = BodySize;
            body.offset = new Vector2(0f, BodySize.y * 0.5f);
            GetOrAdd<Health>(root);
            GetOrAdd<Hurtbox>(root);
            CombatSetup.AssignFlashShader(GetOrAdd<HitFlash>(root));
            TrainingDummy trainingDummy = GetOrAdd<TrainingDummy>(root);

            Transform visual = dummy.Find(VisualName);
            if (visual == null)
            {
                visual = new GameObject(VisualName).transform;
                visual.SetParent(dummy, false);
            }
            visual.gameObject.layer = GameLayers.Enemy;
            SpriteRenderer spriteRenderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
            spriteRenderer.sortingLayerName = GameLayers.Sorting.Enemies;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
            else
            {
                Debug.LogWarning($"[SecretMission] Thiếu {SpritePath} — chạy python3 Tools/ArtGen/edo_props.py.");
            }

            var serialized = new SerializedObject(trainingDummy);
            serialized.FindProperty("_visual").objectReferenceValue = visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            Debug.Log($"[SecretMission] ✔ Phase 2.3: {(isNew ? "đặt" : "cập nhật")} bù nhìn rơm {DummyName} trong {scene.name}. " +
                "Bấm Play rồi chém thử — sát thương từng nhát hiện trong Console.");
        }

        private static Vector3 GetSpawnPosition(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == PlayerSpawnName)
                    {
                        return child.position + new Vector3(SpawnOffsetX, 0f, 0f);
                    }
                }
            }
            return Vector3.zero;
        }

        private static Transform FindOrCreateRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root.transform;
                }
            }
            var separator = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(separator, "Add Training Dummy");
            SceneManager.MoveGameObjectToScene(separator, scene);
            return separator.transform;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();
    }
}

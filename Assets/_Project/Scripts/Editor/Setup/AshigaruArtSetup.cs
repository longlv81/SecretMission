using System;
using System.Linq;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 5.4 (CLAUDE.md – Roadmap): từ sprite sheet <c>Art/Characters/Ashigaru/Enemy_Ashigaru_*.png</c>
    /// và manifest <c>Enemy_Ashigaru_Animations.json</c> (thời lượng từng frame, loop, Animation Event — sinh bởi
    /// <c>Tools/ArtGen/ashigaru_sprites.py</c>) sinh Animation Clip, <c>Ashigaru_AC.controller</c>
    /// (không transition — FSM điều khiển) và <c>Ashigaru.prefab</c>.
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Build Ashigaru Animations (5.4).
    /// Prefab dùng các script địch chung (<see cref="EnemyController"/>, <see cref="EnemyAnimator"/>) — mẫu cho tool art
    /// của các loại địch sau (Samurai, Ronin...).
    /// Idempotent: chạy lại sau khi artist vẽ lại sheet sẽ cập nhật clip tại chỗ (giữ GUID, không mất tham chiếu).
    /// Cùng công cụ dựng biến thể tinh nhuệ <b>Kumigashira</b> (đội trưởng Ashigaru — <c>kumigashira_sprites.py</c>):
    /// cùng pose/timing/event, khác sprite, controller, prefab và <c>EnemyData_Kumigashira</c>.
    /// </summary>
    public static class AshigaruArtSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Ashigaru Animations (5.4)";
        private const string KumigashiraMenuPath = "SecretMission/Setup/Build Kumigashira (Elite Ashigaru) Animations (5.4)";

        private const string ProjectRoot = "Assets/_Project";
        private const string PrefabFolder = ProjectRoot + "/Prefabs/Enemies/Yari";
        internal const string PrefabPath = PrefabFolder + "/Enemy_Ashigaru.prefab";
        internal const string KumigashiraPrefabPath = PrefabFolder + "/Enemy_Kumigashira.prefab";

        private static readonly EnemyArtSet Ashigaru = new EnemyArtSet("Ashigaru", PrefabPath, "Thrust");
        private static readonly EnemyArtSet Kumigashira = new EnemyArtSet("Kumigashira", KumigashiraPrefabPath, "Sandanzuki");

        private const string VisualChildName = "Visual";
        private const string AshigaruTag = "Untagged";

        /// <summary>Frame rate lưu trong clip — chỉ ảnh hưởng lưới chỉnh sửa; key đặt theo mili-giây trong manifest.</summary>
        private const float ClipFrameRate = 60f;

        // Bản chi tiết: frame 320×192, PPU 48; collider thân 1×2 units, không tính vành mũ/giáo.
        private static readonly Vector2 BodySize = new Vector2(1f, 2f);

        [MenuItem(MenuPath, priority = 10)]
        private static void RunAshigaru() => Run(Ashigaru);

        [MenuItem(KumigashiraMenuPath, priority = 11)]
        private static void RunKumigashira() => Run(Kumigashira);

        [MenuItem(MenuPath, validate = true)]
        [MenuItem(KumigashiraMenuPath, validate = true)]
        private static bool ValidateRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Run(EnemyArtSet set)
        {
            Phase0ProjectSetup.EnsureFolder(set.AnimationFolder);
            Phase0ProjectSetup.EnsureFolder(PrefabFolder);

            ArtManifest manifest = LoadManifest(set);
            if (manifest == null)
            {
                return;
            }

            AnimatorController controller = BuildController(set, manifest);
            if (controller == null)
            {
                return;
            }

            BuildPrefab(set, controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SecretMission] ✔ Phase 5.4: Animation Clip + {set.Name}_AC + {set.PrefabName}.prefab sẵn sàng.");
        }

        /// <summary>
        /// Tên animation trong art (sheet, manifest, clip) ứng với state chung <see cref="EnemyAnimation"/>.
        /// Đòn chính mỗi loại có tên riêng (Ashigaru <c>Thrust</c>, Kumigashira <c>Sandanzuki</c>); state trong
        /// Animator Controller vẫn là <c>Attack</c>.
        /// </summary>
        private static string GetArtName(EnemyArtSet set, EnemyAnimation animation) =>
            animation == EnemyAnimation.Attack ? set.AttackArtName : animation.ToString();

        // ───────────────────────────── Animation ─────────────────────────────

        private static ArtManifest LoadManifest(EnemyArtSet set)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(set.ManifestPath);
            if (json == null)
            {
                Debug.LogError($"[SecretMission] Thiếu {set.ManifestPath} — chạy python3 Tools/ArtGen/{set.Name.ToLowerInvariant()}_sprites.py.");
                return null;
            }
            return JsonUtility.FromJson<ArtManifest>(json.text);
        }

        private static AnimatorController BuildController(EnemyArtSet set, ArtManifest manifest)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(set.ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(set.ControllerPath);
            }
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            var animations = (EnemyAnimation[])Enum.GetValues(typeof(EnemyAnimation));
            for (int i = 0; i < animations.Length; i++)
            {
                EnemyAnimation animation = animations[i];
                ArtAnimation spec = manifest.animations?.FirstOrDefault(a => a.name == GetArtName(set, animation));
                if (spec == null)
                {
                    Debug.LogError($"[SecretMission] {set.ManifestPath} không có animation {GetArtName(set, animation)} — dừng lại.");
                    return null;
                }

                AnimationClip clip = BuildClip(set, animation, spec);
                if (clip == null)
                {
                    Debug.LogError($"[SecretMission] Sprite sheet của {animation} thiếu hoặc lệch số frame với manifest — dừng lại.");
                    return null;
                }

                string stateName = EnemyAnimator.GetStateName(animation);
                AnimatorState state = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
                if (state == null)
                {
                    // Xếp lưới 4 cột để dễ nhìn trong cửa sổ Animator.
                    var position = new Vector3(300f + (i % 4) * 220f, (i / 4) * 80f, 0f);
                    state = stateMachine.AddState(stateName, position);
                }

                state.motion = clip;
                state.writeDefaultValues = false;
                if (animation == EnemyAnimation.Idle)
                {
                    stateMachine.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip BuildClip(EnemyArtSet set, EnemyAnimation animation, ArtAnimation spec)
        {
            string sheetPath = $"{set.SpriteFolder}/{set.SpritePrefix}{GetArtName(set, animation)}.png";
            Sprite[] frames = LoadFrames(sheetPath);
            if (frames.Length == 0 || spec.durationsMs == null || spec.durationsMs.Length != frames.Length ||
                spec.durationsMs.Any(duration => duration <= 0))
            {
                return null;
            }

            if (spec.events != null && spec.events.Any(e => e.frame < 0 || e.frame >= frames.Length ||
                (e.fn != "HitboxOpen" && e.fn != "HitboxClose")))
            {
                throw new InvalidOperationException($"Invalid {set.Name} events: {animation}");
            }

            string clipPath = $"{set.AnimationFolder}/{set.Name}_{GetArtName(set, animation)}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = clip == null;
            if (isNew)
            {
                clip = new AnimationClip();
            }

            clip.frameRate = ClipFrameRate;

            // Mỗi frame có thời lượng riêng (smear 33 ms, follow-through dài) → key đặt theo thời điểm cộng dồn.
            // Thêm 1 key lặp lại frame cuối ở cuối clip để frame cuối được hiển thị đủ thời lượng
            // (nếu không, frame cuối bị "nuốt" khi loop).
            var frameStarts = new float[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
            {
                frameStarts[i + 1] = frameStarts[i] + spec.durationsMs[i] / 1000f;
            }

            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = frameStarts[i], value = frames[i] };
            }
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frameStarts[^1], value = frames[^1] };

            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            // Animation Event → EnemyAnimationEvents (cùng GameObject với Animator).
            ArtEvent[] events = spec.events ?? Array.Empty<ArtEvent>();
            var clipEvents = new AnimationEvent[events.Length];
            for (int i = 0; i < events.Length; i++)
            {
                clipEvents[i] = new AnimationEvent
                {
                    time = frameStarts[events[i].frame],
                    functionName = events[i].fn,
                    intParameter = events[i].intArg,
                };
            }
            AnimationUtility.SetAnimationEvents(clip, clipEvents);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = spec.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }

            Debug.Log($"[SecretMission] ✔ {clipPath}: {frames.Length} frame, {frameStarts[^1]:0.###} s{(spec.loop ? ", loop" : string.Empty)}, {events.Length} event");
            return clip;
        }

        /// <summary>Sprite con của sheet, sắp theo số thứ tự cuối tên (<c>_0, _1, … _10</c>), không theo chữ cái.</summary>
        private static Sprite[] LoadFrames(string sheetPath) =>
            AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(sprite => FrameIndex(sprite.name))
                .ToArray();

        private static int FrameIndex(string spriteName)
        {
            int separator = spriteName.LastIndexOf('_');
            return separator >= 0 && int.TryParse(spriteName.AsSpan(separator + 1), out int index) ? index : 0;
        }

        // ───────────────────────────── Prefab ─────────────────────────────

        private static void BuildPrefab(EnemyArtSet set, AnimatorController controller)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(set.PrefabPath) != null)
            {
                // Prefab đã có (có thể đã được chỉnh tay) — chỉ gán lại controller (và bộ nhận Animation Event
                // nếu thiếu), không dựng lại từ đầu.
                GameObject contents = PrefabUtility.LoadPrefabContents(set.PrefabPath);
                Animator existingAnimator = contents.GetComponentInChildren<Animator>();
                if (existingAnimator != null)
                {
                    existingAnimator.runtimeAnimatorController = controller;
                    if (!existingAnimator.TryGetComponent(out EnemyAnimationEvents _))
                    {
                        existingAnimator.gameObject.AddComponent<EnemyAnimationEvents>();
                    }
                }
                EnsureController(contents, set.EnemyDataPath);
                PrefabUtility.SaveAsPrefabAsset(contents, set.PrefabPath);
                PrefabUtility.UnloadPrefabContents(contents);
                Debug.Log($"[SecretMission] Prefab đã tồn tại, chỉ cập nhật Animator Controller: {set.PrefabPath}");
                return;
            }

            var root = new GameObject(set.PrefabName) { tag = AshigaruTag, layer = GameLayers.Enemy };

            var body = root.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Pivot sprite nằm ở chân → collider đặt từ y = 0 lên trên.
            var collider = root.AddComponent<CapsuleCollider2D>();
            collider.direction = CapsuleDirection2D.Vertical;
            collider.size = BodySize;
            collider.offset = new Vector2(0f, BodySize.y * 0.5f);

            // Sprite + Animator tách sang con để lật/squash hình không ảnh hưởng vật lý.
            var visual = new GameObject(VisualChildName) { layer = GameLayers.Enemy };
            visual.transform.SetParent(root.transform, false);

            var spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingLayerName = GameLayers.Sorting.Enemies;
            spriteRenderer.sprite = LoadFrames($"{set.SpriteFolder}/{set.SpritePrefix}{EnemyAnimation.Idle}.png").FirstOrDefault();

            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            visual.AddComponent<EnemyAnimator>();
            visual.AddComponent<EnemyAnimationEvents>();
            EnsureController(root, set.EnemyDataPath);

            PrefabUtility.SaveAsPrefabAsset(root, set.PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log($"[SecretMission] ✔ Tạo prefab: {set.PrefabPath}");
        }

        /// <summary>Gắn AI (<see cref="EnemyController"/>) lên root nếu thiếu và gán EnemyData của loại địch nếu chưa có.</summary>
        private static void EnsureController(GameObject root, string enemyDataPath)
        {
            if (!root.TryGetComponent(out EnemyController controller))
            {
                controller = root.AddComponent<EnemyController>();
            }

            var serialized = new SerializedObject(controller);
            SerializedProperty data = serialized.FindProperty("_data");
            if (data.objectReferenceValue == null)
            {
                data.objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(enemyDataPath);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ───────────────────────────── Art set ─────────────────────────────

        /// <summary>Đường dẫn asset của một bộ art địch dùng chung FSM/clip layout của Ashigaru.</summary>
        private sealed class EnemyArtSet
        {
            public EnemyArtSet(string name, string prefabPath, string attackArtName)
            {
                Name = name;
                PrefabPath = prefabPath;
                AttackArtName = attackArtName;
            }

            /// <summary>Tên ngắn: thư mục art/animation, tiền tố clip (<c>Name_Idle.anim</c>) và controller.</summary>
            public string Name { get; }
            public string PrefabPath { get; }
            public string AttackArtName { get; }
            public string PrefabName => "Enemy_" + Name;
            public string SpriteFolder => $"{ProjectRoot}/Art/Characters/Enemies/Yari/{Name}";
            public string SpritePrefix => $"Enemy_{Name}_";
            public string ManifestPath => $"{SpriteFolder}/{SpritePrefix}Animations.json";
            public string AnimationFolder => $"{ProjectRoot}/Animations/Enemies/Yari/{Name}";
            public string ControllerPath => $"{AnimationFolder}/{Name}_AC.controller";
            public string EnemyDataPath => $"{ProjectRoot}/Data/Enemies/Yari/EnemyData_{Name}.asset";
        }

        // ───────────────────────────── Manifest ─────────────────────────────
        // DTO cho JsonUtility: tên field phải trùng key JSON do ashigaru_sprites.py ghi ra.
#pragma warning disable 0649
        [Serializable]
        private sealed class ArtManifest
        {
            public ArtAnimation[] animations;
        }

        [Serializable]
        private sealed class ArtAnimation
        {
            public string name;
            public bool loop;
            public int[] durationsMs;
            public ArtEvent[] events;
        }

        [Serializable]
        private sealed class ArtEvent
        {
            public int frame;
            public string fn;
            public int intArg;
        }
#pragma warning restore 0649
    }
}

using System;
using System.Linq;
using SecretMission.Core;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Player;
using SecretMission.Gameplay.Vfx;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 5.1 (CLAUDE.md – Roadmap): từ sprite sheet <c>Art/Characters/Player/Player_Ninja_*.png</c>
    /// và manifest <c>Player_Ninja_Animations.json</c> (thời lượng từng frame, loop, Animation Event — sinh bởi
    /// <c>Tools/ArtGen/ninja_sprites.py</c>) sinh Animation Clip, <c>Player_AC.controller</c>
    /// (không transition — FSM điều khiển) và <c>Player.prefab</c>. Mục <c>vfx</c> của manifest (VFX tách khỏi nhân vật,
    /// vd. vệt chém đòn 5 <c>Art/VFX/VFX_SenkoSlash.png</c>) thành prefab <c>Prefabs/VFX/VFX_&lt;Name&gt;.prefab</c>
    /// (<see cref="SpriteFlipbook"/> + <see cref="SlashBurstDamage"/>), gán vào <see cref="VfxSpawner"/> trên root Player.
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Build Player Animations (5.1).
    /// Idempotent: chạy lại sau khi artist vẽ lại sheet sẽ cập nhật clip tại chỗ (giữ GUID, không mất tham chiếu).
    /// </summary>
    public static class PlayerArtSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Player Animations (5.1)";

        private const string ProjectRoot = "Assets/_Project";
        private const string SpriteFolder = ProjectRoot + "/Art/Characters/Player";
        private const string SpritePrefix = "Player_Ninja_";
        private const string ManifestPath = SpriteFolder + "/Player_Ninja_Animations.json";
        private const string AnimationFolder = ProjectRoot + "/Animations/Player";
        private const string ControllerPath = AnimationFolder + "/Player_AC.controller";
        private const string PrefabFolder = ProjectRoot + "/Prefabs/Player";
        internal const string PrefabPath = PrefabFolder + "/Player.prefab";
        private const string VfxSpriteFolder = ProjectRoot + "/Art/VFX";
        private const string VfxPrefabFolder = ProjectRoot + "/Prefabs/VFX";

        /// <summary>VFX spawn bởi event SlashVfxSpawn của Attack5 → gán vào VfxSpawner của Player.</summary>
        private const string FinisherSlashVfxName = "SenkoSlash";

        private const string VisualChildName = "Visual";
        private const string PlayerTag = "Player";

        /// <summary>Frame rate lưu trong clip — chỉ ảnh hưởng lưới chỉnh sửa; key đặt theo mili-giây trong manifest.</summary>
        private const float ClipFrameRate = 60f;

        // Thân nhân vật (không tính chỏm tóc) cao ~90 px trong frame HD 256×192, PPU 48 (CLAUDE.md mục 5.4)
        // = 0.75 × 1.875 unit — đúng bằng bản cũ 12×30 px @ PPU 16, nên đổi art không đổi kích thước gameplay.
        private static readonly Vector2 BodySize = new Vector2(36f, 90f) / LedgeGeometry.PixelsPerUnit;

        [MenuItem(MenuPath, priority = 10)]
        private static void RunAll()
        {
            Phase0ProjectSetup.EnsureFolder(AnimationFolder);
            Phase0ProjectSetup.EnsureFolder(PrefabFolder);
            Phase0ProjectSetup.EnsureFolder(VfxPrefabFolder);

            ArtManifest manifest = LoadManifest();
            if (manifest == null)
            {
                return;
            }

            AnimatorController controller = BuildController(manifest);
            if (controller == null)
            {
                return;
            }

            SpriteFlipbook finisherSlash = null;
            foreach (ArtVfx vfx in manifest.vfx ?? Array.Empty<ArtVfx>())
            {
                SpriteFlipbook built = BuildVfxPrefab(vfx);
                if (vfx.name == FinisherSlashVfxName)
                {
                    finisherSlash = built;
                }
            }
            if (finisherSlash == null)
            {
                Debug.LogError($"[SecretMission] Thiếu VFX {FinisherSlashVfxName} — đòn 5 sẽ không có vệt chém / sát thương nổ.");
            }

            BuildPrefab(controller, finisherSlash);
            AssetDatabase.SaveAssets();
            Debug.Log("[SecretMission] ✔ Phase 5.1: Animation Clip + Player_AC + VFX + Player.prefab sẵn sàng.");
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRunAll() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────────────────────────── Animation ─────────────────────────────

        private static ArtManifest LoadManifest()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (json == null)
            {
                Debug.LogError($"[SecretMission] Thiếu {ManifestPath} — chạy python3 Tools/ArtGen/ninja_sprites.py.");
                return null;
            }
            return JsonUtility.FromJson<ArtManifest>(json.text);
        }

        private static AnimatorController BuildController(ArtManifest manifest)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            var animations = (PlayerAnimation[])Enum.GetValues(typeof(PlayerAnimation));
            for (int i = 0; i < animations.Length; i++)
            {
                PlayerAnimation animation = animations[i];
                ArtAnimation spec = manifest.animations?.FirstOrDefault(a => a.name == animation.ToString());
                if (spec == null)
                {
                    Debug.LogError($"[SecretMission] {ManifestPath} không có animation {animation} — dừng lại.");
                    return null;
                }

                AnimationClip clip = BuildClip(animation, spec);
                if (clip == null)
                {
                    Debug.LogError($"[SecretMission] Sprite sheet của {animation} thiếu hoặc lệch số frame với manifest — dừng lại.");
                    return null;
                }

                string stateName = PlayerAnimator.GetStateName(animation);
                AnimatorState state = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
                if (state == null)
                {
                    // Xếp lưới 4 cột để dễ nhìn trong cửa sổ Animator.
                    var position = new Vector3(300f + (i % 4) * 220f, (i / 4) * 80f, 0f);
                    state = stateMachine.AddState(stateName, position);
                }

                state.motion = clip;
                state.writeDefaultValues = false;
                if (animation == PlayerAnimation.Idle)
                {
                    stateMachine.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip BuildClip(PlayerAnimation animation, ArtAnimation spec)
        {
            string sheetPath = $"{SpriteFolder}/{SpritePrefix}{animation}.png";
            Sprite[] frames = LoadFrames(sheetPath);
            if (frames.Length == 0 || spec.durationsMs == null || spec.durationsMs.Length != frames.Length)
            {
                return null;
            }

            string clipPath = $"{AnimationFolder}/Player_{animation}.anim";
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

            // Animation Event → PlayerAnimationEvents (cùng GameObject với Animator).
            ArtEvent[] events = spec.events ?? Array.Empty<ArtEvent>();
            var clipEvents = new AnimationEvent[events.Length];
            for (int i = 0; i < events.Length; i++)
            {
                clipEvents[i] = new AnimationEvent
                {
                    time = frameStarts[Mathf.Clamp(events[i].frame, 0, frames.Length - 1)],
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

        // ───────────────────────────── VFX ─────────────────────────────

        /// <summary>
        /// Dựng / cập nhật <c>VFX_&lt;Name&gt;.prefab</c>: SpriteRenderer (sorting layer VFX) + SpriteFlipbook (frame + thời lượng
        /// theo manifest) + SlashBurstDamage (nổ sát thương ở frame cue). Prefab đã có thì chỉ cập nhật dữ liệu, giữ GUID.
        /// </summary>
        private static SpriteFlipbook BuildVfxPrefab(ArtVfx vfx)
        {
            string sheetName = $"VFX_{vfx.name}";
            Sprite[] frames = LoadFrames($"{VfxSpriteFolder}/{sheetName}.png");
            if (frames.Length == 0 || vfx.durationsMs == null || vfx.durationsMs.Length != frames.Length)
            {
                Debug.LogError($"[SecretMission] Sheet {VfxSpriteFolder}/{sheetName}.png thiếu hoặc lệch số frame với manifest.");
                return null;
            }

            string prefabPath = $"{VfxPrefabFolder}/{sheetName}.prefab";
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(sheetName);
            try
            {
                var spriteRenderer = EnsureComponent<SpriteRenderer>(root);
                spriteRenderer.sortingLayerName = GameLayers.Sorting.Vfx;
                spriteRenderer.sprite = frames[0];

                var flipbook = EnsureComponent<SpriteFlipbook>(root);
                float[] durations = vfx.durationsMs.Select(ms => ms / 1000f).ToArray();
                var serialized = new SerializedObject(flipbook);
                SetObjectArray(serialized.FindProperty("_frames"), frames);
                SerializedProperty durationsProperty = serialized.FindProperty("_frameDurations");
                durationsProperty.arraySize = durations.Length;
                for (int i = 0; i < durations.Length; i++)
                {
                    durationsProperty.GetArrayElementAtIndex(i).floatValue = durations[i];
                }
                serialized.FindProperty("_cueFrame").intValue = vfx.cueFrame;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                EnsureComponent<SlashBurstDamage>(root);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                if (exists)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            Debug.Log($"[SecretMission] ✔ {prefabPath}: {frames.Length} frame, cue ở frame {vfx.cueFrame}, spawn ở {vfx.host}[{vfx.hostFrame}]");
            return AssetDatabase.LoadAssetAtPath<SpriteFlipbook>(prefabPath);
        }

        private static void SetObjectArray(SerializedProperty property, UnityEngine.Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        /// <summary>Gắn VfxSpawner (vệt chém đòn 5) lên root Player và gán prefab.</summary>
        private static void WireFinisherSlash(GameObject playerRoot, SpriteFlipbook finisherSlash)
        {
            var spawner = new SerializedObject(EnsureComponent<VfxSpawner>(playerRoot));
            spawner.FindProperty("_prefab").objectReferenceValue = finisherSlash;
            spawner.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───────────────────────────── Prefab ─────────────────────────────

        private static void BuildPrefab(AnimatorController controller, SpriteFlipbook finisherSlash)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                // Prefab đã có (có thể đã được chỉnh tay) — chỉ gán lại controller (và bộ nhận Animation Event
                // nếu thiếu), không dựng lại từ đầu.
                GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                Animator existingAnimator = contents.GetComponentInChildren<Animator>();
                if (existingAnimator != null)
                {
                    existingAnimator.runtimeAnimatorController = controller;
                    if (!existingAnimator.TryGetComponent(out PlayerAnimationEvents _))
                    {
                        existingAnimator.gameObject.AddComponent<PlayerAnimationEvents>();
                    }
                }
                WireFinisherSlash(contents, finisherSlash);
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                PrefabUtility.UnloadPrefabContents(contents);
                Debug.Log($"[SecretMission] Prefab đã tồn tại, chỉ cập nhật Animator Controller + VFX vệt chém: {PrefabPath}");
                return;
            }

            var root = new GameObject("Player") { tag = PlayerTag, layer = GameLayers.Player };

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
            var visual = new GameObject(VisualChildName) { layer = GameLayers.Player };
            visual.transform.SetParent(root.transform, false);

            var spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingLayerName = GameLayers.Sorting.Player;
            spriteRenderer.sprite = LoadFrames($"{SpriteFolder}/{SpritePrefix}{PlayerAnimation.Idle}.png").FirstOrDefault();

            var animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            visual.AddComponent<PlayerAnimator>();
            visual.AddComponent<PlayerAnimationEvents>();
            WireFinisherSlash(root, finisherSlash);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log($"[SecretMission] ✔ Tạo prefab: {PrefabPath}");
        }

        // ───────────────────────────── Manifest ─────────────────────────────
        // DTO cho JsonUtility: tên field phải trùng key JSON do ninja_sprites.py ghi ra.
#pragma warning disable 0649
        [Serializable]
        private sealed class ArtManifest
        {
            public ArtAnimation[] animations;
            public ArtVfx[] vfx;
        }

        [Serializable]
        private sealed class ArtVfx
        {
            public string name;
            public string host;
            public int hostFrame;
            public int cueFrame;
            public int[] durationsMs;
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

using System;
using System.Collections.Generic;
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
    /// Công cụ Phase 5.1 (CLAUDE.md – Roadmap): dựng Ninja từ bộ art redesign
    /// (<c>Art/Characters/Player/Redesign/</c>, 43 PPU) theo manifest <c>Player_Ninja_Redesign_Gameplay.json</c>
    /// (sinh bởi <c>python3 Tools/ArtGen/player_redesign_gameplay.py</c> — map clip art → <see cref="PlayerAnimation"/>,
    /// thời lượng từng frame, Animation Event, VFX, Gama, Kuji).
    /// <list type="bullet">
    /// <item>Clip <c>Animations/Player/Player_&lt;Anim&gt;.anim</c>: sprite thân + hai lớp FX con <c>FXBack</c> / <c>FXFront</c>
    /// (vệt kiếm của 3 đòn chém, frame khớp 1–1 với thân; clip không có FX thì tắt sprite hai lớp này).</item>
    /// <item><c>Player_AC.controller</c>: mỗi <see cref="PlayerAnimation"/> một state, không transition; state thừa bị xóa.</item>
    /// <item>VFX <c>Prefabs/VFX/VFX_&lt;Name&gt;.prefab</c> (khói tiếp đất, khói chân khi lướt, bóng lướt mờ dần).</item>
    /// <item>Nhẫn thuật <c>Prefabs/VFX/Jutsu_Gama.prefab</c> (<see cref="SpriteSequence"/>: khói, cóc, chấn động) và
    /// <c>Jutsu_Kuji.prefab</c> (<see cref="KujiCutWave"/>: lưới chín nhát).</item>
    /// <item><c>Prefabs/Player/Player.prefab</c>: gán controller, thêm FX con, nối VfxSpawner + prefab nhẫn thuật vào
    /// <see cref="PlayerController"/>.</item>
    /// </list>
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Build Player Animations (5.1). Idempotent — giữ GUID clip / prefab.
    /// </summary>
    public static class PlayerArtSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Player Animations (5.1)";

        private const string ProjectRoot = "Assets/_Project";
        private const string SpriteFolder = ProjectRoot + "/Art/Characters/Player";
        private const string ManifestPath = SpriteFolder + "/Player_Ninja_Redesign_Gameplay.json";
        private const string AnimationFolder = ProjectRoot + "/Animations/Player";
        private const string ControllerPath = AnimationFolder + "/Player_AC.controller";
        private const string PrefabFolder = ProjectRoot + "/Prefabs/Player";
        internal const string PrefabPath = PrefabFolder + "/Player.prefab";
        private const string VfxPrefabFolder = ProjectRoot + "/Prefabs/VFX";
        private const string GamaPrefabPath = VfxPrefabFolder + "/Jutsu_Gama.prefab";
        private const string KujiPrefabPath = VfxPrefabFolder + "/Jutsu_Kuji.prefab";

        private const string VisualChildName = "Visual";
        private const string FxBackChildName = "FXBack";
        private const string FxFrontChildName = "FXFront";
        private const string PlayerTag = "Player";

        private const string LandingSmokeVfx = "LandingSmoke";
        private const string DashSmokeVfx = "DashFootSmoke";
        private const string DashSilhouetteVfx = "DashSilhouette";

        /// <summary>Frame rate lưu trong clip — chỉ ảnh hưởng lưới chỉnh sửa; key đặt theo mili-giây trong manifest.</summary>
        private const float ClipFrameRate = 60f;

        // Collider thân (unit): ~88% chiều cao art (111 px / 43 PPU ≈ 2.58 u), hơi thấp hơn Kagemusha (collider 2.8 u).
        private static readonly Vector2 BodySize = new(0.9f, 2.27f);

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

            var vfxPrefabs = new Dictionary<string, SpriteFlipbook>();
            foreach (ArtVfx vfx in manifest.vfx ?? Array.Empty<ArtVfx>())
            {
                SpriteFlipbook built = BuildVfxPrefab(vfx);
                if (built != null)
                {
                    vfxPrefabs[vfx.name] = built;
                }
            }

            SpriteSequence gama = BuildGamaPrefab(manifest.gama);
            KujiCutWave kuji = BuildKujiPrefab(manifest.kuji);

            BuildPrefab(manifest, controller, vfxPrefabs, gama, kuji);
            AssetDatabase.SaveAssets();
            Debug.Log("[SecretMission] ✔ Phase 5.1: clip + Player_AC + VFX + Jutsu_Gama / Jutsu_Kuji + Player.prefab sẵn sàng.");
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRunAll() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────────────────────────── Animation ─────────────────────────────

        private static ArtManifest LoadManifest()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (json == null)
            {
                Debug.LogError($"[SecretMission] Thiếu {ManifestPath} — chạy python3 Tools/ArtGen/player_redesign_gameplay.py.");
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
            var wanted = new HashSet<string>(animations.Select(PlayerAnimator.GetStateName));

            // State của bộ art cũ (Attack4, Attack5…) không còn trong enum → xóa.
            foreach (ChildAnimatorState child in stateMachine.states)
            {
                if (!wanted.Contains(child.state.name))
                {
                    Debug.Log($"[SecretMission] Xóa state thừa {child.state.name} khỏi Player_AC.");
                    stateMachine.RemoveState(child.state);
                }
            }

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
                    Debug.LogError($"[SecretMission] Sheet của {animation} ({spec.sheet}) thiếu hoặc lệch số frame với manifest — dừng lại.");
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
            Sprite[] frames = LoadFrames(SheetPath(spec.sheet));
            if (frames.Length == 0 || spec.durationsMs == null || spec.durationsMs.Length != frames.Length)
            {
                return null;
            }
            Sprite[] fxFront = LoadFxFrames(spec.fxFront, frames.Length, animation);
            Sprite[] fxBack = LoadFxFrames(spec.fxBack, frames.Length, animation);

            string clipPath = $"{AnimationFolder}/Player_{animation}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = clip == null;
            if (isNew)
            {
                clip = new AnimationClip();
            }

            clip.ClearCurves();
            clip.frameRate = ClipFrameRate;

            // Mỗi frame có thời lượng riêng → key đặt theo thời điểm cộng dồn; thêm key lặp frame cuối ở cuối clip
            // để frame cuối hiện đủ thời lượng (không bị "nuốt" khi loop).
            var frameStarts = new float[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
            {
                frameStarts[i + 1] = frameStarts[i] + spec.durationsMs[i] / 1000f;
            }

            SetSpriteCurve(clip, string.Empty, frames, frameStarts);
            // Lớp FX: clip nào cũng ghi đè (writeDefaultValues = false) — clip không có FX đặt sprite null để vệt
            // kiếm của đòn trước không đọng lại.
            SetSpriteCurve(clip, FxBackChildName, fxBack, frameStarts);
            SetSpriteCurve(clip, FxFrontChildName, fxFront, frameStarts);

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

            Debug.Log($"[SecretMission] ✔ {clipPath} ← {spec.clip}: {frames.Length} frame, {frameStarts[^1]:0.###} s" +
                $"{(spec.loop ? ", loop" : string.Empty)}, {events.Length} event{(fxFront != null ? ", FX" : string.Empty)}");
            return clip;
        }

        /// <summary>Sheet FX của clip (khớp 1–1 frame thân); trống → null (clip tắt lớp FX).</summary>
        private static Sprite[] LoadFxFrames(string sheet, int bodyFrameCount, PlayerAnimation animation)
        {
            if (string.IsNullOrEmpty(sheet))
            {
                return null;
            }
            Sprite[] frames = LoadFrames(SheetPath(sheet));
            if (frames.Length != bodyFrameCount)
            {
                Debug.LogWarning($"[SecretMission] FX {sheet} của {animation} có {frames.Length} frame, thân có {bodyFrameCount} — bỏ FX.");
                return null;
            }
            return frames;
        }

        /// <summary>Curve sprite trên <paramref name="path"/>; <paramref name="frames"/> null → một key sprite rỗng.</summary>
        private static void SetSpriteCurve(AnimationClip clip, string path, Sprite[] frames, float[] frameStarts)
        {
            var binding = EditorCurveBinding.PPtrCurve(path, typeof(SpriteRenderer), "m_Sprite");
            ObjectReferenceKeyframe[] keys;
            if (frames == null)
            {
                keys = new[] { new ObjectReferenceKeyframe { time = 0f, value = null } };
            }
            else
            {
                keys = new ObjectReferenceKeyframe[frames.Length + 1];
                for (int i = 0; i < frames.Length; i++)
                {
                    keys[i] = new ObjectReferenceKeyframe { time = frameStarts[i], value = frames[i] };
                }
                keys[frames.Length] = new ObjectReferenceKeyframe { time = frameStarts[^1], value = frames[^1] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        }

        private static string SheetPath(string relative) => $"{SpriteFolder}/{relative}";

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

        private static float[] ToSeconds(int[] milliseconds) =>
            (milliseconds ?? Array.Empty<int>()).Select(ms => ms / 1000f).ToArray();

        // ───────────────────────────── VFX ─────────────────────────────

        /// <summary>
        /// Dựng / cập nhật <c>VFX_&lt;Name&gt;.prefab</c>: SpriteRenderer (sorting layer VFX) + <see cref="SpriteFlipbook"/>
        /// (frame, thời lượng, độ mờ ban đầu, mờ dần). Prefab đã có thì chỉ cập nhật dữ liệu, giữ GUID.
        /// </summary>
        private static SpriteFlipbook BuildVfxPrefab(ArtVfx vfx)
        {
            Sprite[] frames = LoadFrames(SheetPath(vfx.sheet));
            if (frames.Length == 0 || vfx.durationsMs == null || vfx.durationsMs.Length != frames.Length)
            {
                Debug.LogError($"[SecretMission] Sheet {vfx.sheet} thiếu hoặc lệch số frame với manifest.");
                return null;
            }

            string prefabPath = $"{VfxPrefabFolder}/VFX_{vfx.name}.prefab";
            EditPrefab(prefabPath, $"VFX_{vfx.name}", root =>
            {
                var spriteRenderer = EnsureComponent<SpriteRenderer>(root);
                spriteRenderer.sortingLayerName = GameLayers.Sorting.Vfx;
                spriteRenderer.sprite = frames[0];

                var serialized = new SerializedObject(EnsureComponent<SpriteFlipbook>(root));
                SetObjectArray(serialized.FindProperty("_frames"), frames);
                SetFloatArray(serialized.FindProperty("_frameDurations"), ToSeconds(vfx.durationsMs));
                serialized.FindProperty("_cueFrame").intValue = -1;
                serialized.FindProperty("_startAlpha").floatValue = vfx.startAlpha;
                serialized.FindProperty("_fadeOut").boolValue = vfx.fadeOut;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });

            Debug.Log($"[SecretMission] ✔ {prefabPath}: {frames.Length} frame");
            return AssetDatabase.LoadAssetAtPath<SpriteFlipbook>(prefabPath);
        }

        /// <summary>
        /// <c>Jutsu_Gama.prefab</c>: mỗi lớp (khói đến, cóc, chấn động, khói đi) một SpriteRenderer con trên sorting layer
        /// Player (thứ tự so với Ninja = 0 theo art); <see cref="SpriteSequence"/> phát chúng theo mốc thời gian,
        /// cue = lúc cóc chạm đất (gây sát thương).
        /// </summary>
        private static SpriteSequence BuildGamaPrefab(ArtGama gama)
        {
            if (gama?.layers == null || gama.layers.Length == 0)
            {
                Debug.LogError("[SecretMission] Manifest thiếu mục gama — không dựng Jutsu_Gama.");
                return null;
            }

            bool isValid = true;
            EditPrefab(GamaPrefabPath, "Jutsu_Gama", root =>
            {
                var sequence = EnsureComponent<SpriteSequence>(root);
                var serialized = new SerializedObject(sequence);
                SerializedProperty layers = serialized.FindProperty("_layers");
                layers.arraySize = gama.layers.Length;
                for (int i = 0; i < gama.layers.Length; i++)
                {
                    ArtGamaLayer spec = gama.layers[i];
                    Sprite[] frames = LoadFrames(SheetPath(spec.sheet));
                    if (frames.Length != (spec.durationsMs?.Length ?? 0))
                    {
                        Debug.LogError($"[SecretMission] Gama: sheet {spec.sheet} lệch số frame với manifest.");
                        isValid = false;
                    }

                    SpriteRenderer renderer = EnsureComponent<SpriteRenderer>(EnsureChild(root, spec.name));
                    renderer.sortingLayerName = GameLayers.Sorting.Player;
                    renderer.sortingOrder = spec.sortingOrder;
                    renderer.sprite = null;
                    renderer.enabled = false;

                    SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                    layer.FindPropertyRelative("_renderer").objectReferenceValue = renderer;
                    SetObjectArray(layer.FindPropertyRelative("_frames"), frames);
                    SetFloatArray(layer.FindPropertyRelative("_frameDurations"), ToSeconds(spec.durationsMs));
                    layer.FindPropertyRelative("_startTime").floatValue = spec.startMs / 1000f;
                    SerializedProperty motion = layer.FindPropertyRelative("_motionKeys");
                    ArtKey[] keys = spec.motion ?? Array.Empty<ArtKey>();
                    motion.arraySize = keys.Length;
                    for (int k = 0; k < keys.Length; k++)
                    {
                        motion.GetArrayElementAtIndex(k).vector3Value = new Vector3(keys[k].ms / 1000f, keys[k].x, keys[k].y);
                    }
                }
                serialized.FindProperty("_duration").floatValue = gama.durationMs / 1000f;
                serialized.FindProperty("_cueTime").floatValue = gama.impactMs / 1000f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });

            if (!isValid)
            {
                return null;
            }
            Debug.Log($"[SecretMission] ✔ {GamaPrefabPath}: {gama.layers.Length} lớp, chạm đất ở {gama.impactMs} ms");
            return AssetDatabase.LoadAssetAtPath<SpriteSequence>(GamaPrefabPath);
        }

        /// <summary><c>Jutsu_Kuji.prefab</c>: chín nhát (5 dọc, 4 ngang) là SpriteRenderer con; <see cref="KujiCutWave"/> bay + gây sát thương.</summary>
        private static KujiCutWave BuildKujiPrefab(ArtKuji kuji)
        {
            if (kuji?.cuts == null || kuji.cuts.Length == 0)
            {
                Debug.LogError("[SecretMission] Manifest thiếu mục kuji — không dựng Jutsu_Kuji.");
                return null;
            }

            EditPrefab(KujiPrefabPath, "Jutsu_Kuji", root =>
            {
                var renderers = new SpriteRenderer[kuji.cuts.Length];
                for (int i = 0; i < kuji.cuts.Length; i++)
                {
                    ArtKujiCut cut = kuji.cuts[i];
                    GameObject child = EnsureChild(root, cut.name);
                    child.transform.localPosition = ToVector(cut.offset);
                    SpriteRenderer renderer = EnsureComponent<SpriteRenderer>(child);
                    renderer.sortingLayerName = GameLayers.Sorting.Vfx;
                    renderer.sprite = LoadFrames(SheetPath(cut.sprite)).FirstOrDefault();
                    if (renderer.sprite == null)
                    {
                        Debug.LogError($"[SecretMission] Kuji: thiếu sprite {cut.sprite}.");
                    }
                    renderers[i] = renderer;
                }

                var serialized = new SerializedObject(EnsureComponent<KujiCutWave>(root));
                SetObjectArray(serialized.FindProperty("_cuts"), renderers);
                serialized.FindProperty("_launchOffset").vector2Value = ToVector(kuji.originOffset);
                serialized.FindProperty("_travel").vector2Value = ToVector(kuji.travel);
                serialized.FindProperty("_lifetime").floatValue = kuji.lifetimeMs / 1000f;
                serialized.FindProperty("_fadeInTime").floatValue = kuji.fadeInMs / 1000f;
                serialized.FindProperty("_fadeOutStart").floatValue = kuji.fadeOutStartMs / 1000f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });

            Debug.Log($"[SecretMission] ✔ {KujiPrefabPath}: {kuji.cuts.Length} nhát, bay {kuji.travel?.FirstOrDefault():0.##} u trong {kuji.lifetimeMs} ms");
            return AssetDatabase.LoadAssetAtPath<KujiCutWave>(KujiPrefabPath);
        }

        // ───────────────────────────── Prefab ─────────────────────────────

        private static void BuildPrefab(ArtManifest manifest, AnimatorController controller,
            IReadOnlyDictionary<string, SpriteFlipbook> vfx, SpriteSequence gama, KujiCutWave kuji)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : CreatePlayerRoot();
            try
            {
                Animator animator = root.GetComponentInChildren<Animator>(true);
                if (animator == null)
                {
                    animator = EnsureChild(root, VisualChildName).AddComponent<Animator>();
                }
                animator.runtimeAnimatorController = controller;
                GameObject visual = animator.gameObject;
                EnsureComponent<PlayerAnimator>(visual);
                EnsureComponent<PlayerAnimationEvents>(visual);

                var body = EnsureComponent<SpriteRenderer>(visual);
                body.sortingLayerName = GameLayers.Sorting.Player;
                body.sortingOrder = 0;
                ArtAnimation idle = manifest.animations.First(a => a.name == nameof(PlayerAnimation.Idle));
                body.sprite = LoadFrames(SheetPath(idle.sheet)).FirstOrDefault();

                // Collider thân theo cỡ art hiện tại (prefab cũ còn cỡ của bộ art 16 PPU).
                if (root.TryGetComponent(out CapsuleCollider2D capsule))
                {
                    capsule.direction = CapsuleDirection2D.Vertical;
                    capsule.size = BodySize;
                    capsule.offset = new Vector2(0f, BodySize.y * 0.5f);
                }

                // Lớp vệt kiếm sau / trước thân (Attack*_FXBack / FXFront), cùng pivot với thân.
                EnsureFxLayer(visual, FxBackChildName, -1);
                EnsureFxLayer(visual, FxFrontChildName, 1);

                // VfxSpawner cũ (vệt chém đòn 5) trên root → bỏ; mỗi VFX một spawner con.
                if (root.TryGetComponent(out VfxSpawner legacySpawner))
                {
                    UnityEngine.Object.DestroyImmediate(legacySpawner, true);
                }
                VfxSpawner landing = EnsureSpawner(root, LandingSmokeVfx, vfx);
                VfxSpawner dashSmoke = EnsureSpawner(root, DashSmokeVfx, vfx);
                VfxSpawner silhouette = EnsureSpawner(root, DashSilhouetteVfx, vfx);

                if (!root.TryGetComponent(out PlayerController controllerComponent))
                {
                    Debug.LogWarning("[SecretMission] Player.prefab chưa có PlayerController — chạy Setup Player Controller (1.2) " +
                        "rồi chạy lại menu này để nối VFX + nhẫn thuật.");
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                    return;
                }
                var serialized = new SerializedObject(controllerComponent);
                serialized.FindProperty("_animator").objectReferenceValue = visual.GetComponent<PlayerAnimator>();
                serialized.FindProperty("_animationEvents").objectReferenceValue = visual.GetComponent<PlayerAnimationEvents>();
                serialized.FindProperty("_landingSmokeSpawner").objectReferenceValue = landing;
                serialized.FindProperty("_dashSmokeSpawner").objectReferenceValue = dashSmoke;
                serialized.FindProperty("_dashSilhouetteSpawner").objectReferenceValue = silhouette;
                serialized.FindProperty("_gamaEffectPrefab").objectReferenceValue = gama;
                serialized.FindProperty("_kujiEffectPrefab").objectReferenceValue = kuji;
                serialized.ApplyModifiedPropertiesWithoutUndo();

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
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
            Debug.Log($"[SecretMission] ✔ {(exists ? "Cập nhật" : "Tạo")} prefab: {PrefabPath}");
        }

        private static GameObject CreatePlayerRoot()
        {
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

            // Sprite + Animator tách sang con để lật / squash hình không ảnh hưởng vật lý.
            var visual = new GameObject(VisualChildName) { layer = GameLayers.Player };
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<SpriteRenderer>();
            visual.AddComponent<Animator>();
            return root;
        }

        private static void EnsureFxLayer(GameObject visual, string name, int sortingOrder)
        {
            GameObject child = EnsureChild(visual, name);
            child.layer = visual.layer;
            child.transform.localPosition = Vector3.zero;
            SpriteRenderer renderer = EnsureComponent<SpriteRenderer>(child);
            renderer.sortingLayerName = GameLayers.Sorting.Player;
            renderer.sortingOrder = sortingOrder;
            renderer.sprite = null;
        }

        private static VfxSpawner EnsureSpawner(GameObject root, string vfxName, IReadOnlyDictionary<string, SpriteFlipbook> vfx)
        {
            GameObject child = EnsureChild(root, $"Vfx_{vfxName}");
            var spawner = EnsureComponent<VfxSpawner>(child);
            if (!vfx.TryGetValue(vfxName, out SpriteFlipbook prefab))
            {
                Debug.LogWarning($"[SecretMission] Thiếu VFX {vfxName} — spawner để trống.");
            }
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return spawner;
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        /// <summary>Mở prefab có sẵn (giữ GUID) hoặc tạo mới, cho <paramref name="edit"/> sửa rồi lưu.</summary>
        private static void EditPrefab(string path, string rootName, Action<GameObject> edit)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(rootName);
            try
            {
                edit(root);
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
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static GameObject EnsureChild(GameObject parent, string name)
        {
            Transform existing = parent.transform.Find(name);
            if (existing != null)
            {
                return existing.gameObject;
            }
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        private static void SetObjectArray(SerializedProperty property, UnityEngine.Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void SetFloatArray(SerializedProperty property, float[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).floatValue = values[i];
            }
        }

        private static Vector2 ToVector(float[] pair) =>
            pair != null && pair.Length >= 2 ? new Vector2(pair[0], pair[1]) : Vector2.zero;

        // ───────────────────────────── Manifest ─────────────────────────────
        // DTO cho JsonUtility: tên field phải trùng key JSON do player_redesign_gameplay.py ghi ra.
#pragma warning disable 0649
        [Serializable]
        private sealed class ArtManifest
        {
            public int pixelsPerUnit;
            public ArtAnimation[] animations;
            public ArtVfx[] vfx;
            public ArtGama gama;
            public ArtKuji kuji;
        }

        [Serializable]
        private sealed class ArtAnimation
        {
            public string name;
            public string clip;
            public string sheet;
            public bool loop;
            public int[] durationsMs;
            public string fxFront;
            public string fxBack;
            public ArtEvent[] events;
        }

        [Serializable]
        private sealed class ArtEvent
        {
            public int frame;
            public string fn;
            public int intArg;
        }

        [Serializable]
        private sealed class ArtVfx
        {
            public string name;
            public string sheet;
            public int[] durationsMs;
            public float startAlpha = 1f;
            public bool fadeOut;
        }

        [Serializable]
        private sealed class ArtKey
        {
            public int ms;
            public float x;
            public float y;
        }

        [Serializable]
        private sealed class ArtGama
        {
            public float[] summonOffset;
            public int durationMs;
            public int impactMs;
            public ArtGamaLayer[] layers;
        }

        [Serializable]
        private sealed class ArtGamaLayer
        {
            public string name;
            public string sheet;
            public int startMs;
            public int[] durationsMs;
            public int sortingOrder;
            public ArtKey[] motion;
        }

        [Serializable]
        private sealed class ArtKuji
        {
            public float[] originOffset;
            public float[] travel;
            public int lifetimeMs;
            public int fadeInMs;
            public int fadeOutStartMs;
            public int releaseMs;
            public ArtKujiCut[] cuts;
            public ArtKey[] recoilKeys;
        }

        [Serializable]
        private sealed class ArtKujiCut
        {
            public string name;
            public string sprite;
            public float[] offset;
        }
#pragma warning restore 0649
    }
}

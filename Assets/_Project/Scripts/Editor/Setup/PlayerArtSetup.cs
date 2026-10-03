using System;
using System.Linq;
using SecretMission.Core;
using SecretMission.Gameplay.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecretMission.Editor.Setup
{
    /// <summary>
    /// Công cụ Phase 5.1 (CLAUDE.md – Roadmap): từ sprite sheet <c>Art/Characters/Player/Player_Ninja_*.png</c>
    /// sinh Animation Clip, <c>Player_AC.controller</c> (không transition — FSM điều khiển) và <c>Player.prefab</c>.
    /// Chạy qua menu: SecretMission ▸ Setup ▸ Build Player Animations (5.1).
    /// Idempotent: chạy lại sau khi artist vẽ lại sheet sẽ cập nhật clip tại chỗ (giữ GUID, không mất tham chiếu).
    /// </summary>
    public static class PlayerArtSetup
    {
        private const string MenuPath = "SecretMission/Setup/Build Player Animations (5.1)";

        private const string ProjectRoot = "Assets/_Project";
        private const string SpriteFolder = ProjectRoot + "/Art/Characters/Player";
        private const string SpritePrefix = "Player_Ninja_";
        private const string AnimationFolder = ProjectRoot + "/Animations/Player";
        private const string ControllerPath = AnimationFolder + "/Player_AC.controller";
        private const string PrefabFolder = ProjectRoot + "/Prefabs/Player";
        internal const string PrefabPath = PrefabFolder + "/Player.prefab";

        private const string VisualChildName = "Visual";
        private const string PlayerTag = "Player";

        // Kích thước thân theo sheet 48×48, nhân vật cao ~28 px, PPU 16 (CLAUDE.md mục 5.4).
        private static readonly Vector2 BodySize = new Vector2(12f, 28f) / Phase0ProjectSetup.AssetsPixelsPerUnit;

        /// <summary>FPS & loop của từng clip — khớp ANIMATIONS trong Tools/ArtGen/player_ninja.py.</summary>
        private static readonly (PlayerAnimation Animation, int Fps, bool Loop)[] ClipSpecs =
        {
            (PlayerAnimation.Idle, 6, true),
            (PlayerAnimation.Run, 12, true),
            (PlayerAnimation.Jump, 10, false),
            (PlayerAnimation.DoubleJump, 16, false),
            (PlayerAnimation.Fall, 8, true),
            (PlayerAnimation.Dash, 16, false),
            (PlayerAnimation.Attack1, 14, false),
            (PlayerAnimation.Attack2, 14, false),
            (PlayerAnimation.Attack3, 12, false),
            (PlayerAnimation.Hurt, 10, false),
            (PlayerAnimation.Death, 8, false),
        };

        [MenuItem(MenuPath, priority = 10)]
        private static void RunAll()
        {
            Phase0ProjectSetup.EnsureFolder(AnimationFolder);
            Phase0ProjectSetup.EnsureFolder(PrefabFolder);

            AnimatorController controller = BuildController();
            if (controller == null)
            {
                return;
            }

            BuildPrefab(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[SecretMission] ✔ Phase 5.1: Animation Clip + Player_AC + Player.prefab sẵn sàng.");
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateRunAll() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────────────────────────── Animation ─────────────────────────────

        private static AnimatorController BuildController()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            for (int i = 0; i < ClipSpecs.Length; i++)
            {
                (PlayerAnimation animation, int fps, bool loop) = ClipSpecs[i];
                AnimationClip clip = BuildClip(animation, fps, loop);
                if (clip == null)
                {
                    Debug.LogError($"[SecretMission] Thiếu sprite sheet cho {animation} — dừng lại.");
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

        private static AnimationClip BuildClip(PlayerAnimation animation, int fps, bool loop)
        {
            string sheetPath = $"{SpriteFolder}/{SpritePrefix}{animation}.png";
            Sprite[] frames = LoadFrames(sheetPath);
            if (frames.Length == 0)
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

            clip.frameRate = fps;

            // Thêm 1 key lặp lại frame cuối ở thời điểm n/fps để frame cuối được hiển thị đủ 1 nhịp
            // (nếu không, độ dài clip = (n-1)/fps và frame cuối bị "nuốt" khi loop).
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = (float)i / fps, value = frames[i] };
            }
            keys[frames.Length] = new ObjectReferenceKeyframe { time = (float)frames.Length / fps, value = frames[^1] };

            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }

            Debug.Log($"[SecretMission] ✔ {clipPath}: {frames.Length} frame @ {fps} fps{(loop ? ", loop" : string.Empty)}");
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

        private static void BuildPrefab(AnimatorController controller)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                // Prefab đã có (có thể đã được chỉnh tay) — chỉ gán lại controller, không dựng lại từ đầu.
                GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                Animator existingAnimator = contents.GetComponentInChildren<Animator>();
                if (existingAnimator != null)
                {
                    existingAnimator.runtimeAnimatorController = controller;
                }
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                PrefabUtility.UnloadPrefabContents(contents);
                Debug.Log($"[SecretMission] Prefab đã tồn tại, chỉ cập nhật Animator Controller: {PrefabPath}");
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

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log($"[SecretMission] ✔ Tạo prefab: {PrefabPath}");
        }
    }
}

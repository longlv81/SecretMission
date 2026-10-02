using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecretMission.Editor.Art
{
    /// <summary>
    /// Dựng AnimationClip + Animator Controller cho Ninja tóc trắng từ các frame PNG do
    /// <c>Tools/ArtGen/ninja_sprites.py</c> sinh ra. Timing &amp; Animation Event đọc từ
    /// <c>Player_Ninja_Animations.json</c> (không hard-code trong tool).
    /// Chạy qua menu: SecretMission ▸ Art ▸ Build Player Animations.
    /// Idempotent: chạy lại sẽ cập nhật clip/controller có sẵn, không tạo trùng.
    /// </summary>
    public static class PlayerAnimationBuilder
    {
        private const string MenuPath = "SecretMission/Art/Build Player Animations";
        private const string ArtFolder = "Assets/_Project/Art/Characters/Player";
        private const string ManifestPath = ArtFolder + "/Player_Ninja_Animations.json";
        private const string AnimationFolder = "Assets/_Project/Animations/Player";
        private const string ControllerPath = AnimationFolder + "/Player_AC.controller";
        private const string DefaultStateName = "Idle";
        private const float ClipFrameRate = 60f;
        private const float MillisecondsPerSecond = 1000f;

        // ───────────────────────────── Manifest (khớp JSON) ─────────────────────────────

        [Serializable]
        private sealed class Manifest
        {
            public int pixelsPerUnit;
            public AnimationEntry[] animations;
        }

        [Serializable]
        private sealed class AnimationEntry
        {
            public string name;
            public string clip;
            public bool loop;
            public string[] frames;
            public int[] durationsMs;
            public EventEntry[] events;
        }

        [Serializable]
        private sealed class EventEntry
        {
            public int frame;
            public string fn;
            public int intArg;
        }

        // ───────────────────────────── Menu ─────────────────────────────

        [MenuItem(MenuPath, priority = 20)]
        private static void Build()
        {
            if (!File.Exists(ManifestPath))
            {
                Debug.LogError($"[SecretMission] Không thấy {ManifestPath}. Chạy python3 Tools/ArtGen/ninja_sprites.py trước.");
                return;
            }

            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            var clips = new List<(string StateName, AnimationClip Clip)>();

            foreach (AnimationEntry entry in manifest.animations)
            {
                Sprite[] sprites = LoadFrames(entry, manifest.pixelsPerUnit);
                if (sprites == null)
                {
                    continue;
                }
                clips.Add((entry.name, BuildClip(entry, sprites)));
            }

            BuildController(clips);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SecretMission] ✔ Player animations: {clips.Count} clip → {ControllerPath}");
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool ValidateBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────────────────────────── Steps ─────────────────────────────

        /// <summary>
        /// Ép chuẩn pixel art cho từng frame (phòng khi .meta đã có sẵn nên PixelArtTextureImporter
        /// không áp ở lần import đầu) rồi load Sprite.
        /// </summary>
        private static Sprite[] LoadFrames(AnimationEntry entry, int pixelsPerUnit)
        {
            var sprites = new Sprite[entry.frames.Length];
            for (int i = 0; i < entry.frames.Length; i++)
            {
                string path = $"{ArtFolder}/{entry.frames[i]}";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogError($"[SecretMission] Thiếu frame {path} – bỏ qua animation {entry.name}.");
                    return null;
                }

                if (EnforcePixelArtSettings(importer, pixelsPerUnit))
                {
                    importer.SaveAndReimport();
                }
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return sprites;
        }

        /// <returns>true nếu có thay đổi cần reimport.</returns>
        private static bool EnforcePixelArtSettings(TextureImporter importer, int pixelsPerUnit)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            bool isCorrect = importer.textureType == TextureImporterType.Sprite
                && importer.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)
                && importer.filterMode == FilterMode.Point
                && importer.textureCompression == TextureImporterCompression.Uncompressed
                && !importer.mipmapEnabled
                && settings.spriteAlignment == (int)SpriteAlignment.BottomCenter;
            if (isCorrect)
            {
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            return true;
        }

        private static AnimationClip BuildClip(AnimationEntry entry, Sprite[] sprites)
        {
            string clipPath = $"{AnimationFolder}/{entry.clip}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            clip.frameRate = ClipFrameRate;

            // Mỗi frame giữ đúng durationsMs của nó; thêm key cuối lặp lại sprite cuối để frame cuối
            // cũng có độ dài thật (nếu không clip sẽ kết thúc ngay khi frame cuối vừa hiện).
            var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
            var frameStartTimes = new float[sprites.Length];
            float time = 0f;
            for (int i = 0; i < sprites.Length; i++)
            {
                frameStartTimes[i] = time;
                keys[i] = new ObjectReferenceKeyframe { time = time, value = sprites[i] };
                time += entry.durationsMs[i] / MillisecondsPerSecond;
            }
            keys[sprites.Length] = new ObjectReferenceKeyframe { time = time, value = sprites[sprites.Length - 1] };

            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var events = new AnimationEvent[entry.events?.Length ?? 0];
            for (int i = 0; i < events.Length; i++)
            {
                EventEntry e = entry.events[i];
                events[i] = new AnimationEvent
                {
                    time = frameStartTimes[Mathf.Clamp(e.frame, 0, sprites.Length - 1)],
                    functionName = e.fn,
                    intParameter = e.intArg,
                };
            }
            AnimationUtility.SetAnimationEvents(clip, events);

            AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = entry.loop;
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// Controller chỉ chứa state, KHÔNG có transition (CLAUDE.md 3.3): FSM trong code gọi
        /// Animator.Play(stateHash) — tên state = tên animation ("Idle", "Attack1"...).
        /// </summary>
        private static void BuildController(List<(string StateName, AnimationClip Clip)> clips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            foreach ((string stateName, AnimationClip clip) in clips)
            {
                AnimatorState state = FindState(stateMachine, stateName) ?? stateMachine.AddState(stateName);
                state.motion = clip;
                state.writeDefaultValues = false;
                if (stateName == DefaultStateName)
                {
                    stateMachine.defaultState = state;
                }
            }
            EditorUtility.SetDirty(controller);
        }

        private static AnimatorState FindState(AnimatorStateMachine stateMachine, string stateName)
        {
            foreach (ChildAnimatorState child in stateMachine.states)
            {
                if (child.state.name == stateName)
                {
                    return child.state;
                }
            }
            return null;
        }
    }
}

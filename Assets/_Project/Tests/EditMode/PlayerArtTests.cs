using System;
using System.Linq;
using NUnit.Framework;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Player;
using SecretMission.Gameplay.Vfx;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// Art redesign của Ninja: mỗi <see cref="PlayerAnimation"/> có mục trong <c>Player_Ninja_Redesign_Gameplay.json</c>,
    /// sheet đã cắt đúng số frame, state trong Player_AC; prefab VFX + nhẫn thuật được nối vào Player.
    /// Fail → <c>python3 Tools/ArtGen/player_redesign_gameplay.py</c> rồi menu SecretMission ▸ Setup ▸ Build Player Animations (5.1).
    /// </summary>
    public sealed class PlayerArtTests
    {
        private const string SpriteFolder = "Assets/_Project/Art/Characters/Player";
        private const string ManifestPath = SpriteFolder + "/Player_Ninja_Redesign_Gameplay.json";
        private const string ControllerPath = "Assets/_Project/Animations/Player/Player_AC.controller";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string GamaPrefabPath = "Assets/_Project/Prefabs/VFX/Jutsu_Gama.prefab";
        private const string KujiPrefabPath = "Assets/_Project/Prefabs/VFX/Jutsu_Kuji.prefab";

        private static PlayerAnimation[] AllAnimations => (PlayerAnimation[])Enum.GetValues(typeof(PlayerAnimation));

        private static ManifestDto LoadManifest()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            Assert.IsNotNull(json, $"Thiếu {ManifestPath} — chạy python3 Tools/ArtGen/player_redesign_gameplay.py");
            return JsonUtility.FromJson<ManifestDto>(json.text);
        }

        private static int FrameCount(string relativeSheet) =>
            AssetDatabase.LoadAllAssetsAtPath($"{SpriteFolder}/{relativeSheet}").OfType<Sprite>().Count();

        [TestCaseSource(nameof(AllAnimations))]
        public void Manifest_SheetMatchesTimingForEveryAnimation(PlayerAnimation animation)
        {
            AnimationDto spec = LoadManifest().animations.FirstOrDefault(a => a.name == animation.ToString());
            Assert.IsNotNull(spec, $"Manifest không có {animation}");

            int frameCount = FrameCount(spec.sheet);
            Assert.Greater(frameCount, 0, $"Thiếu sheet hoặc sheet chưa cắt frame: {spec.sheet}");
            Assert.AreEqual(frameCount, spec.durationsMs.Length, $"Số frame của {spec.sheet} lệch với manifest");

            foreach (string fx in new[] { spec.fxFront, spec.fxBack }.Where(fx => !string.IsNullOrEmpty(fx)))
            {
                Assert.AreEqual(frameCount, FrameCount(fx), $"FX {fx} phải khớp 1–1 frame với thân");
            }
        }

        [Test]
        public void Manifest_AttacksHaveHitboxEvents()
        {
            ManifestDto manifest = LoadManifest();
            foreach (string attack in new[] { "Attack1", "Attack2", "Attack3" })
            {
                AnimationDto spec = manifest.animations.First(a => a.name == attack);
                Assert.IsTrue(spec.events.Any(e => e.fn == "HitboxOpen"), $"{attack} thiếu HitboxOpen");
                Assert.IsTrue(spec.events.Any(e => e.fn == "HitboxClose"), $"{attack} thiếu HitboxClose");
            }
            foreach (string cast in new[] { "GamaCast", "KujiSlash" })
            {
                AnimationDto spec = manifest.animations.First(a => a.name == cast);
                Assert.IsTrue(spec.events.Any(e => e.fn == "NinjutsuRelease"), $"{cast} thiếu NinjutsuRelease");
            }
        }

        [Test]
        public void Controller_HasStateWithClipForEveryAnimation()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.IsNotNull(controller, $"Chưa có {ControllerPath}");

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            foreach (PlayerAnimation animation in AllAnimations)
            {
                string stateName = PlayerAnimator.GetStateName(animation);
                AnimatorState state = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);

                Assert.IsNotNull(state, $"Thiếu state {stateName}");
                Assert.IsNotNull(state.motion, $"State {stateName} chưa gán clip");
            }

            Assert.AreEqual(PlayerAnimator.GetStateName(PlayerAnimation.Idle), stateMachine.defaultState.name);
        }

        [Test]
        public void JutsuPrefabs_AreBuiltAndWiredToPlayer()
        {
            var gama = AssetDatabase.LoadAssetAtPath<GameObject>(GamaPrefabPath);
            var kuji = AssetDatabase.LoadAssetAtPath<GameObject>(KujiPrefabPath);
            Assert.IsNotNull(gama, $"Chưa có {GamaPrefabPath} — chạy Build Player Animations (5.1)");
            Assert.IsNotNull(kuji, $"Chưa có {KujiPrefabPath} — chạy Build Player Animations (5.1)");
            Assert.IsTrue(gama.TryGetComponent(out SpriteSequence _));
            Assert.IsTrue(kuji.TryGetComponent(out KujiCutWave _));

            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(player);
            Assert.IsTrue(player.TryGetComponent(out PlayerController controller));
            var serialized = new SerializedObject(controller);
            foreach (string field in new[] { "_gamaEffectPrefab", "_kujiEffectPrefab", "_landingSmokeSpawner",
                         "_dashSmokeSpawner", "_dashSilhouetteSpawner" })
            {
                Assert.IsNotNull(serialized.FindProperty(field).objectReferenceValue, $"PlayerController.{field} chưa gán");
            }
        }

#pragma warning disable 0649
        [Serializable]
        private sealed class ManifestDto
        {
            public AnimationDto[] animations;
        }

        [Serializable]
        private sealed class AnimationDto
        {
            public string name;
            public string sheet;
            public string fxFront;
            public string fxBack;
            public int[] durationsMs;
            public EventDto[] events;
        }

        [Serializable]
        private sealed class EventDto
        {
            public string fn;
        }
#pragma warning restore 0649
    }
}

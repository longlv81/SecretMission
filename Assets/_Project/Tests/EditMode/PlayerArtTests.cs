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
    /// Đảm bảo mỗi <see cref="PlayerAnimation"/> có sprite sheet và state tương ứng trong Player_AC.
    /// Fail → chạy lại menu SecretMission ▸ Setup ▸ Build Player Animations (5.1).
    /// </summary>
    public sealed class PlayerArtTests
    {
        private const string SpriteFolder = "Assets/_Project/Art/Characters/Player";
        private const string ManifestPath = SpriteFolder + "/Player_Ninja_Animations.json";
        private const string ControllerPath = "Assets/_Project/Animations/Player/Player_AC.controller";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string SlashSheetPath = "Assets/_Project/Art/VFX/VFX_SenkoSlash.png";
        private const string SlashPrefabPath = "Assets/_Project/Prefabs/VFX/VFX_SenkoSlash.prefab";

        private static PlayerAnimation[] AllAnimations => (PlayerAnimation[])Enum.GetValues(typeof(PlayerAnimation));

        [TestCaseSource(nameof(AllAnimations))]
        public void SpriteSheet_ExistsWithFrames(PlayerAnimation animation)
        {
            string path = $"{SpriteFolder}/Player_Ninja_{animation}.png";
            int frameCount = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();

            Assert.Greater(frameCount, 0, $"Thiếu sheet hoặc sheet chưa cắt frame: {path}");
        }

        [TestCaseSource(nameof(AllAnimations))]
        public void Manifest_HasTimingForEverySheetFrame(PlayerAnimation animation)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            Assert.IsNotNull(json, $"Thiếu {ManifestPath} — chạy python3 Tools/ArtGen/ninja_sprites.py");

            ManifestDto manifest = JsonUtility.FromJson<ManifestDto>(json.text);
            ManifestAnimationDto spec = manifest.animations.FirstOrDefault(a => a.name == animation.ToString());
            Assert.IsNotNull(spec, $"Manifest không có {animation}");

            string path = $"{SpriteFolder}/Player_Ninja_{animation}.png";
            int frameCount = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
            Assert.AreEqual(frameCount, spec.durationsMs.Length, $"Số frame của {path} lệch với manifest");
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
        public void SenkoSlash_SheetMatchesManifestAndHostTiming()
        {
            ManifestDto manifest = JsonUtility.FromJson<ManifestDto>(
                AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath).text);
            VfxDto vfx = manifest.vfx?.FirstOrDefault(v => v.name == "SenkoSlash");
            Assert.IsNotNull(vfx, "Manifest thiếu vfx SenkoSlash — chạy python3 Tools/ArtGen/ninja_sprites.py");

            int frameCount = AssetDatabase.LoadAllAssetsAtPath(SlashSheetPath).OfType<Sprite>().Count();
            Assert.AreEqual(vfx.durationsMs.Length, frameCount, $"Số frame của {SlashSheetPath} lệch với manifest");

            // Vệt chém chạy cùng nhịp với các frame tương ứng của nhân vật.
            ManifestAnimationDto host = manifest.animations.First(a => a.name == vfx.host);
            CollectionAssert.AreEqual(host.durationsMs.Skip(vfx.hostFrame).Take(vfx.durationsMs.Length), vfx.durationsMs);
        }

        [Test]
        public void SenkoSlash_PrefabIsWiredToPlayer()
        {
            var slash = AssetDatabase.LoadAssetAtPath<GameObject>(SlashPrefabPath);
            Assert.IsNotNull(slash, $"Chưa có {SlashPrefabPath} — chạy Build Player Animations (5.1)");
            Assert.IsTrue(slash.TryGetComponent(out SpriteFlipbook _));
            Assert.IsTrue(slash.TryGetComponent(out SlashBurstDamage _));

            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(player);
            Assert.IsTrue(player.TryGetComponent(out VfxSpawner spawner), "Player thiếu VfxSpawner");
            Assert.IsTrue(spawner.HasPrefab, "VfxSpawner của Player chưa gán prefab vệt chém");
        }

#pragma warning disable 0649
        [Serializable]
        private sealed class ManifestDto
        {
            public ManifestAnimationDto[] animations;
            public VfxDto[] vfx;
        }

        [Serializable]
        private sealed class VfxDto
        {
            public string name;
            public string host;
            public int hostFrame;
            public int[] durationsMs;
        }

        [Serializable]
        private sealed class ManifestAnimationDto
        {
            public string name;
            public int[] durationsMs;
        }
#pragma warning restore 0649
    }
}

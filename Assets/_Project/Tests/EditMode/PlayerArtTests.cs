using System;
using System.Linq;
using NUnit.Framework;
using SecretMission.Gameplay.Player;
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

#pragma warning disable 0649
        [Serializable]
        private sealed class ManifestDto
        {
            public ManifestAnimationDto[] animations;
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

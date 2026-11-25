using System;
using System.Linq;
using NUnit.Framework;
using SecretMission.Gameplay.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Ashigaru và biến thể tinh nhuệ Kumigashira dùng chung bố cục clip/state, nên chạy cùng bộ kiểm tra.</summary>
    public sealed class AshigaruArtTests
    {
        private static string ArtRoot(string enemy) => $"Assets/_Project/Art/Characters/Enemies/Yari/{enemy}/";
        // Đòn chính mỗi loại có tên art riêng; state chung vẫn là Attack.
        private static string AttackArtName(string enemy) => enemy == "Kumigashira" ? "Sandanzuki" : "Thrust";
        private static string AnimationRoot(string enemy) => $"Assets/_Project/Animations/Enemies/Yari/{enemy}/";

        // Kumigashira có Sandanzuki dài hơn Thrust (3 nhát đâm + hất giáo) nên nhiều frame hơn.
        [TestCase("Ashigaru", 50)]
        [TestCase("Kumigashira", 56)]
        public void ImportedFramesAndClipTimings_MatchManifest(string enemy, int totalFrames)
        {
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(ArtRoot(enemy) + $"Enemy_{enemy}_Animations.json");
            Assert.IsNotNull(json);
            Manifest manifest = JsonUtility.FromJson<Manifest>(json.text);
            Assert.AreEqual(10, manifest.animations.Length);
            Assert.AreEqual(totalFrames, manifest.animations.Sum(a => a.durationsMs.Length));
            foreach (Spec spec in manifest.animations)
            {
                string sheet = ArtRoot(enemy) + spec.sheet;
                Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().ToArray();
                Assert.AreEqual(spec.durationsMs.Length, frames.Length, spec.name);
                foreach (Sprite frame in frames)
                {
                    Assert.AreEqual(new Vector2(320f, 192f), frame.rect.size);
                    Assert.AreEqual(new Vector2(160f, 0f), frame.pivot);
                    Assert.AreEqual(48f, frame.pixelsPerUnit);
                }

                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimationRoot(enemy) + enemy + "_" + spec.name + ".anim");
                Assert.IsNotNull(clip, spec.name);
                var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                Assert.AreEqual(frames.Length + 1, keys.Length);
                float time = 0f;
                for (int i = 0; i < frames.Length; i++)
                {
                    Assert.AreEqual(time, keys[i].time, 0.00001f);
                    Assert.IsNotNull(keys[i].value);
                    time += spec.durationsMs[i] / 1000f;
                }
                Assert.AreEqual(time, keys[^1].time, 0.00001f);
                Assert.AreEqual(spec.loop, AnimationUtility.GetAnimationClipSettings(clip).loopTime);
                AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
                Assert.AreEqual(spec.events.Length, events.Length);
                for (int i = 0; i < events.Length; i++)
                {
                    Assert.AreEqual(spec.events[i].fn, events[i].functionName);
                    Assert.AreEqual(spec.events[i].intArg, events[i].intParameter);
                    Assert.AreEqual(spec.durationsMs.Take(spec.events[i].frame).Sum() / 1000f, events[i].time, 0.00001f);
                }
            }
        }

        [TestCase("Ashigaru")]
        [TestCase("Kumigashira")]
        public void PrefabHasEveryAnimationAndEventReceiver(string enemy)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/Yari/Enemy_{enemy}.prefab");
            Assert.IsNotNull(prefab);
            var ai = prefab.GetComponent<EnemyController>();
            Assert.IsNotNull(ai);
            Assert.IsNotNull(ai.Data);
            Assert.AreEqual("EnemyData_" + enemy, ai.Data.name);
            var animator = prefab.GetComponentInChildren<Animator>();
            Assert.IsNotNull(animator);
            Assert.IsFalse(animator.applyRootMotion);
            Assert.IsNotNull(animator.GetComponent<EnemyAnimator>());
            Assert.IsNotNull(animator.GetComponent<EnemyAnimationEvents>());
            var controller = animator.runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(controller);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            Assert.AreEqual("Idle", states.defaultState.name);
            foreach (EnemyAnimation animation in Enum.GetValues(typeof(EnemyAnimation)))
            {
                AnimatorState state = states.states.Select(s => s.state).Single(s => s.name == animation.ToString());
                Assert.IsNotNull(state.motion);
                                string artName = animation == EnemyAnimation.Attack ? AttackArtName(enemy) : animation.ToString();
                Assert.AreEqual(enemy + "_" + artName, state.motion.name);
                Assert.IsEmpty(state.transitions);
            }
        }

#pragma warning disable 0649
        [Serializable] private sealed class Manifest { public Spec[] animations; }
        [Serializable] private sealed class Spec
        {
            public string name;
            public string sheet;
            public bool loop;
            public int[] durationsMs;
            public Event[] events;
        }
        [Serializable] private sealed class Event { public int frame; public string fn; public int intArg; }
#pragma warning restore 0649
    }
}

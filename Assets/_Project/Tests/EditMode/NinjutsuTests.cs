using System.Collections.Generic;
using NUnit.Framework;
using SecretMission.Data;
using SecretMission.Gameplay.Player;
using SecretMission.Gameplay.Vfx;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Nhẫn thuật (Phase 5.1 redesign): thanh Ki, thế kết ấn, so khớp chuỗi ấn, key chuyển động của lớp VFX.</summary>
    public sealed class NinjutsuTests
    {
        private static readonly AttackData AnyHit = new(10, 10f, false, 1f, 0f, Vector2.zero, Vector2.one);

        private static readonly NinjutsuData Gama = new("Gama",
            new[] { SealDirection.Down, SealDirection.Up, SealDirection.Down }, 1f / 2f, AnyHit);

        private static readonly NinjutsuData Kuji = new("Kuji",
            new[] { SealDirection.Up, SealDirection.Down, SealDirection.Left, SealDirection.Right }, 2f / 3f, AnyHit);

        // ───────────── KiGauge ─────────────

        [Test]
        public void Ki_Add_ClampsAtMax()
        {
            var ki = new KiGauge();
            ki.Configure(100f);

            Assert.AreEqual(60f, ki.Add(60f), 0.001f);
            Assert.AreEqual(40f, ki.Add(60f), 0.001f);
            Assert.AreEqual(100f, ki.Current, 0.001f);
            Assert.AreEqual(0f, ki.Add(-5f), 0.001f);
        }

        [Test]
        public void Ki_TrySpend_FailsWithoutChangeWhenShort()
        {
            var ki = new KiGauge();
            ki.Configure(100f);
            ki.Add(50f);

            Assert.IsFalse(ki.TrySpend(66f));
            Assert.AreEqual(50f, ki.Current, 0.001f);
            Assert.IsTrue(ki.TrySpend(50f));
            Assert.AreEqual(0f, ki.Current, 0.001f);
        }

        [Test]
        public void Ki_Drain_NeverNegative_AndConfigureClamps()
        {
            var ki = new KiGauge();
            ki.Configure(100f);
            ki.Add(80f);
            ki.Configure(50f);
            Assert.AreEqual(50f, ki.Current, 0.001f);

            ki.Drain(70f);
            Assert.AreEqual(0f, ki.Current, 0.001f);
        }

        [Test]
        public void Ki_Fill_StartsStageFull()
        {
            var ki = new KiGauge();
            ki.Configure(120f);
            ki.Fill();
            Assert.AreEqual(120f, ki.Current, 0.001f);
        }

        [Test]
        public void Ki_RatioCosts_GamaHalf_KujiTwoThirds()
        {
            var ki = new KiGauge();
            ki.Configure(90f);
            ki.Fill();

            Assert.AreEqual(45f, Gama.GetKiCost(ki.Max), 0.001f);
            Assert.AreEqual(60f, Kuji.GetKiCost(ki.Max), 0.001f);

            // Đầy: Kuji (2/3) → còn 1/3, không đủ Gama (1/2).
            Assert.IsTrue(ki.TrySpendRatio(Kuji.KiCostRatio));
            Assert.AreEqual(30f, ki.Current, 0.001f);
            Assert.IsFalse(ki.CanSpendRatio(Gama.KiCostRatio));

            // Đầy: Gama hai lần liền → cạn.
            ki.Fill();
            Assert.IsTrue(ki.TrySpendRatio(Gama.KiCostRatio));
            Assert.IsTrue(ki.TrySpendRatio(Gama.KiCostRatio));
            Assert.AreEqual(0f, ki.Current, 0.001f);
            Assert.IsFalse(ki.TrySpendRatio(Gama.KiCostRatio));
        }

        [Test]
        public void Ki_AddRatio_TenthPerHit()
        {
            var ki = new KiGauge();
            ki.Configure(100f);

            for (int i = 0; i < 5; i++)
            {
                ki.AddRatio(0.1f);
            }
            Assert.AreEqual(50f, ki.Current, 0.001f);
            Assert.IsTrue(ki.CanSpendRatio(Gama.KiCostRatio), "5 nhát trúng = đủ Gama");
            Assert.IsFalse(ki.CanSpendRatio(Kuji.KiCostRatio));
        }

        // ───────────── HandSealTracker ─────────────

        [Test]
        public void Seals_ResetSequence_KeepsStanceAndClearsEntered()
        {
            var tracker = new HandSealTracker();
            tracker.Begin();
            tracker.QueueSeal(SealDirection.Left);
            tracker.QueueSeal(SealDirection.Up);
            tracker.Tick(true);
            Assert.AreEqual(HandSealStep.SealCompleted, tracker.Tick(true));

            tracker.ResetSequence();

            Assert.AreEqual(HandSealPhase.Holding, tracker.Phase);
            Assert.IsTrue(tracker.IsActive, "Sai ấn vẫn giữ thế kết ấn");
            Assert.AreEqual(0, tracker.Entered.Count);
            Assert.AreEqual(0, tracker.QueuedCount);
            Assert.IsTrue(tracker.QueueSeal(SealDirection.Down), "Nhập lại từ đầu được ngay");
        }

        [Test]
        public void Seals_ResetSequence_IgnoredOutsideStance()
        {
            var tracker = new HandSealTracker();
            tracker.ResetSequence();
            Assert.AreEqual(HandSealPhase.None, tracker.Phase);

            tracker.Begin();
            tracker.Cancel();
            tracker.ResetSequence();
            Assert.AreEqual(HandSealPhase.Exiting, tracker.Phase, "Đang buông ấn thì không kéo lại về thế");
        }

        [Test]
        public void Seals_EnterThenHold_WhenNothingQueued()
        {
            var tracker = new HandSealTracker();
            Assert.IsTrue(tracker.Begin());
            Assert.IsFalse(tracker.Begin(), "Đang trong thế thì Begin bị bỏ qua");

            Assert.AreEqual(HandSealStep.None, tracker.Tick(isClipFinished: false));
            Assert.AreEqual(HandSealStep.PlayHold, tracker.Tick(isClipFinished: true));
            Assert.AreEqual(HandSealPhase.Holding, tracker.Phase);
        }

        [Test]
        public void Seals_QueuedDuringEnter_PlayInOrder()
        {
            var tracker = new HandSealTracker();
            tracker.Begin();
            tracker.QueueSeal(SealDirection.Down);
            tracker.QueueSeal(SealDirection.Up);

            Assert.AreEqual(HandSealStep.PlayGesture, tracker.Tick(true));
            Assert.AreEqual(SealDirection.Down, tracker.Current);
            Assert.AreEqual(HandSealStep.None, tracker.Tick(false));
            Assert.AreEqual(HandSealStep.SealCompleted, tracker.Tick(true));
            CollectionAssert.AreEqual(new[] { SealDirection.Down }, tracker.Entered);

            Assert.AreEqual(HandSealStep.PlayGesture, tracker.Tick(false));
            Assert.AreEqual(SealDirection.Up, tracker.Current);
            Assert.AreEqual(HandSealStep.SealCompleted, tracker.Tick(true));
            CollectionAssert.AreEqual(new[] { SealDirection.Down, SealDirection.Up }, tracker.Entered);
        }

        [Test]
        public void Seals_Cancel_DropsQueueAndExits()
        {
            var tracker = new HandSealTracker();
            tracker.Begin();
            tracker.QueueSeal(SealDirection.Left);
            tracker.Cancel();

            Assert.AreEqual(HandSealPhase.Exiting, tracker.Phase);
            Assert.AreEqual(0, tracker.QueuedCount);
            Assert.IsFalse(tracker.QueueSeal(SealDirection.Up), "Đang ra thế thì không nhận ấn");
            Assert.AreEqual(HandSealStep.Exited, tracker.Tick(true));
            Assert.IsFalse(tracker.IsActive);
        }

        [Test]
        public void Seals_QueueIsCapped()
        {
            var tracker = new HandSealTracker();
            tracker.Begin();
            for (int i = 0; i < HandSealTracker.MaxQueuedSeals; i++)
            {
                Assert.IsTrue(tracker.QueueSeal(SealDirection.Up));
            }
            Assert.IsFalse(tracker.QueueSeal(SealDirection.Up));
            Assert.IsFalse(tracker.QueueSeal(SealDirection.None));
        }

        // ───────────── SealResolver ─────────────

        [Test]
        public void Resolver_MatchesFullSequence()
        {
            var entered = new List<SealDirection> { SealDirection.Down, SealDirection.Up, SealDirection.Down };
            Assert.AreEqual(SealMatch.Matched, SealResolver.Resolve(entered, Gama, Kuji, out NinjutsuKind kind));
            Assert.AreEqual(NinjutsuKind.Gama, kind);

            entered = new List<SealDirection> { SealDirection.Up, SealDirection.Down, SealDirection.Left, SealDirection.Right };
            Assert.AreEqual(SealMatch.Matched, SealResolver.Resolve(entered, Gama, Kuji, out kind));
            Assert.AreEqual(NinjutsuKind.Kuji, kind);
        }

        [Test]
        public void Resolver_PrefixIsPending_WrongSealFails()
        {
            var entered = new List<SealDirection> { SealDirection.Up, SealDirection.Down };
            Assert.AreEqual(SealMatch.Pending, SealResolver.Resolve(entered, Gama, Kuji, out NinjutsuKind kind));
            Assert.AreEqual(NinjutsuKind.None, kind);

            entered.Add(SealDirection.Up);
            Assert.AreEqual(SealMatch.Failed, SealResolver.Resolve(entered, Gama, Kuji, out _));

            Assert.AreEqual(SealMatch.Failed,
                SealResolver.Resolve(new List<SealDirection> { SealDirection.Left }, Gama, Kuji, out _));
        }

        [TestCase(0f, 1f, SealDirection.Up)]
        [TestCase(0f, -1f, SealDirection.Down)]
        [TestCase(-1f, 0.2f, SealDirection.Left)]
        [TestCase(0.8f, 0.3f, SealDirection.Right)]
        [TestCase(0.3f, 0.2f, SealDirection.None)]
        public void Resolver_FromAxis_UsesDominantAxis(float x, float y, SealDirection expected)
        {
            Assert.AreEqual(expected, SealResolver.FromAxis(new Vector2(x, y)));
        }

        [Test]
        public void Resolver_Format_UsesAsciiGlyphs()
        {
            Assert.AreEqual("v ^ <", SealResolver.Format(new[] { SealDirection.Down, SealDirection.Up, SealDirection.Left }));
            Assert.AreEqual(string.Empty, SealResolver.Format(new SealDirection[0]));
        }

        [Test]
        public void Resolver_FormatStance_MarksEmptyStance()
        {
            Assert.AreEqual(SealResolver.StanceMarker, SealResolver.FormatStance(new SealDirection[0]));
            Assert.AreEqual("^ >", SealResolver.FormatStance(new[] { SealDirection.Up, SealDirection.Right }));
        }

        // ───────────── SpriteSequenceLayer ─────────────

        [Test]
        public void SequenceLayer_Sample_InterpolatesAndClamps()
        {
            var keys = new[] { new Vector3(0.28f, 0f, 2.88f), new Vector3(0.53f, 0f, 0f) };

            Assert.AreEqual(2.88f, SpriteSequenceLayer.Sample(keys, 0f).y, 0.001f);
            Assert.AreEqual(1.44f, SpriteSequenceLayer.Sample(keys, 0.405f).y, 0.001f);
            Assert.AreEqual(0f, SpriteSequenceLayer.Sample(keys, 2f).y, 0.001f);
        }
    }
}

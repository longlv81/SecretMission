using NUnit.Framework;
using SecretMission.Gameplay.Vfx;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Tính frame của VFX flipbook (vd. khói tiếp đất, lớp cóc Gama) theo thời lượng riêng từng frame.</summary>
    public sealed class FlipbookTimelineTests
    {
        // Năm frame thời lượng khác nhau: 70·80·100·100·110 ms
        private static readonly float[] Durations = { 0.07f, 0.08f, 0.1f, 0.1f, 0.11f };

        [TestCase(0f, 0)]
        [TestCase(0.069f, 0)]
        [TestCase(0.071f, 1)]
        [TestCase(0.16f, 2)]
        [TestCase(0.3f, 3)]
        [TestCase(0.45f, 4)]
        public void FrameAt_FollowsPerFrameDurations(float elapsed, int expected)
        {
            Assert.AreEqual(expected, FlipbookTimeline.FrameAt(Durations, elapsed));
        }

        [Test]
        public void FrameAt_PastLastFrame_IsFinished()
        {
            Assert.AreEqual(FlipbookTimeline.Finished, FlipbookTimeline.FrameAt(Durations, 0.47f));
        }

        [Test]
        public void FrameAt_NoFrames_IsFinished()
        {
            Assert.AreEqual(FlipbookTimeline.Finished, FlipbookTimeline.FrameAt(new float[0], 0f));
            Assert.AreEqual(FlipbookTimeline.Finished, FlipbookTimeline.FrameAt(null, 0f));
        }

        [Test]
        public void FrameAt_SkipsZeroLengthFrames()
        {
            Assert.AreEqual(1, FlipbookTimeline.FrameAt(new[] { 0f, 0.1f }, 0f));
        }

        [Test]
        public void TotalDuration_SumsFrames()
        {
            Assert.AreEqual(0.46f, FlipbookTimeline.TotalDuration(Durations), 1e-5f);
        }
    }
}

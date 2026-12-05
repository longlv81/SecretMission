using NUnit.Framework;
using SecretMission.UI;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary><see cref="PixelCanvasScaler"/>: UI luôn phóng theo hệ số nguyên để chữ pixel sắc nét.</summary>
    public sealed class PixelCanvasScalerTests
    {
        private static readonly Vector2 Reference = new Vector2(480f, 270f);
        private static readonly Vector2 MinCanvas = new Vector2(448f, 252f);

        [TestCase(1920, 1080, 4)]
        [TestCase(2560, 1440, 5)]
        [TestCase(3840, 2160, 8)]
        [TestCase(1366, 768, 3)]   // 2.84 → 3, khung 455×256 vẫn đủ
        [TestCase(1600, 900, 3)]
        [TestCase(1567, 881, 3)]
        [TestCase(1800, 1013, 4)]  // 3.75 → 4, khung 450×253
        [TestCase(1280, 720, 2)]   // 2.67 → 3 thì khung 427×240 quá nhỏ → 2
        [TestCase(1920, 1200, 4)]
        [TestCase(2560, 1080, 4)]
        [TestCase(400, 200, 1)]
        public void IntegerScale_RoundsToNearestWholeFactorThatStillFits(int width, int height, int expected)
        {
            Assert.AreEqual(expected, PixelCanvasScaler.IntegerScale(width, height, Reference, MinCanvas));
        }

        [Test]
        public void IntegerScale_RespectsMinimum()
        {
            Assert.AreEqual(2, PixelCanvasScaler.IntegerScale(400, 200, Reference, MinCanvas, 2));
        }

        [Test]
        public void IntegerScale_InvalidReference_ReturnsMinimum()
        {
            Assert.AreEqual(1, PixelCanvasScaler.IntegerScale(1920, 1080, Vector2.zero, MinCanvas));
        }
    }
}

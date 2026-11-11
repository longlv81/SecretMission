using NUnit.Framework;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Vị trí treo / đứng sau khi leo phải khớp số pixel của art (Tools/ArtGen/ninja_sprites.py).</summary>
    public sealed class LedgeGeometryTests
    {
        private const float Tolerance = 1e-4f;
        private const float HalfWidth = 18f / LedgeGeometry.PixelsPerUnit;

        [Test]
        public void HangPosition_WallOnRight_PutsBodyLeftOfWallAndHandsAtLedgeTop()
        {
            Vector2 feet = LedgeGeometry.HangPosition(wallX: 10f, ledgeTopY: 5f, direction: 1, HalfWidth);

            Assert.AreEqual(10f - HalfWidth - LedgeGeometry.WallGap, feet.x, Tolerance);
            Assert.AreEqual(5f - 2f, feet.y, Tolerance, "Tay bám cao hơn chân 32 px = 2 unit.");
        }

        [Test]
        public void HangPosition_WallOnLeft_MirrorsAcrossWall()
        {
            Vector2 right = LedgeGeometry.HangPosition(10f, 5f, 1, HalfWidth);
            Vector2 left = LedgeGeometry.HangPosition(10f, 5f, -1, HalfWidth);

            Assert.AreEqual(10f - right.x, left.x - 10f, Tolerance);
            Assert.AreEqual(right.y, left.y, Tolerance);
        }

        [Test]
        public void ClimbPosition_StandsOnLedgeHalfTileInsideWall()
        {
            Vector2 right = LedgeGeometry.ClimbPosition(10f, 5f, 1);
            Vector2 left = LedgeGeometry.ClimbPosition(10f, 5f, -1);

            Assert.AreEqual(10.5f, right.x, Tolerance, "Frame cuối LedgeClimb: chân cách mặt tường 8 px.");
            Assert.AreEqual(9.5f, left.x, Tolerance);
            Assert.GreaterOrEqual(right.y, 5f, "Không được bắt đầu lún trong mặt đá.");
        }

        [Test]
        public void ClimbPosition_CollidersClearOfWallFace()
        {
            Vector2 feet = LedgeGeometry.ClimbPosition(10f, 5f, 1);

            Assert.Greater(feet.x - HalfWidth, 10f, "Collider đứng hẳn trên mặt mép, không thò ra ngoài mặt tường.");
        }

        [TestCase(5f, 5f, 0.1f, ExpectedResult = true)]
        [TestCase(5.1f, 5f, 0.1f, ExpectedResult = true)]
        [TestCase(4.85f, 5f, 0.1f, ExpectedResult = false)]
        [TestCase(5.3f, 5f, 0.1f, ExpectedResult = false)]
        public bool IsWithinGrabWindow_ChecksDistanceFromHands(float ledgeTopY, float handY, float window)
        {
            return LedgeGeometry.IsWithinGrabWindow(ledgeTopY, handY, window);
        }
    }
}

using NUnit.Framework;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Vị trí treo / đứng sau khi leo phải khớp số pixel của art redesign (LedgeHang / LedgeClimb, 43 PPU).</summary>
    public sealed class LedgeGeometryTests
    {
        private const float Tolerance = 1e-4f;
        /// <summary>Nửa bề ngang collider Player (0.9 u).</summary>
        private const float HalfWidth = 0.45f;

        [Test]
        public void HangPosition_WallOnRight_PutsBodyLeftOfWallAndHandsAtLedgeTop()
        {
            Vector2 feet = LedgeGeometry.HangPosition(wallX: 10f, ledgeTopY: 5f, direction: 1, HalfWidth);

            Assert.AreEqual(10f - HalfWidth - LedgeGeometry.WallGap, feet.x, Tolerance);
            Assert.AreEqual(5f - 125f / 43f, feet.y, Tolerance, "Tay bám cao hơn chân 125 px ở 43 PPU.");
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
        public void ClimbPosition_StandsOnLedgeJustPastWallFace()
        {
            Vector2 right = LedgeGeometry.ClimbPosition(10f, 5f, 1);
            Vector2 left = LedgeGeometry.ClimbPosition(10f, 5f, -1);

            Assert.AreEqual(10f + 54f / 43f, right.x, Tolerance, "Chân cách mặt tường 54 px.");
            Assert.AreEqual(10f - 54f / 43f, left.x, Tolerance);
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

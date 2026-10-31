using NUnit.Framework;
using SecretMission.Gameplay.Enemies;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    public sealed class VisionConeTests
    {
        private const float Range = 7f;
        private const float HalfAngle = 30f;

        private static readonly VisionCone Cone = new(Range, HalfAngle);
        private static readonly Vector2 Eye = new(2f, 1.8f);

        [Test]
        public void Contains_PointStraightAhead_InRange()
        {
            Assert.IsTrue(Cone.Contains(Eye, 1, Eye + new Vector2(5f, 0f)));
            Assert.IsTrue(Cone.Contains(Eye, -1, Eye + new Vector2(-5f, 0f)));
        }

        [Test]
        public void Contains_PointBehind_IsNotSeen()
        {
            Assert.IsFalse(Cone.Contains(Eye, 1, Eye + new Vector2(-2f, 0f)));
            Assert.IsFalse(Cone.Contains(Eye, -1, Eye + new Vector2(2f, 0f)));
        }

        [Test]
        public void Contains_PointBeyondRange_IsNotSeen()
        {
            Assert.IsFalse(Cone.Contains(Eye, 1, Eye + new Vector2(Range + 0.01f, 0f)));
        }

        [Test]
        public void Contains_RespectsHalfAngle()
        {
            Vector2 inside = RotatedAhead(HalfAngle - 1f, 4f);
            Vector2 outside = RotatedAhead(HalfAngle + 1f, 4f);
            Assert.IsTrue(Cone.Contains(Eye, 1, Eye + inside));
            Assert.IsFalse(Cone.Contains(Eye, 1, Eye + outside));
            // Nón đối xứng trên/dưới.
            Assert.IsTrue(Cone.Contains(Eye, 1, Eye + new Vector2(inside.x, -inside.y)));
            Assert.IsFalse(Cone.Contains(Eye, 1, Eye + new Vector2(outside.x, -outside.y)));
        }

        [Test]
        public void Contains_FullCircle_SeesBehind()
        {
            var circle = new VisionCone(Range, 180f);
            Assert.IsTrue(circle.Contains(Eye, 1, Eye + new Vector2(-3f, 0f)));
        }

        [Test]
        public void Contains_PointAtEye_IsSeen()
        {
            Assert.IsTrue(Cone.Contains(Eye, 1, Eye));
        }

        [Test]
        public void GetEdgeDirection_MirrorsWithFacing()
        {
            Vector2 right = Cone.GetEdgeDirection(1, 1);
            Vector2 left = Cone.GetEdgeDirection(-1, 1);
            Assert.AreEqual(1f, right.magnitude, 1e-5f);
            Assert.AreEqual(-right.x, left.x, 1e-5f);
            Assert.AreEqual(right.y, left.y, 1e-5f);
            Assert.AreEqual(HalfAngle, Vector2.Angle(Vector2.right, right), 1e-3f);
        }

        private static Vector2 RotatedAhead(float degrees, float distance)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * distance;
        }
    }
}

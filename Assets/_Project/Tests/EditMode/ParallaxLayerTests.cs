using NUnit.Framework;
using SecretMission.Gameplay.Level;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    public sealed class ParallaxLayerTests
    {
        private const float TileWidth = 30f;   // 480 px @ PPU 16
        private const float PixelSize = 1f / 16f;
        private const float Tolerance = 1e-4f;

        [Test]
        public void ComputePosition_CameraAtAnchor_LayerCentredOnCamera()
        {
            Vector2 anchor = new(2f, 1f);

            Vector2 position = ParallaxLayer.ComputePosition(anchor, anchor, 0.5f, 0.8f, 0f, TileWidth, 0f);

            Assert.AreEqual(anchor.x, position.x, Tolerance);
            Assert.AreEqual(anchor.y, position.y, Tolerance);
        }

        [Test]
        public void ComputePosition_FactorOne_FollowsCameraExactly()
        {
            Vector2 camera = new(7.25f, -3.5f);

            Vector2 position = ParallaxLayer.ComputePosition(Vector2.zero, camera, 1f, 1f, 0f, TileWidth, 0f);

            Assert.AreEqual(camera.x, position.x, Tolerance);
            Assert.AreEqual(camera.y, position.y, Tolerance);
        }

        [Test]
        public void ComputePosition_FactorHalf_MovesHalfAsFarAsCamera()
        {
            Vector2 position = ParallaxLayer.ComputePosition(Vector2.zero, new Vector2(10f, 4f), 0.5f, 0.25f, 0f,
                TileWidth, 0f);

            Assert.AreEqual(5f, position.x, Tolerance);
            Assert.AreEqual(1f, position.y, Tolerance);
        }

        [TestCase(100f)]
        [TestCase(-250f)]
        [TestCase(1234.5f)]
        public void ComputePosition_FarFromAnchor_WrapsToStayWithinHalfTileOfCamera(float cameraX)
        {
            Vector2 position = ParallaxLayer.ComputePosition(Vector2.zero, new Vector2(cameraX, 0f), 0.3f, 1f, 0f,
                TileWidth, 0f);

            Assert.LessOrEqual(Mathf.Abs(cameraX - position.x), TileWidth * 0.5f + Tolerance);

            // Dời đúng bội số chiều rộng sprite → hình hiển thị không đổi so với khi không wrap.
            float unwrapped = cameraX * 0.3f;
            float steps = (position.x - unwrapped) / TileWidth;
            Assert.AreEqual(Mathf.Round(steps), steps, Tolerance);
        }

        [Test]
        public void ComputePosition_SnapsToPixelGrid()
        {
            Vector2 position = ParallaxLayer.ComputePosition(Vector2.zero, new Vector2(1.03f, 0.51f), 1f, 1f, 0f,
                TileWidth, PixelSize);

            Assert.AreEqual(Mathf.Round(position.x / PixelSize), position.x / PixelSize, Tolerance);
            Assert.AreEqual(Mathf.Round(position.y / PixelSize), position.y / PixelSize, Tolerance);
        }
    }
}

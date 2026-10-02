using NUnit.Framework;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Tests.PlayMode
{
    /// <summary>
    /// Kiểm tra Layer Collision Matrix 2D lúc runtime đúng bảng CLAUDE.md mục 3.6.
    /// </summary>
    public sealed class CollisionMatrixTests
    {
        [TestCase(GameLayers.Player, GameLayers.Ground)]
        [TestCase(GameLayers.Player, GameLayers.OneWayPlatform)]
        [TestCase(GameLayers.Player, GameLayers.Trap)]
        [TestCase(GameLayers.Player, GameLayers.Interactable)]
        [TestCase(GameLayers.Player, GameLayers.EnemyHitbox)]
        [TestCase(GameLayers.Enemy, GameLayers.Ground)]
        [TestCase(GameLayers.Enemy, GameLayers.PlayerHitbox)]
        public void LayerPair_Collides(int layerA, int layerB)
        {
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(layerA, layerB));
        }

        [TestCase(GameLayers.Player, GameLayers.Enemy)]
        [TestCase(GameLayers.Enemy, GameLayers.Enemy)]
        [TestCase(GameLayers.Player, GameLayers.PlayerHitbox)]
        [TestCase(GameLayers.Enemy, GameLayers.EnemyHitbox)]
        [TestCase(GameLayers.PlayerHitbox, GameLayers.EnemyHitbox)]
        [TestCase(GameLayers.Enemy, GameLayers.Trap)]
        [TestCase(GameLayers.Ground, GameLayers.Trap)]
        public void LayerPair_IsIgnored(int layerA, int layerB)
        {
            Assert.IsTrue(Physics2D.GetIgnoreLayerCollision(layerA, layerB));
        }

        [Test]
        public void QueriesStartInColliders_IsDisabled()
        {
            Assert.IsFalse(Physics2D.queriesStartInColliders);
        }
    }
}

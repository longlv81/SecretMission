using NUnit.Framework;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// Đảm bảo hằng số trong <see cref="GameLayers"/> khớp với TagManager.
    /// Fail → chạy lại menu SecretMission ▸ Setup ▸ Setup Layers (0.5).
    /// </summary>
    public sealed class GameLayersTests
    {
        [TestCase(GameLayers.PlayerName, GameLayers.Player)]
        [TestCase(GameLayers.EnemyName, GameLayers.Enemy)]
        [TestCase(GameLayers.PlayerHitboxName, GameLayers.PlayerHitbox)]
        [TestCase(GameLayers.EnemyHitboxName, GameLayers.EnemyHitbox)]
        [TestCase(GameLayers.GroundName, GameLayers.Ground)]
        [TestCase(GameLayers.OneWayPlatformName, GameLayers.OneWayPlatform)]
        [TestCase(GameLayers.TrapName, GameLayers.Trap)]
        [TestCase(GameLayers.InteractableName, GameLayers.Interactable)]
        public void PhysicsLayer_NameMatchesIndex(string layerName, int expectedIndex)
        {
            Assert.AreEqual(expectedIndex, LayerMask.NameToLayer(layerName));
        }

        [Test]
        public void SortingLayers_AreOrderedBackToFront()
        {
            string[] expectedOrder =
            {
                GameLayers.Sorting.Background,
                GameLayers.Sorting.Midground,
                GameLayers.Sorting.Props,
                GameLayers.Sorting.Enemies,
                GameLayers.Sorting.Player,
                GameLayers.Sorting.Vfx,
                GameLayers.Sorting.Foreground,
                GameLayers.Sorting.UI,
            };

            int previousValue = int.MinValue;
            foreach (string sortingLayer in expectedOrder)
            {
                Assert.IsTrue(SortingLayer.IsValid(SortingLayer.NameToID(sortingLayer)),
                    $"Thiếu Sorting Layer '{sortingLayer}'.");
                int value = SortingLayer.GetLayerValueFromName(sortingLayer);
                Assert.Greater(value, previousValue, $"Sorting Layer '{sortingLayer}' sai thứ tự.");
                previousValue = value;
            }
        }

        [Test]
        public void GroundMask_ContainsGroundAndOneWayPlatform()
        {
            Assert.AreEqual(LayerMask.GetMask(GameLayers.GroundName, GameLayers.OneWayPlatformName), GameLayers.GroundMask);
        }

        [Test]
        public void PlayerMask_ContainsOnlyPlayer()
        {
            Assert.AreEqual(LayerMask.GetMask(GameLayers.PlayerName), GameLayers.PlayerMask);
        }
    }
}

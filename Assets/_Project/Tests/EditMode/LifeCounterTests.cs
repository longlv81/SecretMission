using NUnit.Framework;
using SecretMission.Gameplay.Level;

namespace SecretMission.Tests.EditMode
{
    /// <summary><see cref="LifeCounter"/>: số mạng mỗi lần vào màn (6.3).</summary>
    public sealed class LifeCounterTests
    {
        [Test]
        public void ThreeLives_RespawnTwice_ThenGameOver()
        {
            var lives = new LifeCounter(3);
            Assert.IsTrue(lives.LoseLife());
            Assert.IsTrue(lives.LoseLife());
            Assert.AreEqual(1, lives.Remaining);
            Assert.IsFalse(lives.LoseLife(), "Mất mạng cuối = Game Over.");
            Assert.IsTrue(lives.IsOut);
            Assert.IsFalse(lives.LoseLife(), "Không xuống dưới 0.");
            Assert.AreEqual(0, lives.Remaining);
        }

        [Test]
        public void ZeroMax_IsUnlimited()
        {
            var lives = new LifeCounter(0);
            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(lives.LoseLife());
            }
            Assert.IsTrue(lives.IsUnlimited);
            Assert.IsFalse(lives.IsOut);
        }

        [Test]
        public void NegativeMax_TreatedAsUnlimited()
        {
            Assert.IsTrue(new LifeCounter(-2).IsUnlimited);
        }

        [Test]
        public void Reset_RefillsLives()
        {
            var lives = new LifeCounter(2);
            lives.LoseLife();
            lives.LoseLife();
            lives.Reset();
            Assert.AreEqual(2, lives.Remaining);
            Assert.IsFalse(lives.IsOut);
        }
    }
}

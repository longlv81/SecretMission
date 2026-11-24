using System;
using System.Collections.Generic;
using NUnit.Framework;
using SecretMission.Data;
using SecretMission.Gameplay.Enemies;
using SecretMission.Gameplay.Enemies.Spawning;
using SecretMission.Gameplay.Level.WinConditions;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Phase 4.1–4.3: chọn điều kiện thắng + bộ đếm màn Purge.</summary>
    public sealed class LevelRulesTests
    {
        [Test]
        public void Factory_PicksConditionByLevelType()
        {
            Assert.IsInstanceOf<ReachExitCondition>(WinConditionFactory.Create(LevelType.Journey));
            Assert.IsInstanceOf<KillAllEnemiesCondition>(WinConditionFactory.Create(LevelType.Purge));
            Assert.Throws<ArgumentOutOfRangeException>(() => WinConditionFactory.Create((LevelType)99));
        }

        [Test]
        public void PurgeTally_ClearedOnlyWhenNoEnemyAndNoOpenSpawner()
        {
            var tally = new PurgeTally();
            Assert.IsTrue(tally.IsCleared, "Màn trống thì coi như sạch.");

            tally.AddEnemy();
            tally.AddEnemy();
            tally.OpenSpawner();
            tally.RemoveEnemy();
            tally.RemoveEnemy();
            Assert.IsFalse(tally.IsCleared, "Spawner chưa xong đợt cuối.");

            tally.CloseSpawner();
            Assert.IsTrue(tally.IsCleared);
            Assert.AreEqual(2, tally.Total);
            Assert.AreEqual(2, tally.Killed);
        }

        [Test]
        public void PurgeTally_InvalidReports_Throw()
        {
            var tally = new PurgeTally();
            Assert.Throws<InvalidOperationException>(() => tally.RemoveEnemy());
            Assert.Throws<InvalidOperationException>(() => tally.CloseSpawner());
        }

        [Test]
        public void KillAll_NoGateNoEnemies_CompletesImmediately()
        {
            var condition = new KillAllEnemiesCondition();
            int completed = 0;
            condition.Completed += () => completed++;

            condition.Initialize(new LevelContext(null, new List<EnemyController>(), new List<EnemySpawner>()));

            Assert.IsTrue(condition.IsCompleted);
            Assert.AreEqual(1, completed);
            condition.Dispose();
        }

        [Test]
        public void ReachExit_NoGate_NeverCompletes()
        {
            var condition = new ReachExitCondition();
            condition.Initialize(new LevelContext(null, null, null));

            Assert.IsFalse(condition.IsCompleted);
            condition.Dispose();
        }
    }
}

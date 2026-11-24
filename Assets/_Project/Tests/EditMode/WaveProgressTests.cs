using System;
using NUnit.Framework;
using SecretMission.Gameplay.Enemies.Spawning;

namespace SecretMission.Tests.EditMode
{
    public sealed class WaveProgressTests
    {
        [Test]
        public void BeforeStart_NothingCleared()
        {
            var progress = new WaveProgress(new[] { 2 });

            Assert.IsFalse(progress.HasStarted);
            Assert.IsFalse(progress.IsWaveCleared);
            Assert.IsFalse(progress.IsAllCleared);
        }

        [Test]
        public void Wave_ClearsOnlyWhenAllSpawnedAndKilled()
        {
            var progress = new WaveProgress(new[] { 2 });
            Assert.IsTrue(progress.StartNextWave());

            progress.NotifySpawned();
            progress.NotifyKilled();
            Assert.IsFalse(progress.IsWaveCleared, "Còn một con chưa sinh.");

            progress.NotifySpawned();
            Assert.IsFalse(progress.IsWaveCleared);

            progress.NotifyKilled();
            Assert.IsTrue(progress.IsWaveCleared);
            Assert.IsTrue(progress.IsAllCleared);
            Assert.AreEqual(2, progress.TotalKilled);
        }

        [Test]
        public void MultipleWaves_AdvanceInOrder()
        {
            var progress = new WaveProgress(new[] { 1, 3 });
            progress.StartNextWave();
            progress.NotifySpawned();
            progress.NotifyKilled();
            Assert.IsTrue(progress.IsWaveCleared);
            Assert.IsFalse(progress.IsAllCleared);

            Assert.IsTrue(progress.StartNextWave());
            Assert.AreEqual(1, progress.CurrentWave);
            Assert.AreEqual(3, progress.PendingSpawns);
            Assert.IsFalse(progress.HasNextWave);
        }

        [Test]
        public void SpawnFailed_StillLetsWaveFinish()
        {
            var progress = new WaveProgress(new[] { 2 });
            progress.StartNextWave();
            progress.NotifySpawnFailed();
            progress.NotifySpawned();
            progress.NotifyKilled();

            Assert.IsTrue(progress.IsAllCleared);
            Assert.AreEqual(1, progress.TotalKilled);
        }

        [Test]
        public void EmptyWave_ClearsImmediately()
        {
            var progress = new WaveProgress(new[] { 0 });
            progress.StartNextWave();

            Assert.IsTrue(progress.IsAllCleared);
        }

        [Test]
        public void NoWaves_IsClearedAndCannotStart()
        {
            var progress = new WaveProgress(Array.Empty<int>());

            Assert.IsFalse(progress.StartNextWave());
            Assert.IsTrue(progress.IsAllCleared);
        }

        [Test]
        public void InvalidReports_Throw()
        {
            var progress = new WaveProgress(new[] { 1 });
            progress.StartNextWave();

            Assert.Throws<InvalidOperationException>(() => progress.NotifyKilled());
            progress.NotifySpawned();
            Assert.Throws<InvalidOperationException>(() => progress.NotifySpawned());
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaveProgress(new[] { -1 }));
            Assert.Throws<ArgumentNullException>(() => new WaveProgress(null));
        }
    }
}

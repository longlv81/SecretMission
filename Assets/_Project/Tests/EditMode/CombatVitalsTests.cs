using NUnit.Framework;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    public sealed class CombatVitalsTests
    {
        private static readonly CombatStats EnemyStats = new CombatStats(60, 30f, 1.5f, 20f, 0f);
        private static readonly CombatStats PlayerStats = new CombatStats(
            CombatDefaults.PlayerBaseHealth, CombatDefaults.PlayerBasePoise, 0f, 0f, 0.5f);

        private static DamageInfo Hit(int damage, float poiseDamage, bool isHeavy = false) =>
            new DamageInfo(damage, poiseDamage, isHeavy, Vector2.right, 4f, null);

        [Test]
        public void PlayerBaseStats_MatchDesign()
        {
            Assert.AreEqual(100, CombatDefaults.PlayerBaseHealth);
            Assert.AreEqual(0f, CombatDefaults.PlayerBasePoise);
        }

        [Test]
        public void Configure_Refill_StartsAtFullHealth()
        {
            var vitals = new CombatVitals();
            vitals.Configure(EnemyStats, refill: true);

            Assert.AreEqual(60, vitals.CurrentHealth);
            Assert.AreEqual(30f, vitals.CurrentPoise);
            Assert.IsTrue(vitals.IsAlive);
        }

        [Test]
        public void TakeDamage_WithPoiseLeft_AbsorbsButStillLosesHealth()
        {
            var vitals = new CombatVitals();
            vitals.Configure(EnemyStats, refill: true);

            Assert.AreEqual(HitReaction.Absorbed, vitals.TakeDamage(Hit(10, 10f), isInvulnerable: false));
            Assert.AreEqual(50, vitals.CurrentHealth);
        }

        [Test]
        public void TakeDamage_DepletingPoise_StaggersOrKnocksDown()
        {
            var vitals = new CombatVitals();
            vitals.Configure(EnemyStats, refill: true);
            vitals.TakeDamage(Hit(5, 20f), false);

            Assert.AreEqual(HitReaction.Staggered, vitals.TakeDamage(Hit(5, 10f), false));

            vitals.TakeDamage(Hit(5, 20f), false);
            Assert.AreEqual(HitReaction.Knockdown, vitals.TakeDamage(Hit(5, 10f, isHeavy: true), false));
        }

        [Test]
        public void TakeDamage_PlayerZeroPoise_EveryHitInterrupts()
        {
            var vitals = new CombatVitals();
            vitals.Configure(PlayerStats, refill: true);

            Assert.AreEqual(HitReaction.Staggered, vitals.TakeDamage(Hit(20, 0f), false));
            Assert.AreEqual(80, vitals.CurrentHealth);
        }

        [Test]
        public void TakeDamage_AfterInterrupt_IgnoresHitsDuringRecovery()
        {
            var vitals = new CombatVitals();
            vitals.Configure(PlayerStats, refill: true);
            vitals.TakeDamage(Hit(20, 0f), false);

            Assert.AreEqual(HitReaction.Ignored, vitals.TakeDamage(Hit(20, 0f), false));

            vitals.Tick(0.6f);
            Assert.AreEqual(HitReaction.Staggered, vitals.TakeDamage(Hit(20, 0f), false));
            Assert.AreEqual(60, vitals.CurrentHealth);
        }

        [Test]
        public void TakeDamage_Invulnerable_Ignored()
        {
            var vitals = new CombatVitals();
            vitals.Configure(EnemyStats, refill: true);

            Assert.AreEqual(HitReaction.Ignored, vitals.TakeDamage(Hit(10, 10f), isInvulnerable: true));
            Assert.AreEqual(60, vitals.CurrentHealth);
        }

        [Test]
        public void TakeDamage_LethalHit_KillsOnceThenIgnores()
        {
            var vitals = new CombatVitals();
            vitals.Configure(EnemyStats, refill: true);

            Assert.AreEqual(HitReaction.Killed, vitals.TakeDamage(Hit(999, 0f), false));
            Assert.AreEqual(0, vitals.CurrentHealth);
            Assert.IsFalse(vitals.IsAlive);
            Assert.AreEqual(HitReaction.Ignored, vitals.TakeDamage(Hit(10, 0f), false));
        }

        [Test]
        public void Heal_ClampsToMaxAndNotWhenDead()
        {
            var vitals = new CombatVitals();
            vitals.Configure(EnemyStats, refill: true);
            vitals.TakeDamage(Hit(15, 0f), false);

            Assert.AreEqual(15, vitals.Heal(50));
            Assert.AreEqual(60, vitals.CurrentHealth);

            vitals.TakeDamage(Hit(999, 0f), false);
            Assert.AreEqual(0, vitals.Heal(10));
        }

        [Test]
        public void DamageInfo_FromAttack_FlipsKnockbackWithFacing()
        {
            var attack = new AttackData(10, 5f, false, 3f, 4f, Vector2.zero, Vector2.one);

            DamageInfo left = DamageInfo.FromAttack(attack, -1, null);

            Assert.AreEqual(5f, left.KnockbackForce, 1e-4f);
            Assert.AreEqual(-3f, left.KnockbackVelocity.x, 1e-4f);
            Assert.AreEqual(4f, left.KnockbackVelocity.y, 1e-4f);
        }
    }
}

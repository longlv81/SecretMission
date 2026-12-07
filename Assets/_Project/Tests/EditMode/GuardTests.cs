using NUnit.Framework;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Thế thủ Samurai (Phase 3.3): GuardModifier + nhánh đỡ đòn của CombatVitals.</summary>
    public sealed class GuardTests
    {
        private static readonly CombatStats SamuraiStats = new CombatStats(80, 30f, 1.5f, 20f, 0f);

        private static DamageInfo Hit(int damage, float poiseDamage, bool isHeavy = false) =>
            new DamageInfo(damage, poiseDamage, isHeavy, Vector2.right, 4f, null);

        private static CombatVitals CreateVitals()
        {
            var vitals = new CombatVitals();
            vitals.Configure(SamuraiStats, refill: true);
            return vitals;
        }

        [TestCase(0f, 1, 2f, true)]
        [TestCase(0f, 1, -2f, false)]
        [TestCase(0f, -1, -2f, true)]
        [TestCase(0f, -1, 2f, false)]
        [TestCase(5f, 1, 5f, true)]
        public void IsFrontal_ChecksSideOfFacing(float selfX, int facing, float sourceX, bool expected)
        {
            Assert.AreEqual(expected, GuardModifier.IsFrontal(selfX, facing, sourceX));
        }

        [Test]
        public void None_IsNotGuarding()
        {
            Assert.IsFalse(GuardModifier.None.IsGuarding);
            Assert.IsTrue(new GuardModifier(0f, 0.5f).IsGuarding);
        }

        [Test]
        public void Guarding_WithPoiseLeft_BlocksAllDamage()
        {
            CombatVitals vitals = CreateVitals();

            HitReaction reaction = vitals.TakeDamage(Hit(10, 20f), false, new GuardModifier(0f, 0.5f));

            Assert.AreEqual(HitReaction.Blocked, reaction);
            Assert.AreEqual(80, vitals.CurrentHealth);
            Assert.AreEqual(20f, vitals.CurrentPoise, 0.001f);
        }

        [Test]
        public void Guarding_DamageMultiplier_LetsPartThrough()
        {
            CombatVitals vitals = CreateVitals();

            vitals.TakeDamage(Hit(10, 0f), false, new GuardModifier(0.2f, 0.5f));

            Assert.AreEqual(78, vitals.CurrentHealth);
        }

        [Test]
        public void Guarding_PoiseBroken_AlwaysKnocksDown()
        {
            CombatVitals vitals = CreateVitals();
            var guard = new GuardModifier(0f, 1f);
            Assert.AreEqual(HitReaction.Blocked, vitals.TakeDamage(Hit(5, 20f), false, guard));

            // Đòn nhẹ nhưng làm vỡ thế thủ → vẫn ngã khuỵu (thưởng cho combo dồn).
            Assert.AreEqual(HitReaction.Knockdown, vitals.TakeDamage(Hit(5, 20f, isHeavy: false), false, guard));
        }

        [Test]
        public void Guarding_LethalLeak_StillKills()
        {
            CombatVitals vitals = CreateVitals();

            Assert.AreEqual(HitReaction.Killed, vitals.TakeDamage(Hit(1000, 0f), false, new GuardModifier(0.5f, 0.5f)));
        }

        [Test]
        public void NotGuarding_BehavesAsBefore()
        {
            CombatVitals vitals = CreateVitals();

            Assert.AreEqual(HitReaction.Absorbed, vitals.TakeDamage(Hit(10, 10f), false, GuardModifier.None));
            Assert.AreEqual(70, vitals.CurrentHealth);
        }

        [Test]
        public void Guarding_BreaksGuardHit_DealsFullDamageAndKnocksDown()
        {
            CombatVitals vitals = CreateVitals();
            var kuji = new DamageInfo(10, 5f, false, Vector2.right, 4f, null, breaksGuard: true);

            HitReaction reaction = vitals.TakeDamage(kuji, false, new GuardModifier(0f, 0.5f));

            Assert.AreEqual(HitReaction.Knockdown, reaction);
            Assert.AreEqual(70, vitals.CurrentHealth);
        }

        [Test]
        public void BreaksGuard_CopiedFromAttackData()
        {
            var attack = new AttackData(10, 5f, false, 1f, 0f, Vector2.zero, Vector2.one, breaksGuard: true);

            Assert.IsTrue(DamageInfo.FromAttack(attack, 1, null).BreaksGuard);
        }
    }
}

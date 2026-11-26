using NUnit.Framework;
using SecretMission.Gameplay.Enemies.Bosses;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Bão kiếm gió: chém gần + kiếm gió cùng nhát chỉ trừ máu một lần; nhát mới / lần ra chiêu mới có khóa riêng.</summary>
    public sealed class KagemushaTempestLedgerTests
    {
        [TestCase(301, 1)]
        [TestCase(302, 2)]
        [TestCase(303, 3)]
        [TestCase(300, 0)]
        [TestCase(304, 0)]
        [TestCase(203, 0)]
        public void StrikeFromAttackId_MapsTempestIdsOnly(int attackId, int expected)
        {
            Assert.AreEqual(expected, KagemushaTempestLedger.StrikeFromAttackId(attackId));
        }

        [Test]
        public void SameStrike_HitsOnlyOnce()
        {
            var ledger = new KagemushaTempestLedger();
            ledger.Begin();
            int cast = ledger.CastId;
            Assert.IsTrue(ledger.CanHit(cast, 1));
            ledger.MarkLanded(cast, 1);
            Assert.IsFalse(ledger.CanHit(cast, 1), "Kiếm gió của nhát 1 không trừ máu lần nữa sau khi lưỡi kiếm đã trúng.");
        }

        [Test]
        public void NextStrike_HasItsOwnKey()
        {
            var ledger = new KagemushaTempestLedger();
            ledger.Begin();
            int cast = ledger.CastId;
            ledger.MarkLanded(cast, 1);
            Assert.IsTrue(ledger.CanHit(cast, 2));
            Assert.IsTrue(ledger.CanHit(cast, 3));
        }

        [Test]
        public void NewCast_ResetsKeys_AndIgnoresOldWinds()
        {
            var ledger = new KagemushaTempestLedger();
            ledger.Begin();
            int oldCast = ledger.CastId;
            ledger.MarkLanded(oldCast, 2);
            ledger.Begin();
            Assert.IsTrue(ledger.CanHit(ledger.CastId, 2));
            Assert.IsFalse(ledger.CanHit(oldCast, 3), "Gió còn bay của lần ra chiêu trước không gây sát thương.");
        }

        [Test]
        public void InvalidStrike_NeverHits()
        {
            var ledger = new KagemushaTempestLedger();
            ledger.Begin();
            Assert.IsFalse(ledger.CanHit(ledger.CastId, 0));
            Assert.IsFalse(ledger.CanHit(ledger.CastId, 4));
        }
    }
}

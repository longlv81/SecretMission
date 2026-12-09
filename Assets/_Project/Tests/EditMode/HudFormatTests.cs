using NUnit.Framework;
using SecretMission.UI.Hud;

namespace SecretMission.Tests.EditMode
{
    /// <summary><see cref="HudFormat"/>: tỉ lệ thanh máu / thể lực, chữ tiền và ô đếm địch của HUD (6.1).</summary>
    public sealed class HudFormatTests
    {
        [TestCase(50, 100, 0.5f)]
        [TestCase(0, 100, 0f)]
        [TestCase(130, 100, 1f)]
        [TestCase(-5, 100, 0f)]
        [TestCase(10, 0, 0f)]
        public void Ratio_ClampsToUnitRange(int current, int max, float expected)
        {
            Assert.AreEqual(expected, HudFormat.Ratio(current, max), 1e-5f);
        }

        [TestCase(0, "0")]
        [TestCase(1250, "1250")]
        [TestCase(-3, "0")]
        [TestCase(250000, "99999")]
        public void Coins_ClampsToDisplayRange(int coins, string expected)
        {
            Assert.AreEqual(expected, HudFormat.Coins(coins));
        }

        [Test]
        public void Objective_ShowsRemainingOverTotal()
        {
            Assert.AreEqual("3 / 11", HudFormat.Objective(3, 11));
            Assert.AreEqual("0 / 11", HudFormat.Objective(-1, 11));
        }

        [Test]
        public void ShowsObjective_OnlyWhenStageHasCountableGoal()
        {
            Assert.IsTrue(HudFormat.ShowsObjective(11));
            Assert.IsFalse(HudFormat.ShowsObjective(0), "Journey raise (0, 0) → ẩn ô đếm địch.");
        }

        [TestCase(3, 3, "x3")]
        [TestCase(0, 3, "x0")]
        [TestCase(-1, 3, "x0")]
        [TestCase(2, 0, "")]
        public void Lives_HiddenWhenUnlimited(int remaining, int max, string expected)
        {
            Assert.AreEqual(expected, HudFormat.Lives(remaining, max));
        }

        [Test]
        public void BossBar_ShownOnlyDuringEncounter()
        {
            Assert.IsTrue(HudFormat.ShowsBossBar("KAGEMUSHA"));
            Assert.IsFalse(HudFormat.ShowsBossBar(string.Empty));
            Assert.IsFalse(HudFormat.ShowsBossBar(null));
        }

        [TestCase(1, "I")]
        [TestCase(2, "II")]
        [TestCase(3, "III")]
        [TestCase(0, "")]
        [TestCase(4, "")]
        public void BossPhase_UsesAsciiRomanNumerals(int phase, string expected)
        {
            Assert.AreEqual(expected, HudFormat.BossPhase(phase));
        }

        [Test]
        public void Approach_MovesAtSpeed_AndSnapsWhenSpeedIsZero()
        {
            Assert.AreEqual(0.75f, HudFormat.Approach(1f, 0f, 2.5f, 0.1f), 1e-5f);
            Assert.AreEqual(0f, HudFormat.Approach(0.05f, 0f, 2.5f, 0.1f), 1e-5f, "Không vượt quá đích.");
            Assert.AreEqual(0.3f, HudFormat.Approach(1f, 0.3f, 0f, 0.1f), 1e-5f);
        }

        [Test]
        public void SealGlyphs_ParsesArrows_StanceMarkerIsEmpty()
        {
            var glyphs = new char[4];
            Assert.AreEqual(3, HudFormat.SealGlyphs("v ^ <", glyphs));
            CollectionAssert.AreEqual(new[] { 'v', '^', '<' }, new[] { glyphs[0], glyphs[1], glyphs[2] });

            Assert.AreEqual(0, HudFormat.SealGlyphs("+", glyphs));
            Assert.IsTrue(HudFormat.ShowsSeals("+"), "Đang ở thế kết ấn: hiện ô trống");
            Assert.IsFalse(HudFormat.ShowsSeals(string.Empty));
            Assert.AreEqual(0, HudFormat.SealGlyphs(null, glyphs));
        }

        [Test]
        public void SealGlyphs_KeepsLatestWhenTooMany()
        {
            var glyphs = new char[2];
            Assert.AreEqual(2, HudFormat.SealGlyphs("^ v < >", glyphs));
            Assert.AreEqual('<', glyphs[0]);
            Assert.AreEqual('>', glyphs[1]);
        }
    }
}

using NUnit.Framework;
using SecretMission.UI.Menus;
using UnityEngine.InputSystem;

namespace SecretMission.Tests.EditMode
{
    /// <summary><see cref="RebindRules"/>: chọn binding để đổi trên màn Controls (6.5).</summary>
    public sealed class RebindRulesTests
    {
        [TestCase(";Keyboard&Mouse", RebindRules.KeyboardScheme, true)]
        [TestCase("Keyboard&Mouse;Gamepad", RebindRules.GamepadScheme, true)]
        [TestCase(";Gamepad", RebindRules.KeyboardScheme, false)]
        [TestCase("", RebindRules.GamepadScheme, false)]
        [TestCase(null, RebindRules.GamepadScheme, false)]
        [TestCase("Keyboard", RebindRules.KeyboardScheme, false)]
        public void HasGroup_MatchesWholeSchemeName(string groups, string scheme, bool expected)
        {
            Assert.AreEqual(expected, RebindRules.HasGroup(groups, scheme));
        }

        [Test]
        public void FindBindingIndex_SkipsCompositesAndOtherSchemes()
        {
            var bindings = new[]
            {
                new InputBinding { name = "2DVector", path = "2DVector", isComposite = true },
                new InputBinding { name = "up", path = "<Keyboard>/w", groups = ";Keyboard&Mouse", isPartOfComposite = true },
                new InputBinding { path = "<Gamepad>/buttonSouth", groups = ";Gamepad" },
                new InputBinding { path = "<Keyboard>/space", groups = ";Keyboard&Mouse" },
                new InputBinding { path = "<Keyboard>/j", groups = ";Keyboard&Mouse" },
            };
            Assert.AreEqual(3, RebindRules.FindBindingIndex(bindings, RebindRules.KeyboardScheme));
            Assert.AreEqual(2, RebindRules.FindBindingIndex(bindings, RebindRules.GamepadScheme));
        }

        [Test]
        public void FindBindingIndex_NotFound()
        {
            var bindings = new[] { new InputBinding { path = "<Gamepad>/start", groups = ";Gamepad" } };
            Assert.AreEqual(RebindRules.NotFound, RebindRules.FindBindingIndex(bindings, RebindRules.KeyboardScheme));
            Assert.AreEqual(RebindRules.NotFound, RebindRules.FindBindingIndex(null, RebindRules.KeyboardScheme));
        }
    }
}

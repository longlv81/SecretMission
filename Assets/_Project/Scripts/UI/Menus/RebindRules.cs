using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace SecretMission.UI.Menus
{
    /// <summary>Luật thuần của màn đổi phím (6.5): chọn binding nào của action để đổi theo từng bộ điều khiển.</summary>
    public static class RebindRules
    {
        public const string KeyboardScheme = "Keyboard&Mouse";
        public const string GamepadScheme = "Gamepad";
        public const int NotFound = -1;

        /// <summary>Chuỗi groups của binding (vd. ";Keyboard&amp;Mouse") có chứa control scheme này không.</summary>
        public static bool HasGroup(string groups, string scheme)
        {
            if (string.IsNullOrEmpty(groups) || string.IsNullOrEmpty(scheme))
            {
                return false;
            }
            foreach (string group in groups.Split(InputBinding.Separator))
            {
                if (group == scheme)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Binding thường (không phải composite) đầu tiên thuộc scheme — phím chính hiện trên màn Controls.
        /// Các phím phụ (vd. J cho Attack bên cạnh chuột trái) giữ nguyên.
        /// </summary>
        public static int FindBindingIndex(IReadOnlyList<InputBinding> bindings, string scheme)
        {
            if (bindings == null)
            {
                return NotFound;
            }
            for (int i = 0; i < bindings.Count; i++)
            {
                InputBinding binding = bindings[i];
                if (!binding.isComposite && !binding.isPartOfComposite && HasGroup(binding.groups, scheme))
                {
                    return i;
                }
            }
            return NotFound;
        }
    }
}

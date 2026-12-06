using System;
using System.Collections.Generic;
using SecretMission.Core.Localization;
using UnityEngine;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Luật thuần C# của Main Menu (6.2–6.4), tách khỏi MonoBehaviour để test EditMode:
    /// stage nào đã mở khóa, nút Continue đưa tới stage nào, chữ hiển thị trên nút chọn stage và thanh âm lượng.
    /// </summary>
    public static class MenuRules
    {
        /// <summary>Không có tiến trình để tiếp tục.</summary>
        public const int NoStage = -1;

        /// <summary>
        /// Stage đầu luôn mở; stage sau mở khi stage ngay trước đã qua (chơi theo thứ tự màn).
        /// Stage đã qua thì luôn chơi lại được.
        /// </summary>
        public static bool IsUnlocked(int index, IReadOnlyList<string> stageIds, Func<string, bool> isCleared)
        {
            if (stageIds == null || index < 0 || index >= stageIds.Count)
            {
                return false;
            }
            return index == 0 || isCleared(stageIds[index]) || isCleared(stageIds[index - 1]);
        }

        /// <summary>
        /// Stage mà Continue tải: stage đang dở (có hokora trong save) → stage đầu tiên chưa qua → stage cuối
        /// (đã qua hết). <see cref="NoStage"/> khi save chưa có gì (New Game).
        /// </summary>
        public static int ContinueIndex(IReadOnlyList<string> stageIds, string currentStageId, Func<string, bool> isCleared)
        {
            if (stageIds == null || stageIds.Count == 0)
            {
                return NoStage;
            }
            if (!string.IsNullOrEmpty(currentStageId))
            {
                for (int i = 0; i < stageIds.Count; i++)
                {
                    if (stageIds[i] == currentStageId)
                    {
                        return i;
                    }
                }
            }
            bool anyCleared = false;
            for (int i = 0; i < stageIds.Count; i++)
            {
                if (!isCleared(stageIds[i]))
                {
                    return anyCleared ? i : NoStage;
                }
                anyCleared = true;
            }
            return stageIds.Count - 1;
        }

        /// <summary>Trạng thái stage trên nút chọn stage (chữ gốc tiếng Anh, dịch qua <see cref="Localizer"/>).</summary>
        public const string LockedText = "locked";
        public const string ClearedText = "cleared";

        /// <summary>
        /// Chữ trên nút chọn stage, vd. "1. Castle Gate", "2. Bamboo Forest  (cleared)", "3. ???  (locked)".
        /// <paramref name="displayName"/> đã dịch sẵn (người gọi); chữ trạng thái dịch theo ngôn ngữ hiện tại.
        /// </summary>
        public static string StageLabel(int index, string displayName, bool isCleared, bool isUnlocked)
        {
            string name = isUnlocked ? displayName : "???";
            string suffix = !isUnlocked ? $"  ({Localizer.Tr(LockedText)})"
                : isCleared ? $"  ({Localizer.Tr(ClearedText)})" : string.Empty;
            return $"{index + 1}. {name}{suffix}";
        }

        /// <summary>Âm lượng 0..1 → "0%".."100%".</summary>
        public static string Percent(float value) => $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
    }
}

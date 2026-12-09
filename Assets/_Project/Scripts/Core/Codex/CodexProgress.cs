using System.Collections.Generic;
using SecretMission.Core.Save;

namespace SecretMission.Core.Codex
{
    /// <summary>
    /// Cuộn makimono đã nhặt được lưu như một mục mở khóa <c>codex.&lt;id&gt;</c> trong <see cref="SaveData.Unlocks"/>
    /// (không cần đổi cấu trúc / version file save). New Game giữ lại các mục này: kiến thức đã học không mất
    /// (<see cref="SaveService.DeleteSave(System.Func{string, bool})"/> với <see cref="IsCodexUnlock"/>).
    /// </summary>
    public static class CodexProgress
    {
        // 1. Constants
        public const string UnlockPrefix = "codex.";

        // 7. Public methods
        public static string UnlockId(string entryId) => UnlockPrefix + entryId;

        public static bool IsCodexUnlock(string unlockId) =>
            !string.IsNullOrEmpty(unlockId) && unlockId.StartsWith(UnlockPrefix, System.StringComparison.Ordinal);

        public static bool IsCollected(SaveData data, string entryId) =>
            data != null && !string.IsNullOrEmpty(entryId) && data.IsUnlocked(UnlockId(entryId));

        /// <summary>Số mục của <paramref name="entries"/> đã nhặt (bỏ qua mục rỗng / id trống).</summary>
        public static int CountCollected(SaveData data, IEnumerable<CodexEntry> entries)
        {
            int count = 0;
            if (data == null || entries == null)
            {
                return 0;
            }
            foreach (CodexEntry entry in entries)
            {
                if (entry != null && IsCollected(data, entry.Id))
                {
                    count++;
                }
            }
            return count;
        }
    }
}

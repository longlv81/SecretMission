namespace SecretMission.Core.Codex
{
    /// <summary>Chữ hiển thị của Codex / thông báo nhặt cuộn (thuần C#, test EditMode). ASCII cho font pixel.</summary>
    public static class CodexRules
    {
        // 1. Constants
        public const string LockedTitle = "? ? ?";
        public const string FoundHeader = "SCROLL FOUND";
        public const string FoundHint = "Read it in the Codex";

        // 7. Public methods

        /// <summary>"3. Ashigaru" khi đã nhặt, "3. ? ? ?" khi chưa (đánh số từ 1).</summary>
        public static string EntryLabel(int index, string title, bool isCollected) =>
            $"{index + 1}. {(isCollected ? title : LockedTitle)}";

        /// <summary>"5 / 13 scrolls".</summary>
        public static string ProgressText(int collected, int total) => $"{collected} / {total} scrolls";

        /// <summary>Thân mục chưa mở: gợi ý stage có cuộn.</summary>
        public static string LockedBody(string foundIn) =>
            string.IsNullOrEmpty(foundIn)
                ? "This scroll has not been found yet."
                : $"This scroll has not been found yet.\n\nSearch {foundIn} - scrolls often rest just off the main path.";
    }
}

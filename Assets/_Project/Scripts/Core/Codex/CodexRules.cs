using SecretMission.Core.Localization;

namespace SecretMission.Core.Codex
{
    /// <summary>
    /// Chữ hiển thị của Codex / thông báo nhặt cuộn (thuần C#, test EditMode). Hằng số là chữ gốc tiếng Anh —
    /// nơi hiển thị dịch qua <see cref="Localizer.Tr"/>; các hàm dưới đây trả về chữ đã dịch theo ngôn ngữ hiện tại.
    /// </summary>
    public static class CodexRules
    {
        // 1. Constants
        public const string LockedTitle = "? ? ?";
        public const string FoundHeader = "SCROLL FOUND";
        public const string FoundHint = "Read it in the Codex";
        public const string ProgressFormat = "{0} / {1} scrolls";
        public const string NotFoundText = "This scroll has not been found yet.";
        public const string NotFoundSearchFormat =
            "This scroll has not been found yet.\n\nSearch {0} - scrolls often rest just off the main path.";

        // 7. Public methods

        /// <summary>"3. Ashigaru" khi đã nhặt, "3. ? ? ?" khi chưa (đánh số từ 1). Tiêu đề được dịch.</summary>
        public static string EntryLabel(int index, string title, bool isCollected) =>
            $"{index + 1}. {(isCollected ? Localizer.Tr(title) : LockedTitle)}";

        /// <summary>"5 / 13 scrolls" (tiếng Việt: "5 / 13 cuộn").</summary>
        public static string ProgressText(int collected, int total) => Localizer.Format(ProgressFormat, collected, total);

        /// <summary>Thân mục chưa mở: gợi ý stage có cuộn (tên stage cũng được dịch).</summary>
        public static string LockedBody(string foundIn) =>
            string.IsNullOrEmpty(foundIn)
                ? Localizer.Tr(NotFoundText)
                : Localizer.Format(NotFoundSearchFormat, Localizer.Tr(foundIn));
    }
}

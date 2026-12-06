using System;
using System.Collections.Generic;
using System.Globalization;
using SecretMission.Core.Settings;
using UnityEngine;

namespace SecretMission.Core.Localization
{
    /// <summary>
    /// Ngôn ngữ chữ UI (English / Tiếng Việt). Chữ gốc trong code và asset là tiếng Anh; <see cref="Tr"/> tra bảng
    /// <see cref="StringTable"/> của ngôn ngữ đang chọn, không có thì giữ nguyên tiếng Anh.
    /// <list type="bullet">
    /// <item>Chữ tĩnh trên prefab: component <c>LocalizedText</c> (UI) — <c>HudSetup.Label</c> tự gắn khi dựng prefab.</item>
    /// <item>Chữ code tự đặt (nút New Game, Codex, toast...): gọi <see cref="Tr"/> / <see cref="Format"/> lúc gán.</item>
    /// <item>Lưu lựa chọn: <see cref="GameSettings.LanguageCode"/> (PlayerPrefs). Trống = theo ngôn ngữ hệ điều hành.</item>
    /// </list>
    /// Chọn ngôn ngữ đã lưu trước khi scene đầu tiên tải (<see cref="ApplySavedOnStartup"/>), nên Play thẳng Stage cũng đúng.
    /// </summary>
    public static class Localizer
    {
        // 1. Constants
        public const string English = "en";
        public const string Vietnamese = "vi";

        /// <summary>Thư mục trong Resources: <c>Data/Localization/Resources/Localization/</c>.</summary>
        public const string ResourceFolder = "Localization";

        private static readonly string[] SupportedLanguages = { English, Vietnamese };

        // 3. Private fields
        private static readonly Dictionary<string, StringTable> Tables = new Dictionary<string, StringTable>();
        private static string _current = English;

        // 4. Properties
        public static IReadOnlyList<string> Languages => SupportedLanguages;

        /// <summary>Mã ngôn ngữ đang dùng ("en" / "vi").</summary>
        public static string Current => _current;

        // 5. Events

        /// <summary>Đổi ngôn ngữ → chữ đang hiện cập nhật ngay (LocalizedText, Settings).</summary>
        public static event Action LanguageChanged;

        // 7. Public methods

        /// <summary>Chuyển ngôn ngữ; mã lạ → tiếng Anh. Chỉ bắn <see cref="LanguageChanged"/> khi thật sự đổi.</summary>
        public static void SetLanguage(string languageCode)
        {
            string code = IsSupported(languageCode) ? languageCode : English;
            if (code == _current)
            {
                return;
            }
            _current = code;
            LanguageChanged?.Invoke();
        }

        /// <summary>Chữ tiếng Anh gốc → chữ của ngôn ngữ đang chọn (không có bản dịch thì trả lại nguyên gốc).</summary>
        public static string Tr(string source) => Translate(source, _current);

        public static string Translate(string source, string languageCode)
        {
            if (string.IsNullOrEmpty(source) || languageCode == English)
            {
                return source ?? string.Empty;
            }
            StringTable table = GetTable(languageCode);
            return table != null && table.TryGet(source, out string text) ? text : source;
        }

        /// <summary>Dịch chuỗi mẫu (có <c>{0}</c>, <c>{1}</c>...) rồi điền tham số theo InvariantCulture.</summary>
        public static string Format(string sourceFormat, params object[] args) =>
            string.Format(CultureInfo.InvariantCulture, Tr(sourceFormat), args);

        /// <summary>Có bản dịch cho chữ này ở ngôn ngữ nào đó ngoài tiếng Anh không (Editor dùng để gắn LocalizedText).</summary>
        public static bool HasTranslation(string source)
        {
            foreach (string code in SupportedLanguages)
            {
                if (code != English && GetTable(code)?.Contains(source) == true)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsSupported(string languageCode) => Array.IndexOf(SupportedLanguages, languageCode) >= 0;

        /// <summary>Tên ngôn ngữ viết bằng chính ngôn ngữ đó — hiện trên nút chọn ngôn ngữ, không dịch.</summary>
        public static string NativeName(string languageCode) => languageCode switch
        {
            Vietnamese => "Tiếng Việt",
            _ => "English",
        };

        /// <summary>Ngôn ngữ kế tiếp trong danh sách (vòng lại) — nút Language ở Settings.</summary>
        public static string Next(string languageCode)
        {
            int index = Array.IndexOf(SupportedLanguages, languageCode);
            return SupportedLanguages[(index + 1) % SupportedLanguages.Length];
        }

        /// <summary>Mã đã lưu nếu hợp lệ; chưa lưu (lần đầu chơi) → máy tiếng Việt thì Tiếng Việt, còn lại English.</summary>
        public static string Resolve(string savedCode, SystemLanguage systemLanguage)
        {
            if (IsSupported(savedCode))
            {
                return savedCode;
            }
            return systemLanguage == SystemLanguage.Vietnamese ? Vietnamese : English;
        }

        /// <summary>Đọc cài đặt PlayerPrefs và áp ngôn ngữ (gọi lại được, vd. sau "Reset Settings").</summary>
        public static void ApplySaved()
        {
            SetLanguage(Resolve(new SettingsStore().Load().LanguageCode, Application.systemLanguage));
        }

        /// <summary>Bỏ bảng đã nạp (Editor sửa JSON trong lúc mở project / test).</summary>
        public static void ClearCache() => Tables.Clear();

        // 8. Private methods
        private static StringTable GetTable(string languageCode)
        {
            if (Tables.TryGetValue(languageCode, out StringTable table))
            {
                return table;
            }
            var asset = Resources.Load<TextAsset>($"{ResourceFolder}/Strings_{languageCode}");
            if (asset == null)
            {
                GameLog.Warning($"Localization: thiếu Resources/{ResourceFolder}/Strings_{languageCode}.json → giữ tiếng Anh.");
            }
            table = StringTable.FromJson(languageCode, asset != null ? asset.text : null);
            Tables[languageCode] = table;
            return table;
        }

        // Domain reload tắt (Enter Play Mode Options) → tự dọn trạng thái tĩnh mỗi lần Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LanguageChanged = null;
            Tables.Clear();
            _current = English;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedOnStartup() => ApplySaved();
    }
}

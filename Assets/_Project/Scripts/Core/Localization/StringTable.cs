using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SecretMission.Core.Localization
{
    /// <summary>
    /// Bảng dịch của một ngôn ngữ: chữ tiếng Anh gốc → chữ đã dịch. Đọc từ JSON
    /// <c>Data/Localization/Resources/Localization/Strings_&lt;code&gt;.json</c> (sửa bằng trình soạn thảo bất kỳ, UTF-8).
    /// Khóa là chính câu tiếng Anh trong code / asset (kiểu gettext) — dữ liệu như tên stage, Codex không cần thêm id.
    /// </summary>
    public sealed class StringTable
    {
        // 3. Private fields
        private readonly Dictionary<string, string> _entries = new Dictionary<string, string>(StringComparer.Ordinal);

        // 4. Properties
        public string LanguageCode { get; }

        public int Count => _entries.Count;

        public IEnumerable<string> Sources => _entries.Keys;

        public StringTable(string languageCode)
        {
            LanguageCode = languageCode ?? string.Empty;
        }

        // 7. Public methods

        /// <summary>Đọc JSON <c>{"entries":[{"en":"...","text":"..."}]}</c>. Mục thiếu chữ dịch bị bỏ qua.</summary>
        public static StringTable FromJson(string languageCode, string json)
        {
            var table = new StringTable(languageCode);
            if (string.IsNullOrEmpty(json))
            {
                return table;
            }
            StringTableFile file = JsonUtility.FromJson<StringTableFile>(json);
            if (file?.entries == null)
            {
                return table;
            }
            foreach (StringTableEntry entry in file.entries)
            {
                table.Add(entry?.en, entry?.text);
            }
            return table;
        }

        /// <summary>
        /// Thêm / thay một mục. Chuẩn hóa NFC: font pixel chỉ có chữ dựng sẵn (ế), không ghép dấu rời (e + ◌́ + ◌̂).
        /// </summary>
        public void Add(string source, string text)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(text))
            {
                return;
            }
            _entries[source] = text.Normalize(NormalizationForm.FormC);
        }

        public bool TryGet(string source, out string text)
        {
            if (source != null && _entries.TryGetValue(source, out text))
            {
                return true;
            }
            text = null;
            return false;
        }

        public bool Contains(string source) => source != null && _entries.ContainsKey(source);

        // Kiểu dữ liệu cho JsonUtility (tên field = khóa JSON; khóa khác trong file như "language" bị bỏ qua).
        [Serializable]
        internal sealed class StringTableFile
        {
            public List<StringTableEntry> entries;
        }

        [Serializable]
        internal sealed class StringTableEntry
        {
            public string en;
            public string text;
        }
    }
}

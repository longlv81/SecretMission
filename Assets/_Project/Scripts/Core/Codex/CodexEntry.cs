using System;
using UnityEngine;

namespace SecretMission.Core.Codex
{
    /// <summary>
    /// Một mục Codex: một sự thật lịch sử thời Edo, mở khóa khi Ninja nhặt cuộn makimono có cùng <see cref="Id"/>.
    /// Chữ gốc tiếng Anh, chỉ dùng ASCII (font pixel Edo Pixel có tiếng Việt nhưng không có dấu macron: viết "Koga",
    /// không "Kōga"). Bản tiếng Việt nằm trong <c>Data/Localization/Resources/Localization/Strings_vi.json</c>, khóa là
    /// chính chữ tiếng Anh ở đây — sửa chữ tiếng Anh thì sửa cả khóa trong file đó (test <c>LocalizationTests</c> báo thiếu).
    /// </summary>
    [Serializable]
    public sealed class CodexEntry
    {
        // 2. Serialized fields
        [Tooltip("Khóa save (đừng đổi sau khi phát hành) — khớp '@scroll x y id' trong layout stage.")]
        [SerializeField] private string _id = string.Empty;

        [SerializeField] private string _title = string.Empty;

        [Tooltip("Dòng phụ: chữ Nhật phiên âm + nghĩa, vd. \"torii - 'bird perch'\".")]
        [SerializeField] private string _subtitle = string.Empty;

        [Tooltip("Tên stage có cuộn này — hiện ở mục chưa mở để người chơi biết tìm ở đâu.")]
        [SerializeField] private string _foundIn = string.Empty;

        [TextArea(4, 12)]
        [SerializeField] private string _body = string.Empty;

        public CodexEntry()
        {
        }

        public CodexEntry(string id, string title, string subtitle, string foundIn, string body)
        {
            _id = id;
            _title = title;
            _subtitle = subtitle;
            _foundIn = foundIn;
            _body = body;
        }

        // 4. Properties
        public string Id => _id ?? string.Empty;
        public string Title => _title ?? string.Empty;
        public string Subtitle => _subtitle ?? string.Empty;
        public string FoundIn => _foundIn ?? string.Empty;
        public string Body => _body ?? string.Empty;
    }
}

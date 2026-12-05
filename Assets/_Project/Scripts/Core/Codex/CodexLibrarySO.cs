using System.Collections.Generic;
using UnityEngine;

namespace SecretMission.Core.Codex
{
    /// <summary>
    /// Bộ Codex "Edo Scrolls" (mục đích giáo dục): danh sách mục kiến thức theo thứ tự hiển thị.
    /// Asset: <c>Data/Codex/CodexLibrary_Edo.asset</c>. Nằm ở Core (không ở Data/Gameplay) vì cả
    /// <c>LoreScroll</c> (Gameplay) lẫn <c>CodexPanel</c> (UI) đọc nó — như <c>InputReaderSO</c>.
    /// Tiến trình (đã nhặt cuộn nào) KHÔNG nằm ở đây mà trong <c>save.json</c> — xem <see cref="CodexProgress"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Codex Library", fileName = "CodexLibrary_New")]
    public sealed class CodexLibrarySO : ScriptableObject
    {
        // 2. Serialized fields
        [SerializeField] private List<CodexEntry> _entries = new List<CodexEntry>();

        // 4. Properties
        public IReadOnlyList<CodexEntry> Entries => _entries;

        public int Count => _entries.Count;

        // 7. Public methods

        /// <returns>Mục có id này, hoặc null.</returns>
        public CodexEntry Find(string entryId)
        {
            if (string.IsNullOrEmpty(entryId))
            {
                return null;
            }
            foreach (CodexEntry entry in _entries)
            {
                if (entry != null && entry.Id == entryId)
                {
                    return entry;
                }
            }
            return null;
        }

        /// <summary>Thay toàn bộ mục (test / công cụ Editor).</summary>
        internal void SetEntries(IEnumerable<CodexEntry> entries)
        {
            _entries = new List<CodexEntry>(entries);
        }
    }
}

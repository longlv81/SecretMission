using SecretMission.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace SecretMission.UI
{
    /// <summary>
    /// Chữ tĩnh trên prefab UI (tiêu đề, nhãn nút): giữ chữ gốc tiếng Anh và hiện bản dịch theo
    /// <see cref="Localizer.Current"/>, cập nhật ngay khi đổi ngôn ngữ ở Settings. <c>HudSetup.Label</c> tự gắn khi chữ
    /// có trong bảng dịch. Chữ do script đặt lúc chạy (nút New Game, gợi ý Controls...) thì KHÔNG gắn component này —
    /// script đó tự gọi <see cref="Localizer.Tr"/>.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        // 2. Serialized fields
        [Tooltip("Chữ gốc tiếng Anh = khóa trong Strings_<ngôn ngữ>.json.")]
        [SerializeField] private string _source = string.Empty;

        // 3. Private fields
        private Text _text;

        // 4. Properties
        public string Source
        {
            get => _source;
            set
            {
                _source = value ?? string.Empty;
                Refresh();
            }
        }

        // 6. Unity lifecycle
        private void Awake() => _text = GetComponent<Text>();

        private void OnEnable()
        {
            Localizer.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => Localizer.LanguageChanged -= Refresh;

        // 7. Public methods
        public void Refresh()
        {
            if (_text == null)
            {
                _text = GetComponent<Text>();
            }
            if (_text != null && !string.IsNullOrEmpty(_source))
            {
                _text.text = Localizer.Tr(_source);
            }
        }
    }
}

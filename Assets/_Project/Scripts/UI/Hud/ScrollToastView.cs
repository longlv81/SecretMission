using SecretMission.Core.Codex;
using SecretMission.Core.Events;
using SecretMission.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace SecretMission.UI.Hud
{
    /// <summary>
    /// Thông báo nhặt cuộn makimono trên HUD: "SCROLL FOUND · &lt;tiêu đề&gt; · Read it in the Codex" hiện vài giây rồi mờ
    /// dần — game không dừng để giữ nhịp chơi; đọc nội dung ở Main Menu ▸ Codex. Nghe kênh <c>OnScrollFound</c>
    /// (<see cref="StringEventChannelSO"/>, <c>LoreScroll</c> raise). Không đọc <c>TryGetLast</c>: vào màn mới không
    /// hiện lại thông báo cũ.
    /// </summary>
    public sealed class ScrollToastView : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("Event Channels")]
        [SerializeField] private StringEventChannelSO _scrollFoundChannel;

        [Header("Widgets")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _headerText;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _hintText;

        [Header("Feel")]
        [Tooltip("Giữ nguyên bao lâu (giây, thời gian thật) trước khi mờ dần.")]
        [SerializeField, Min(0f)] private float _holdTime = 3f;

        [SerializeField, Min(0.01f)] private float _fadeTime = 0.4f;

        // 3. Private fields
        private float _shownAt = -1f;

        // 6. Unity lifecycle
        private void OnEnable()
        {
            if (_scrollFoundChannel != null)
            {
                _scrollFoundChannel.Raised += Show;
            }
            Hide();
        }

        private void Update()
        {
            if (_shownAt < 0f || _group == null)
            {
                return;
            }
            float elapsed = Time.unscaledTime - _shownAt;
            if (elapsed < _fadeTime)
            {
                _group.alpha = elapsed / _fadeTime;
            }
            else if (elapsed < _fadeTime + _holdTime)
            {
                _group.alpha = 1f;
            }
            else if (elapsed < _fadeTime * 2f + _holdTime)
            {
                _group.alpha = 1f - (elapsed - _fadeTime - _holdTime) / _fadeTime;
            }
            else
            {
                Hide();
            }
        }

        private void OnDisable()
        {
            if (_scrollFoundChannel != null)
            {
                _scrollFoundChannel.Raised -= Show;
            }
        }

        // 7. Public methods
        public void Show(string title)
        {
            if (_group == null)
            {
                return;
            }
            // Kênh mang tiêu đề tiếng Anh gốc của mục Codex → dịch tại đây (Gameplay không cần biết ngôn ngữ).
            SetText(_headerText, Localizer.Tr(CodexRules.FoundHeader));
            SetText(_titleText, Localizer.Tr(title));
            SetText(_hintText, Localizer.Tr(CodexRules.FoundHint));
            _group.gameObject.SetActive(true);
            _group.alpha = 0f;
            _shownAt = Time.unscaledTime;
        }

        // 8. Private methods
        private void Hide()
        {
            _shownAt = -1f;
            if (_group != null)
            {
                _group.alpha = 0f;
                _group.gameObject.SetActive(false);
            }
        }

        private static void SetText(Text label, string text)
        {
            if (label != null)
            {
                label.text = text ?? string.Empty;
            }
        }
    }
}

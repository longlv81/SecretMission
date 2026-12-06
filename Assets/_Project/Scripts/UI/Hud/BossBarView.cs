using SecretMission.Core.Events;
using SecretMission.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace SecretMission.UI.Hud
{
    /// <summary>
    /// Thanh máu boss ở giữa đáy màn hình (Phase 5.6): tên boss + phase (I / II / III) + thanh máu đỏ son có vệt trắng
    /// tụt chậm phía sau (thấy rõ lượng máu vừa chém mất). Chỉ hiện khi kênh <c>OnBossEncounterChanged</c> mang tên trận
    /// (boss raise tên khi vào trận, chuỗi rỗng khi thắng / reset). Chỉ nghe Event Channel — không tham chiếu boss.
    /// Nằm trên <c>HUD_Canvas.prefab</c> cạnh <see cref="HudView"/>, dựng bởi <c>HudSetup</c>.
    /// </summary>
    public sealed class BossBarView : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("Event Channels")]
        [Tooltip("(máu, máu tối đa) — OnBossHealthChanged.")]
        [SerializeField] private IntIntEventChannelSO _healthChannel;

        [Tooltip("Tên boss khi đang trong trận, rỗng khi không — OnBossEncounterChanged.")]
        [SerializeField] private StringEventChannelSO _encounterChannel;

        [Tooltip("Phase 1–3 — OnBossPhaseChanged.")]
        [SerializeField] private IntEventChannelSO _phaseChannel;

        [Header("Widgets")]
        [SerializeField] private GameObject _group;
        [SerializeField] private Image _healthFill;
        [Tooltip("Vệt máu vừa mất — tụt chậm phía sau thanh chính.")]
        [SerializeField] private Image _trailFill;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _phaseText;

        [Header("Feel")]
        [Tooltip("Thanh chính chạy về giá trị mới (phần thanh / giây, thời gian thật).")]
        [SerializeField, Min(0f)] private float _barSpeed = 3f;

        [Tooltip("Vệt máu vừa mất tụt với tốc độ này.")]
        [SerializeField, Min(0f)] private float _trailSpeed = 0.6f;

        // 3. Private fields
        private float _target = 1f;
        private float _shown = 1f;
        private float _trail = 1f;

        // 6. Unity lifecycle
        private void OnEnable()
        {
            if (_healthChannel != null)
            {
                _healthChannel.Raised += OnHealthChanged;
                if (_healthChannel.TryGetLast(out int current, out int max))
                {
                    OnHealthChanged(current, max);
                    _shown = _target;
                    _trail = _target;
                }
            }
            if (_phaseChannel != null)
            {
                _phaseChannel.Raised += OnPhaseChanged;
                OnPhaseChanged(_phaseChannel.TryGetLast(out int phase) ? phase : 0);
            }
            if (_encounterChannel != null)
            {
                _encounterChannel.Raised += OnEncounterChanged;
                OnEncounterChanged(_encounterChannel.TryGetLast(out string encounter) ? encounter : string.Empty);
            }
            else
            {
                OnEncounterChanged(string.Empty);
            }
            ApplyBars();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _shown = HudFormat.Approach(_shown, _target, _barSpeed, dt);
            // Vệt chỉ tụt xuống; hồi máu (reset trận) thì nhảy theo ngay.
            _trail = _trail < _shown ? _shown : HudFormat.Approach(_trail, _shown, _trailSpeed, dt);
            ApplyBars();
        }

        private void OnDisable()
        {
            if (_healthChannel != null)
            {
                _healthChannel.Raised -= OnHealthChanged;
            }
            if (_phaseChannel != null)
            {
                _phaseChannel.Raised -= OnPhaseChanged;
            }
            if (_encounterChannel != null)
            {
                _encounterChannel.Raised -= OnEncounterChanged;
            }
        }

        // 8. Private methods
        private void OnHealthChanged(int current, int max) => _target = HudFormat.Ratio(current, max);

        private void OnPhaseChanged(int phase)
        {
            if (_phaseText != null)
            {
                _phaseText.text = HudFormat.BossPhase(phase);
            }
        }

        private void OnEncounterChanged(string encounter)
        {
            bool isVisible = HudFormat.ShowsBossBar(encounter);
            if (_nameText != null && isVisible)
            {
                _nameText.text = Localizer.Tr(encounter);   // tên riêng thường giữ nguyên; có bản dịch thì dùng
            }
            if (_group != null)
            {
                _group.SetActive(isVisible);
            }
            if (isVisible)
            {
                // Mới vào trận: thanh đầy ngay, không chạy từ giá trị trận trước.
                _shown = _target;
                _trail = _target;
            }
        }

        private void ApplyBars()
        {
            if (_healthFill != null)
            {
                _healthFill.fillAmount = _shown;
            }
            if (_trailFill != null)
            {
                _trailFill.fillAmount = _trail;
            }
        }
    }
}

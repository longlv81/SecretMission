using SecretMission.Core.Events;
using UnityEngine;
using UnityEngine.UI;

namespace SecretMission.UI.Hud
{
    /// <summary>
    /// HUD trong màn (Phase 6.1): thanh máu (trái tim), thanh thể lực (dấu chân lướt), thanh Ki + chuỗi ấn đang kết
    /// (nhẫn thuật), tiền mon (koban), số địch còn
    /// lại ở màn Purge (bùa ofuda) và băng mực "Stage Clear" khi qua màn. Chỉ nghe Event Channel (CLAUDE.md 3.1 / 3.4) —
    /// không tham chiếu Player hay LevelManager. Đăng ký muộn vẫn hiện đúng nhờ giá trị nhớ trong kênh.
    /// Prefab <c>Prefabs/UI/HUD_Canvas.prefab</c> dựng bởi menu SecretMission ▸ Setup ▸ Build HUD + Pause Menu (6.1, 6.2).
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("Event Channels")]
        [SerializeField] private IntIntEventChannelSO _healthChannel;
        [SerializeField] private IntIntEventChannelSO _staminaChannel;
        [SerializeField] private IntIntEventChannelSO _kiChannel;

        [Tooltip("Chuỗi ấn đang kết (vd. \"v ^\"; \"+\" = đang ở thế, chưa có ấn) — rỗng = ẩn.")]
        [SerializeField] private StringEventChannelSO _sealsChannel;
        [SerializeField] private IntEventChannelSO _coinsChannel;
        [Tooltip("(còn lại, tổng) số địch — LevelManager raise (0, 0) ở màn không có mục tiêu đếm.")]
        [SerializeField] private IntIntEventChannelSO _objectiveChannel;
        [SerializeField] private VoidEventChannelSO _levelCompletedChannel;
        [SerializeField] private IntIntEventChannelSO _livesChannel;

        [Header("Widgets")]
        [SerializeField] private Image _healthFill;
        [SerializeField] private Image _staminaFill;
        [SerializeField] private Image _kiFill;
        [Tooltip("Dự phòng cho prefab HUD cũ (trước khi có ô ấn) — hiện chuỗi ^ v < > bằng chữ.")]
        [SerializeField] private Text _sealsText;

        [Header("Hand Seals")]
        [Tooltip("Hàng ô ấn (bật khi đang kết ấn). Để trống thì dùng Seals Text.")]
        [SerializeField] private GameObject _sealsGroup;

        [Tooltip("Các ô ấn từ trái sang phải; ô chưa có ấn hiện Seal Empty.")]
        [SerializeField] private Image[] _sealSlots;

        [SerializeField] private Sprite _sealUp;
        [SerializeField] private Sprite _sealDown;
        [SerializeField] private Sprite _sealLeft;
        [SerializeField] private Sprite _sealRight;
        [SerializeField] private Sprite _sealEmpty;
        [SerializeField] private Text _coinsText;
        [SerializeField] private GameObject _objectiveGroup;
        [SerializeField] private Text _objectiveText;
        [SerializeField] private CanvasGroup _stageClearBanner;
        [SerializeField] private Text _livesText;

        [Header("Feel")]
        [Tooltip("Thanh chạy về giá trị mới với tốc độ này (phần thanh / giây, thời gian thật). 0 = nhảy ngay.")]
        [SerializeField, Min(0f)] private float _barSpeed = 2.5f;

        [Tooltip("Thời gian băng Stage Clear hiện dần (giây, thời gian thật).")]
        [SerializeField, Min(0.01f)] private float _bannerFadeTime = 0.35f;

        // 3. Private fields
        private float _healthTarget = 1f;
        private float _staminaTarget = 1f;
        private float _healthShown = 1f;
        private float _staminaShown = 1f;
        private float _kiTarget;
        private float _kiShown;
        private bool _isBannerShowing;
        private char[] _sealGlyphs;

        // 6. Unity lifecycle
        private void OnEnable()
        {
            if (_healthChannel != null)
            {
                _healthChannel.Raised += OnHealthChanged;
                if (_healthChannel.TryGetLast(out int current, out int max))
                {
                    OnHealthChanged(current, max);
                    _healthShown = _healthTarget;
                }
            }
            if (_staminaChannel != null)
            {
                _staminaChannel.Raised += OnStaminaChanged;
                if (_staminaChannel.TryGetLast(out int current, out int max))
                {
                    OnStaminaChanged(current, max);
                    _staminaShown = _staminaTarget;
                }
            }
            if (_kiChannel != null)
            {
                _kiChannel.Raised += OnKiChanged;
                if (_kiChannel.TryGetLast(out int current, out int max))
                {
                    OnKiChanged(current, max);
                    _kiShown = _kiTarget;
                }
            }
            if (_sealsChannel != null)
            {
                _sealsChannel.Raised += OnSealsChanged;
            }
            OnSealsChanged(string.Empty);
            if (_coinsChannel != null)
            {
                _coinsChannel.Raised += OnCoinsChanged;
                OnCoinsChanged(_coinsChannel.TryGetLast(out int coins) ? coins : 0);
            }
            if (_objectiveChannel != null)
            {
                _objectiveChannel.Raised += OnObjectiveChanged;
                _objectiveChannel.TryGetLast(out int remaining, out int total);
                OnObjectiveChanged(remaining, total);
            }
            else
            {
                OnObjectiveChanged(0, 0);
            }
            if (_levelCompletedChannel != null)
            {
                _levelCompletedChannel.Raised += OnLevelCompleted;
            }
            if (_livesChannel != null)
            {
                _livesChannel.Raised += OnLivesChanged;
                _livesChannel.TryGetLast(out int lives, out int maxLives);
                OnLivesChanged(lives, maxLives);
            }
            else
            {
                OnLivesChanged(0, 0);
            }
            HideBanner();
            ApplyBars();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _healthShown = HudFormat.Approach(_healthShown, _healthTarget, _barSpeed, dt);
            _staminaShown = HudFormat.Approach(_staminaShown, _staminaTarget, _barSpeed, dt);
            _kiShown = HudFormat.Approach(_kiShown, _kiTarget, _barSpeed, dt);
            ApplyBars();

            if (_isBannerShowing && _stageClearBanner != null && _stageClearBanner.alpha < 1f)
            {
                _stageClearBanner.alpha = Mathf.MoveTowards(_stageClearBanner.alpha, 1f, dt / _bannerFadeTime);
            }
        }

        private void OnDisable()
        {
            if (_healthChannel != null)
            {
                _healthChannel.Raised -= OnHealthChanged;
            }
            if (_staminaChannel != null)
            {
                _staminaChannel.Raised -= OnStaminaChanged;
            }
            if (_kiChannel != null)
            {
                _kiChannel.Raised -= OnKiChanged;
            }
            if (_sealsChannel != null)
            {
                _sealsChannel.Raised -= OnSealsChanged;
            }
            if (_coinsChannel != null)
            {
                _coinsChannel.Raised -= OnCoinsChanged;
            }
            if (_objectiveChannel != null)
            {
                _objectiveChannel.Raised -= OnObjectiveChanged;
            }
            if (_levelCompletedChannel != null)
            {
                _levelCompletedChannel.Raised -= OnLevelCompleted;
            }
            if (_livesChannel != null)
            {
                _livesChannel.Raised -= OnLivesChanged;
            }
        }

        // 8. Private methods
        private void OnHealthChanged(int current, int max)
        {
            _healthTarget = HudFormat.Ratio(current, max);
            if (_healthTarget > _healthShown)
            {
                // Hồi máu / hồi sinh: đầy lên ngay cho rõ; bị đánh mới tụt dần.
                _healthShown = _healthTarget;
            }
        }

        private void OnStaminaChanged(int current, int max) => _staminaTarget = HudFormat.Ratio(current, max);

        private void OnKiChanged(int current, int max) => _kiTarget = HudFormat.Ratio(current, max);

        private void OnSealsChanged(string seals)
        {
            bool hasSlots = _sealSlots != null && _sealSlots.Length > 0;
            if (!hasSlots)
            {
                if (_sealsText != null)
                {
                    _sealsText.text = seals == null || seals == HudFormat.SealStanceMarker.ToString() ? string.Empty : seals;
                }
                return;
            }

            bool isVisible = HudFormat.ShowsSeals(seals);
            if (_sealsGroup != null)
            {
                _sealsGroup.SetActive(isVisible);
            }
            if (!isVisible)
            {
                return;
            }
            if (_sealGlyphs == null || _sealGlyphs.Length != _sealSlots.Length)
            {
                _sealGlyphs = new char[_sealSlots.Length];
            }
            int count = HudFormat.SealGlyphs(seals, _sealGlyphs);
            for (int i = 0; i < _sealSlots.Length; i++)
            {
                if (_sealSlots[i] != null)
                {
                    _sealSlots[i].sprite = i < count ? SealSprite(_sealGlyphs[i]) : _sealEmpty;
                }
            }
        }

        private Sprite SealSprite(char glyph) => glyph switch
        {
            '^' => _sealUp,
            'v' => _sealDown,
            '<' => _sealLeft,
            '>' => _sealRight,
            _ => _sealEmpty,
        };

        private void OnCoinsChanged(int coins)
        {
            if (_coinsText != null)
            {
                _coinsText.text = HudFormat.Coins(coins);
            }
        }

        private void OnObjectiveChanged(int remaining, int total)
        {
            bool isVisible = HudFormat.ShowsObjective(total);
            if (_objectiveGroup != null)
            {
                _objectiveGroup.SetActive(isVisible);
            }
            if (isVisible && _objectiveText != null)
            {
                _objectiveText.text = HudFormat.Objective(remaining, total);
            }
        }

        private void OnLivesChanged(int remaining, int max)
        {
            if (_livesText != null)
            {
                _livesText.text = HudFormat.Lives(remaining, max);
            }
        }

        private void OnLevelCompleted()
        {
            if (_stageClearBanner == null)
            {
                return;
            }
            _isBannerShowing = true;
            _stageClearBanner.gameObject.SetActive(true);
        }

        private void HideBanner()
        {
            _isBannerShowing = false;
            if (_stageClearBanner != null)
            {
                _stageClearBanner.alpha = 0f;
                _stageClearBanner.gameObject.SetActive(false);
            }
        }

        private void ApplyBars()
        {
            if (_healthFill != null)
            {
                _healthFill.fillAmount = _healthShown;
            }
            if (_staminaFill != null)
            {
                _staminaFill.fillAmount = _staminaShown;
            }
            if (_kiFill != null)
            {
                _kiFill.fillAmount = _kiShown;
            }
        }
    }
}

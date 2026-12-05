using UnityEngine;
using UnityEngine.UI;

namespace SecretMission.UI
{
    /// <summary>
    /// Giữ chữ pixel (font Edo Pixel, 1 em = 8 px) và sprite UI <b>sắc nét</b> ở mọi độ phân giải.
    /// <para>
    /// <c>CanvasScaler.ScaleWithScreenSize</c> cho hệ số lẻ (vd. Game view 1567×881 → ×3.26): mỗi pixel font thành
    /// 3 hoặc 4 pixel màn hình xen kẽ, chữ méo, nhòe, trông "ít pixel". Component này đổi Canvas sang
    /// <c>ConstantPixelSize</c> với hệ số <b>nguyên</b> = floor(min(rộng / 480, cao / 270)) — 1080p vẫn ×4 như cũ,
    /// 1440p ×5, 768p ×2 (UI nhỏ hơn chút nhưng sắc). Thêm vào đó ép texture font động về lọc <c>Point</c> (Unity mặc định
    /// Bilinear → viền chữ mờ) và áp lại mỗi khi Unity dựng lại atlas font.
    /// </para>
    /// <c>HudSetup.CreateCanvas</c> gắn sẵn cho mọi canvas (HUD, Pause, Game Over, Main Menu) — Build All Stages là đủ.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class PixelCanvasScaler : MonoBehaviour
    {
        // 2. Serialized fields
        [Tooltip("Khung tham chiếu UI (pixel art). Hệ số = số nguyên lớn nhất mà khung này còn vừa màn hình.")]
        [SerializeField] private Vector2 _referenceResolution = new Vector2(480f, 270f);

        [Tooltip("Hệ số nhỏ nhất (cửa sổ nhỏ hơn khung tham chiếu vẫn ×1).")]
        [SerializeField, Min(1)] private int _minScale = 1;

        // 3. Private fields
        private CanvasScaler _scaler;
        private int _lastWidth = -1;
        private int _lastHeight = -1;

        // 4. Properties
        public int CurrentScale { get; private set; } = 1;

        // 6. Unity lifecycle
        private void Awake() => _scaler = GetComponent<CanvasScaler>();

        private void OnEnable()
        {
            _lastWidth = -1;
            Font.textureRebuilt += OnFontTextureRebuilt;
            ApplyPointFilterToFonts();
            Refresh();
        }

        private void Update() => Refresh();

        private void OnDisable() => Font.textureRebuilt -= OnFontTextureRebuilt;

        // 7. Public methods

        /// <summary>Hệ số nguyên lớn nhất để khung <paramref name="reference"/> vừa màn hình (tối thiểu <paramref name="minScale"/>).</summary>
        public static int IntegerScale(int screenWidth, int screenHeight, Vector2 reference, int minScale = 1)
        {
            if (reference.x <= 0f || reference.y <= 0f)
            {
                return Mathf.Max(1, minScale);
            }
            float fit = Mathf.Min(screenWidth / reference.x, screenHeight / reference.y);
            return Mathf.Max(Mathf.Max(1, minScale), Mathf.FloorToInt(fit + 0.0001f));
        }

        // 8. Private methods
        private void Refresh()
        {
            if (_scaler == null)
            {
                _scaler = GetComponent<CanvasScaler>();
            }
            if (Screen.width == _lastWidth && Screen.height == _lastHeight)
            {
                return;
            }
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            CurrentScale = IntegerScale(_lastWidth, _lastHeight, _referenceResolution, _minScale);
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.scaleFactor = CurrentScale;
        }

        private void OnFontTextureRebuilt(Font font) => ApplyPointFilter(font);

        private void ApplyPointFilterToFonts()
        {
            foreach (Text label in GetComponentsInChildren<Text>(true))
            {
                ApplyPointFilter(label.font);
            }
        }

        private static void ApplyPointFilter(Font font)
        {
            if (font != null && font.material != null && font.material.mainTexture != null)
            {
                font.material.mainTexture.filterMode = FilterMode.Point;
            }
        }
    }
}

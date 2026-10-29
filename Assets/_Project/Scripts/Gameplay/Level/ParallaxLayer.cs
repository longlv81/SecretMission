using UnityEngine;
using UnityEngine.Rendering;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Một lớp nền parallax (CLAUDE.md mục 5.2: <c>--- ENVIRONMENT ---/Parallax</c>).
    /// Hệ số 1 = dính theo camera (trời, trăng — xa vô tận), 0 = đứng yên như địa hình.
    /// Lặp ngang vô hạn: SpriteRenderer ở chế độ Tiled rộng 3 lần sprite, lớp được dời từng bước đúng
    /// một chiều rộng sprite để luôn phủ camera — hình nối liền nên mắt không thấy bước nhảy.
    /// Vị trí đặt sẵn của lớp trong scene là "điểm neo": khi camera ở đúng điểm đó, lớp nằm giữa màn hình.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("References")]
        [Tooltip("Để trống → dùng Camera.main.")]
        [SerializeField] private Camera _camera;

        [Header("Parallax")]
        [Tooltip("Theo trục X: 1 = đi cùng camera, 0 = đứng yên như địa hình.")]
        [Range(0f, 1f)] [SerializeField] private float _horizontalFactor = 0.5f;

        [Tooltip("Theo trục Y. Thường cao hơn trục X để nền không trượt khỏi màn hình khi nhảy/rơi.")]
        [Range(0f, 1f)] [SerializeField] private float _verticalFactor = 0.8f;

        [Tooltip("Trôi ngang liên tục (units/giây) — dùng cho mây.")]
        [SerializeField] private float _driftSpeed;

        [Tooltip("Làm tròn vị trí theo lưới pixel của sprite để nền không rung.")]
        [SerializeField] private bool _snapToPixelGrid = true;

        // 3. Private fields
        private Transform _cameraTransform;
        private Vector2 _anchor;
        private float _depth;
        private float _tileWidth;
        private float _pixelSize;
        private float _drift;

        // 6. Unity lifecycle
        private void Awake()
        {
            var spriteRenderer = GetComponent<SpriteRenderer>();
            _anchor = transform.position;
            _depth = transform.position.z;
            _tileWidth = spriteRenderer.sprite != null ? spriteRenderer.sprite.bounds.size.x : 0f;
            _pixelSize = spriteRenderer.sprite != null ? 1f / spriteRenderer.sprite.pixelsPerUnit : 0f;

            if (_camera == null)
            {
                _camera = Camera.main;
            }
            _cameraTransform = _camera != null ? _camera.transform : null;
        }

        // Cinemachine cập nhật camera trong LateUpdate; beginCameraRendering chạy sau mọi LateUpdate
        // nên lớp nền luôn bám đúng vị trí camera của frame này, không trễ 1 frame.
        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;

        private void Update()
        {
            if (_driftSpeed != 0f && _tileWidth > 0f)
            {
                _drift = Mathf.Repeat(_drift + _driftSpeed * Time.deltaTime, _tileWidth);
            }
        }

        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

        // 7. Public methods
        /// <summary>
        /// Vị trí lớp nền cho vị trí camera cho trước. Tách riêng (thuần toán) để test được ở EditMode.
        /// </summary>
        internal static Vector2 ComputePosition(Vector2 anchor, Vector2 cameraPosition, float horizontalFactor,
            float verticalFactor, float drift, float tileWidth, float pixelSize)
        {
            float x = anchor.x + (cameraPosition.x - anchor.x) * horizontalFactor + drift;
            float y = anchor.y + (cameraPosition.y - anchor.y) * verticalFactor;

            // Dời theo bội số chiều rộng sprite cho tới khi tâm lớp gần camera nhất → 3 ô Tiled luôn phủ kín.
            if (tileWidth > 0f)
            {
                x += Mathf.Round((cameraPosition.x - x) / tileWidth) * tileWidth;
            }

            if (pixelSize > 0f)
            {
                x = Mathf.Round(x / pixelSize) * pixelSize;
                y = Mathf.Round(y / pixelSize) * pixelSize;
            }
            return new Vector2(x, y);
        }

        // 8. Private methods
        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            if (renderingCamera != _camera || _cameraTransform == null)
            {
                return;
            }

            Vector2 position = ComputePosition(_anchor, _cameraTransform.position, _horizontalFactor, _verticalFactor,
                _drift, _tileWidth, _snapToPixelGrid ? _pixelSize : 0f);
            transform.position = new Vector3(position.x, position.y, _depth);
        }
    }
}

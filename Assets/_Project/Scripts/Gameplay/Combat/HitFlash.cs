using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Flash trắng khi trúng đòn (Phase 2.3): mỗi lần <see cref="Health"/> nhận đòn (kể cả đòn bị poise "nuốt"),
    /// mọi SpriteRenderer con đổi sang material <c>SecretMission/Sprite Hit Flash</c> — vẽ hình bóng sprite một màu —
    /// trong <see cref="_flashTime"/> giây rồi trả material cũ. Đếm bằng thời gian thật để flash vẫn hiện trong lúc
    /// Hit-Stop (timeScale ≈ 0). Màu flash đi qua <c>SpriteRenderer.color</c> (shader lấy màu đỉnh làm màu bóng).
    /// Đặt trên root (cùng Health). Player / Enemy controller tự gắn nếu prefab thiếu; menu Setup Combat (2.1) lưu
    /// vào prefab kèm tham chiếu shader (để shader không bị loại khỏi bản build).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class HitFlash : MonoBehaviour
    {
        // 1. Constants
        public const string ShaderName = "SecretMission/Sprite Hit Flash";

        // 2. Serialized fields
        [Tooltip("Shader vẽ bóng một màu. Để trống sẽ tìm theo tên (chỉ chắc chắn có trong Editor).")]
        [SerializeField] private Shader _flashShader;

        [Tooltip("Thời gian flash (s, thời gian thật).")]
        [SerializeField, Min(0f)] private float _flashTime = 0.08f;

        [SerializeField] private Color _flashColor = Color.white;

        // 3. Private fields
        /// <summary>Một material dùng chung cho mọi đối tượng (màu nằm ở SpriteRenderer.color nên không cần bản riêng).</summary>
        private static Material _sharedFlashMaterial;
        private static bool _hasWarnedMissingShader;

        private Health _health;
        private SpriteRenderer[] _renderers;
        private Material[] _originalMaterials;
        private Color[] _originalColors;
        private float _timer;

        // 4. Properties
        public bool IsFlashing => _timer > 0f;

        // 6. Unity lifecycle
        private void Awake()
        {
            _health = GetComponent<Health>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _originalMaterials = new Material[_renderers.Length];
            _originalColors = new Color[_renderers.Length];
        }

        private void OnEnable() => _health.Damaged += OnDamaged;

        private void Update()
        {
            if (!IsFlashing)
            {
                return;
            }
            _timer -= Time.unscaledDeltaTime;
            if (_timer <= 0f)
            {
                Restore();
            }
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            Restore();
        }

        // 7. Public methods
        /// <summary>Flash ngay (vd. Ninja hồi sinh, vật phẩm nhặt được). Đang flash thì kéo dài lại từ đầu.</summary>
        public void Flash() => Flash(_flashTime);

        public void Flash(float duration)
        {
            Material material = GetFlashMaterial();
            if (material == null || duration <= 0f)
            {
                return;
            }

            if (!IsFlashing)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    SpriteRenderer spriteRenderer = _renderers[i];
                    if (spriteRenderer == null)
                    {
                        continue;
                    }
                    _originalMaterials[i] = spriteRenderer.sharedMaterial;
                    _originalColors[i] = spriteRenderer.color;
                    spriteRenderer.sharedMaterial = material;
                    // Giữ alpha gốc (vd. đang mờ dần) — chỉ đổi màu.
                    spriteRenderer.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _originalColors[i].a);
                }
            }
            _timer = Mathf.Max(_timer, duration);
        }

        // 8. Private methods
        private void OnDamaged(DamageInfo info, HitReaction reaction)
        {
            // Đỡ đòn không phải "trúng" — không nháy trắng, để người chơi đọc được là bị đỡ.
            if (reaction != HitReaction.Blocked)
            {
                Flash();
            }
        }

        private void Restore()
        {
            if (!IsFlashing && _timer == 0f)
            {
                return;
            }
            _timer = 0f;
            for (int i = 0; i < _renderers.Length; i++)
            {
                SpriteRenderer spriteRenderer = _renderers[i];
                if (spriteRenderer == null || _originalMaterials[i] == null)
                {
                    continue;
                }
                spriteRenderer.sharedMaterial = _originalMaterials[i];
                // Animation có thể đã đổi alpha trong lúc flash — giữ alpha hiện tại, trả lại sắc gốc.
                Color original = _originalColors[i];
                spriteRenderer.color = new Color(original.r, original.g, original.b, spriteRenderer.color.a);
                _originalMaterials[i] = null;
            }
        }

        private Material GetFlashMaterial()
        {
            if (_sharedFlashMaterial != null)
            {
                return _sharedFlashMaterial;
            }

            Shader shader = _flashShader != null ? _flashShader : Shader.Find(ShaderName);
            if (shader == null)
            {
                if (!_hasWarnedMissingShader)
                {
                    _hasWarnedMissingShader = true;
                    GameLog.Warning($"[HitFlash] Không tìm thấy shader '{ShaderName}' — không có flash trắng. " +
                        "Chạy SecretMission ▸ Setup ▸ Setup Combat (2.1) để gán shader vào prefab.", this);
                }
                return null;
            }
            _sharedFlashMaterial = new Material(shader) { name = "HitFlash (Runtime)" };
            return _sharedFlashMaterial;
        }
    }
}

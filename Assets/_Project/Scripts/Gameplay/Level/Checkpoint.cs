using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Checkpoint đền nhỏ (hokora): người chơi đi qua → trở thành điểm hồi sinh, đèn lồng sáng lên.
    /// Collider trigger đặt trên layer Interactable (chỉ va chạm Player — CLAUDE.md 3.6).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Checkpoint : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("References")]
        [SerializeField] private StageRespawner _respawner;

        [Tooltip("Đèn lồng đổi màu khi checkpoint được kích hoạt (để trống nếu chưa có art).")]
        [SerializeField] private SpriteRenderer _lantern;

        [Header("Visual")]
        [SerializeField] private Color _unlitColor = new Color(0.35f, 0.3f, 0.28f);
        [SerializeField] private Color _litColor = new Color(1f, 0.72f, 0.3f);

        // 4. Properties
        public bool IsActive => _respawner != null && _respawner.CurrentPoint == transform;

        // 6. Unity lifecycle
        private void OnEnable()
        {
            if (_respawner != null)
            {
                _respawner.RespawnPointChanged += OnRespawnPointChanged;
            }
            RefreshLantern();
        }

        private void OnDisable()
        {
            if (_respawner != null)
            {
                _respawner.RespawnPointChanged -= OnRespawnPointChanged;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (_respawner == null || body == null || body.gameObject.layer != GameLayers.Player)
            {
                return;
            }
            _respawner.SetRespawnPoint(transform);
        }

        // 8. Private methods
        private void OnRespawnPointChanged(Transform point) => RefreshLantern();

        private void RefreshLantern()
        {
            if (_lantern != null)
            {
                _lantern.color = IsActive ? _litColor : _unlitColor;
            }
        }
    }
}

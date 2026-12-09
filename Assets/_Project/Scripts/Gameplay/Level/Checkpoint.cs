using System.Collections.Generic;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Checkpoint đền nhỏ (hokora): người chơi đi qua → trở thành điểm hồi sinh, đèn lồng sáng lên.
    /// Collider trigger đặt trên layer Interactable (chỉ va chạm Player — CLAUDE.md 3.6).
    /// <see cref="Id"/> là khóa ghi vào file save (<see cref="StageProgress"/>) — giữ ổn định giữa các lần build scene.
    /// Đứng gần đền thì Ki của Ninja hồi liên tục — Player hỏi <see cref="AnyWithin"/> (không cần trigger riêng).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Checkpoint : MonoBehaviour
    {
        // 1. Static
        private static readonly List<Checkpoint> Enabled = new();

        // 2. Serialized fields
        [Header("Save")]
        [Tooltip("Id trong file save. Để trống = dùng tên GameObject (vd. Checkpoint_Hokora_01).")]
        [SerializeField] private string _checkpointId = string.Empty;

        [Header("References")]
        [SerializeField] private StageRespawner _respawner;

        [Tooltip("Đèn lồng đổi màu khi checkpoint được kích hoạt (để trống nếu chưa có art).")]
        [SerializeField] private SpriteRenderer _lantern;

        [Tooltip("Đèn (vd. Light2D) chỉ bật khi checkpoint đang là điểm hồi sinh (để trống nếu không cần).")]
        [SerializeField] private Behaviour _lanternLight;

        [Header("Visual")]
        [SerializeField] private Color _unlitColor = new Color(0.35f, 0.3f, 0.28f);
        [SerializeField] private Color _litColor = new Color(1f, 0.72f, 0.3f);

        // 4. Properties
        public string Id => string.IsNullOrEmpty(_checkpointId) ? name : _checkpointId;

        public bool IsActive => _respawner != null && _respawner.CurrentPoint == transform;

        // 6. Unity lifecycle
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Enabled.Clear();

        private void OnEnable()
        {
            Enabled.Add(this);
            if (_respawner != null)
            {
                _respawner.RespawnPointChanged += OnRespawnPointChanged;
            }
            RefreshLantern();
        }

        private void OnDisable()
        {
            Enabled.Remove(this);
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

        // 7. Public methods
        /// <summary>Có đền checkpoint nào (đang bật) cách <paramref name="point"/> không quá <paramref name="radius"/>.</summary>
        public static bool AnyWithin(Vector2 point, float radius)
        {
            if (radius <= 0f)
            {
                return false;
            }
            float radiusSqr = radius * radius;
            for (int i = 0; i < Enabled.Count; i++)
            {
                if (((Vector2)Enabled[i].transform.position - point).sqrMagnitude <= radiusSqr)
                {
                    return true;
                }
            }
            return false;
        }

        // 8. Private methods
        private void OnRespawnPointChanged(Transform point) => RefreshLantern();

        private void RefreshLantern()
        {
            if (_lantern != null)
            {
                _lantern.color = IsActive ? _litColor : _unlitColor;
            }
            if (_lanternLight != null)
            {
                _lanternLight.enabled = IsActive;
            }
        }
    }
}

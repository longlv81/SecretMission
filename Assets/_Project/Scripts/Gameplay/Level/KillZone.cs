using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Vùng đáy hố / hào: người chơi rơi vào → đưa về checkpoint gần nhất (<see cref="StageRespawner"/>).
    /// Collider trigger trên layer Trap (chỉ va chạm Player — CLAUDE.md 3.6).
    /// Khi có hệ thống chết/hồi sinh (roadmap 2.5) có thể trừ máu ở đây thay vì chỉ dịch chuyển.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class KillZone : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("References")]
        [SerializeField] private StageRespawner _respawner;

        // 6. Unity lifecycle
        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (_respawner == null || body == null || body.gameObject.layer != GameLayers.Player)
            {
                return;
            }
            _respawner.Respawn(body);
        }
    }
}

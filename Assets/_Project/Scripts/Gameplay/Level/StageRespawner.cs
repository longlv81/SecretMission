using System;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Giữ điểm hồi sinh hiện tại của màn: ban đầu là PlayerSpawn, đổi khi người chơi chạm <see cref="Checkpoint"/>.
    /// <see cref="KillZone"/> gọi <see cref="Respawn"/> khi người chơi rơi xuống hố/hào.
    /// Không phải Singleton (CLAUDE.md 3.2) — Checkpoint/KillZone tham chiếu qua Inspector.
    /// Chết & hồi sinh đầy đủ (roadmap 2.5) sẽ dùng chung điểm này.
    /// </summary>
    public sealed class StageRespawner : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("References")]
        [Tooltip("Điểm hồi sinh khi chưa chạm checkpoint nào (thường là PlayerSpawn).")]
        [SerializeField] private Transform _initialPoint;

        // 3. Private fields
        private Transform _currentPoint;

        // 4. Properties
        public Transform CurrentPoint => _currentPoint != null ? _currentPoint : _initialPoint;

        public Vector2 RespawnPosition => CurrentPoint != null ? (Vector2)CurrentPoint.position : (Vector2)transform.position;

        // 5. Events
        /// <summary>Bắn khi checkpoint mới được ghi nhận (HUD/âm thanh "đã lưu").</summary>
        public event Action<Transform> RespawnPointChanged;

        /// <summary>Bắn sau khi đưa người chơi về điểm hồi sinh.</summary>
        public event Action Respawned;

        // 7. Public methods

        /// <returns>true nếu đây là điểm mới (chưa phải điểm hiện tại).</returns>
        public bool SetRespawnPoint(Transform point)
        {
            if (point == null || point == CurrentPoint)
            {
                return false;
            }
            _currentPoint = point;
            RespawnPointChanged?.Invoke(point);
            return true;
        }

        /// <summary>Dịch chuyển thân người chơi về điểm hồi sinh và triệt tiêu vận tốc rơi.</summary>
        public void Respawn(Rigidbody2D body)
        {
            if (body == null)
            {
                return;
            }
            Vector2 position = RespawnPosition;
            body.linearVelocity = Vector2.zero;
            body.position = position;
            body.transform.position = position;
            Respawned?.Invoke();
        }
    }
}

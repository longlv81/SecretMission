using System;
using System.Collections;
using SecretMission.Core.Events;
using SecretMission.Gameplay.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Giữ điểm hồi sinh hiện tại của màn: ban đầu là PlayerSpawn, đổi khi người chơi chạm <see cref="Checkpoint"/>.
    /// <see cref="KillZone"/> gọi <see cref="Respawn"/> khi người chơi rơi xuống hố/hào.
    /// Phase 2.5: Ninja tử trận (<see cref="PlayerController.Died"/>) → chờ <c>PlayerStatsSO.RespawnDelay</c> giây
    /// (thời gian thật) → dời về điểm hồi sinh → <see cref="PlayerController.Revive"/> (đầy máu, thể lực).
    /// Không phải Singleton (CLAUDE.md 3.2) — Checkpoint/KillZone tham chiếu qua Inspector.
    /// </summary>
    public sealed class StageRespawner : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("References")]
        [Tooltip("Điểm hồi sinh khi chưa chạm checkpoint nào (thường là PlayerSpawn).")]
        [SerializeField] private Transform _initialPoint;

        [Tooltip("Ninja của màn — tử trận thì hồi sinh tại đây. Để trống sẽ tự tìm trong scene.")]
        [SerializeField] private PlayerController _player;

        [Header("Event Channels (tùy chọn)")]
        [Tooltip("(còn lại, tối đa) số mạng — HUD 6.1. Tối đa 0 = vô hạn.")]
        [SerializeField] private IntIntEventChannelSO _livesChangedChannel;

        [Tooltip("Hết mạng — màn Game Over 6.3.")]
        [SerializeField] private VoidEventChannelSO _gameOverChannel;

        // 3. Private fields
        private Transform _currentPoint;
        private Coroutine _deathRespawn;
        private LifeCounter _lives = new LifeCounter(0);

        // 4. Properties
        public Transform CurrentPoint => _currentPoint != null ? _currentPoint : _initialPoint;

        public Vector2 RespawnPosition => CurrentPoint != null ? (Vector2)CurrentPoint.position : (Vector2)transform.position;

        // 5. Events
        /// <summary>Bắn khi checkpoint mới được ghi nhận (HUD/âm thanh "đã lưu").</summary>
        public event Action<Transform> RespawnPointChanged;

        /// <summary>Bắn sau khi đưa người chơi về điểm hồi sinh.</summary>
        public event Action Respawned;

        /// <summary>(còn lại, tối đa) — bắn lúc vào màn và mỗi lần mất mạng.</summary>
        public event Action<int, int> LivesChanged;

        /// <summary>Tử trận khi đã hết mạng — không hồi sinh nữa.</summary>
        public event Action GameOver;

        public int LivesRemaining => _lives.Remaining;

        public bool IsGameOver { get; private set; }

        // 6. Unity lifecycle
        private void Awake()
        {
            if (_player == null)
            {
                _player = FindAnyObjectByType<PlayerController>();
            }
        }

        private void Start()
        {
            _lives = new LifeCounter(_player != null && _player.Stats != null ? _player.Stats.LivesPerStage : 0);
            RaiseLivesChanged();
        }

        private void OnEnable()
        {
            if (_player != null)
            {
                _player.Died += OnPlayerDied;
            }
        }

        private void OnDisable()
        {
            if (_player != null)
            {
                _player.Died -= OnPlayerDied;
            }
            if (_deathRespawn != null)
            {
                StopCoroutine(_deathRespawn);
                _deathRespawn = null;
            }
        }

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

        /// <summary>
        /// Dịch chuyển thân người chơi về điểm hồi sinh, triệt tiêu vận tốc rơi và báo Cinemachine để camera nhảy thẳng
        /// tới chỗ mới thay vì lia dọc cả màn.
        /// </summary>
        public void Respawn(Rigidbody2D body)
        {
            if (body == null)
            {
                return;
            }
            Vector3 before = body.transform.position;
            Vector2 position = RespawnPosition;
            body.linearVelocity = Vector2.zero;
            body.position = position;
            body.transform.position = position;
            CinemachineCore.OnTargetObjectWarped(body.transform, body.transform.position - before);
            Respawned?.Invoke();
        }

        // 8. Private methods
        private void OnPlayerDied()
        {
            bool canRespawn = _lives.LoseLife();
            RaiseLivesChanged();
            if (!canRespawn)
            {
                IsGameOver = true;
                GameOver?.Invoke();
                if (_gameOverChannel != null)
                {
                    _gameOverChannel.Raise();
                }
                return;
            }
            if (_deathRespawn != null)
            {
                StopCoroutine(_deathRespawn);
            }
            _deathRespawn = StartCoroutine(RespawnAfterDeath());
        }

        private void RaiseLivesChanged()
        {
            LivesChanged?.Invoke(_lives.Remaining, _lives.Max);
            if (_livesChangedChannel != null)
            {
                _livesChangedChannel.Raise(_lives.Remaining, _lives.Max);
            }
        }

        private IEnumerator RespawnAfterDeath()
        {
            // Thời gian thật: Hit-Stop của đòn kết liễu không làm chậm màn hồi sinh.
            yield return new WaitForSecondsRealtime(_player.Stats.RespawnDelay);
            _deathRespawn = null;
            if (_player == null || !_player.IsDead)
            {
                yield break;
            }
            Respawn(_player.GetComponent<Rigidbody2D>());
            _player.Revive();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Core.Events;
using SecretMission.Data;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Spawning
{
    /// <summary>Khi nào spawner bắt đầu đợt đầu tiên.</summary>
    public enum SpawnActivation
    {
        /// <summary>Ngay khi vào màn.</summary>
        OnStart,

        /// <summary>Khi Ninja bước vào trigger của spawner (collider isTrigger trên cùng GameObject, layer Interactable).</summary>
        OnPlayerEnter,

        /// <summary>Code khác gọi <see cref="EnemySpawner.Activate"/> (cổng mở, sự kiện kịch bản...).</summary>
        Manual,
    }

    [Serializable]
    public struct SpawnEntry
    {
        [Tooltip("Loại địch (cần gán Prefab ở mục Spawning của EnemyDataSO).")]
        public EnemyDataSO Enemy;

        [Min(0)] public int Count;
    }

    [Serializable]
    public sealed class SpawnWave
    {
        [Tooltip("Chờ bấy nhiêu giây trước khi đợt này bắt đầu sinh (s).")]
        [Min(0f)] public float DelayBefore = 0.5f;

        public SpawnEntry[] Entries = Array.Empty<SpawnEntry>();

        public int TotalCount
        {
            get
            {
                int total = 0;
                if (Entries == null)
                {
                    return total;
                }
                foreach (SpawnEntry entry in Entries)
                {
                    total += Mathf.Max(0, entry.Count);
                }
                return total;
            }
        }
    }

    /// <summary>
    /// Sinh kẻ địch theo đợt (Phase 3.5) qua <see cref="EnemyFactory"/>: mỗi đợt sinh lần lượt từng con, cách nhau
    /// <see cref="_spawnInterval"/>, xoay vòng qua các điểm sinh; giết hết đợt này mới sang đợt sau. Địch sinh ra quay
    /// mặt về phía spawner (giữa đấu trường) và báo động ngay nếu <see cref="_alertOnSpawn"/> — dùng cho phòng phục kích
    /// / màn Purge. Xong mọi đợt → <see cref="Cleared"/> (+ kênh <see cref="_clearedChannel"/>) để cổng / LevelManager mở khóa.
    /// Tiến trình đếm ở <see cref="WaveProgress"/>.
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("Waves")]
        [SerializeField] private SpawnWave[] _waves = Array.Empty<SpawnWave>();

        [Tooltip("Điểm sinh (Transform rỗng). Để trống = sinh tại chính spawner.")]
        [SerializeField] private Transform[] _spawnPoints = Array.Empty<Transform>();

        [Tooltip("Thời gian giữa hai con trong cùng một đợt (s).")]
        [SerializeField, Min(0f)] private float _spawnInterval = 0.4f;

        [SerializeField] private SpawnActivation _activation = SpawnActivation.OnPlayerEnter;

        [Tooltip("Địch sinh ra đã ở trạng thái truy đuổi (biết Ninja ở đâu) thay vì tuần tra.")]
        [SerializeField] private bool _alertOnSpawn = true;

        [Tooltip("Cha của địch sinh ra trong Hierarchy. Để trống = con của spawner.")]
        [SerializeField] private Transform _enemyParent;

        [Header("Event Channels (tùy chọn)")]
        [Tooltip("Bắn mỗi khi một con do spawner này sinh ra bị giết (vd. OnEnemyKilled cho màn Purge / HUD).")]
        [SerializeField] private VoidEventChannelSO _enemyKilledChannel;

        [Tooltip("Bắn khi xong mọi đợt.")]
        [SerializeField] private VoidEventChannelSO _clearedChannel;

        // 3. Private fields
        private readonly List<EnemyController> _alive = new();
        private WaveProgress _progress;
        private Coroutine _routine;
        private int _nextSpawnPoint;
        private Transform _player;

        // 4. Properties
        public bool IsActive => _routine != null;

        public bool IsCleared => _progress != null && _progress.IsAllCleared && _routine == null;

        public WaveProgress Progress => _progress;

        // 5. Events
        /// <summary>Đợt (chỉ số từ 0) bắt đầu sinh.</summary>
        public event Action<int> WaveStarted;

        public event Action<EnemyController> EnemySpawned;

        public event Action<EnemyController> EnemyKilled;

        /// <summary>Xong mọi đợt.</summary>
        public event Action Cleared;

        // 6. Unity lifecycle
        private void Start()
        {
            if (_activation == SpawnActivation.OnStart)
            {
                Activate();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activation != SpawnActivation.OnPlayerEnter || _progress != null)
            {
                return;
            }
            Rigidbody2D body = other.attachedRigidbody;
            if (body != null && body.TryGetComponent(out PlayerController player))
            {
                _player = player.transform;
                Activate();
            }
        }

        private void OnDisable()
        {
            foreach (EnemyController enemy in _alive)
            {
                if (enemy != null)
                {
                    enemy.Died -= OnEnemyDied;
                }
            }
            _alive.Clear();
            _routine = null;
        }

        // 7. Public methods
        /// <summary>Bắt đầu đợt đầu tiên. Gọi lần hai không có tác dụng.</summary>
        public void Activate()
        {
            if (_progress != null || !isActiveAndEnabled)
            {
                return;
            }
            var sizes = new int[_waves.Length];
            for (int i = 0; i < _waves.Length; i++)
            {
                sizes[i] = _waves[i] != null ? _waves[i].TotalCount : 0;
            }
            if (_player == null)
            {
                // Chỉ tìm một lần lúc kích hoạt (không phải mỗi frame).
                PlayerController player = FindAnyObjectByType<PlayerController>();
                _player = player != null ? player.transform : null;
            }
            _progress = new WaveProgress(sizes);
            _routine = StartCoroutine(RunWaves());
        }

        // 8. Private methods
        private IEnumerator RunWaves()
        {
            while (_progress.StartNextWave())
            {
                SpawnWave wave = _waves[_progress.CurrentWave];
                if (wave.DelayBefore > 0f)
                {
                    yield return new WaitForSeconds(wave.DelayBefore);
                }
                WaveStarted?.Invoke(_progress.CurrentWave);

                bool isFirst = true;
                foreach (SpawnEntry entry in wave.Entries)
                {
                    for (int i = 0; i < entry.Count; i++)
                    {
                        if (!isFirst && _spawnInterval > 0f)
                        {
                            yield return new WaitForSeconds(_spawnInterval);
                        }
                        isFirst = false;
                        Spawn(entry.Enemy);
                    }
                }

                while (!_progress.IsWaveCleared)
                {
                    yield return null;
                }
            }

            _routine = null;
            GameLog.Info($"[EnemySpawner] {name}: xong {_progress.WaveCount} đợt, hạ {_progress.TotalKilled} địch.", this);
            Cleared?.Invoke();
            if (_clearedChannel != null)
            {
                _clearedChannel.Raise();
            }
        }

        private void Spawn(EnemyDataSO data)
        {
            Vector2 position = NextSpawnPosition();
            int facing = position.x <= transform.position.x ? 1 : -1;
            Transform parent = _enemyParent != null ? _enemyParent : transform;
            EnemyController enemy = EnemyFactory.Create(data, position, facing, parent);
            if (enemy == null)
            {
                _progress.NotifySpawnFailed();
                return;
            }

            _progress.NotifySpawned();
            _alive.Add(enemy);
            enemy.Died += OnEnemyDied;
            if (_alertOnSpawn && enemy.enabled)
            {
                enemy.AlertTo(_player != null ? _player.position : transform.position);
            }
            EnemySpawned?.Invoke(enemy);
        }

        private Vector2 NextSpawnPosition()
        {
            for (int attempt = 0; attempt < _spawnPoints.Length; attempt++)
            {
                Transform point = _spawnPoints[_nextSpawnPoint];
                _nextSpawnPoint = (_nextSpawnPoint + 1) % _spawnPoints.Length;
                if (point != null)
                {
                    return point.position;
                }
            }
            return transform.position;
        }

        private void OnEnemyDied(EnemyController enemy)
        {
            enemy.Died -= OnEnemyDied;
            _alive.Remove(enemy);
            _progress.NotifyKilled();
            EnemyKilled?.Invoke(enemy);
            if (_enemyKilledChannel != null)
            {
                _enemyKilledChannel.Raise();
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
            foreach (Transform point in _spawnPoints)
            {
                if (point != null)
                {
                    Gizmos.DrawWireSphere(point.position, 0.35f);
                    Gizmos.DrawLine(transform.position, point.position);
                }
            }
        }
#endif
    }
}

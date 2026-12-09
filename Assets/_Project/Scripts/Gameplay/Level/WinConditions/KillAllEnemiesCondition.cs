using System;
using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Gameplay.Enemies;
using SecretMission.Gameplay.Enemies.Spawning;
using UnityEngine;

namespace SecretMission.Gameplay.Level.WinConditions
{
    /// <summary>
    /// Loại 2 — Purge (Phase 4.3): cổng ra bị niêm phong tới khi diệt hết kẻ địch — cả địch đặt sẵn lẫn địch do mọi
    /// <see cref="EnemySpawner"/> trong màn sinh ra (spawner chưa xong đợt cuối vẫn tính là "còn địch"). Sạch bóng địch →
    /// mở khóa cổng; người chơi bước qua cổng → qua màn. Không có cổng thì qua màn ngay khi diệt hết.
    /// Tiến độ (còn lại, tổng) bắn qua <see cref="ProgressChanged"/> cho HUD 6.1.
    /// </summary>
    public sealed class KillAllEnemiesCondition : IWinCondition
    {
        private readonly PurgeTally _tally = new();
        private readonly List<EnemyController> _tracked = new();
        private readonly List<EnemySpawner> _spawners = new();
        private ExitGate _gate;
        private bool _isCleared;

        public event Action Completed;

        public event Action<int, int> ProgressChanged;

        public bool IsCompleted { get; private set; }

        public int Remaining => _tally.Alive;

        public int Total => _tally.Total;

        public void Initialize(LevelContext context)
        {
            _gate = context.ExitGate;
            if (_gate != null)
            {
                _gate.Lock();
                _gate.PlayerEntered += OnPlayerEnteredGate;
            }

            foreach (EnemyController enemy in context.Enemies)
            {
                Track(enemy);
            }
            foreach (EnemySpawner spawner in context.Spawners)
            {
                if (spawner == null || spawner.IsCleared)
                {
                    continue;
                }
                _spawners.Add(spawner);
                _tally.OpenSpawner();
                spawner.EnemySpawned += Track;
                spawner.Cleared += OnSpawnerCleared;
            }

            RaiseProgress();
            CheckCleared();
        }

        public void Dispose()
        {
            foreach (EnemyController enemy in _tracked)
            {
                if (enemy != null)
                {
                    enemy.Died -= OnEnemyDied;
                }
            }
            _tracked.Clear();
            foreach (EnemySpawner spawner in _spawners)
            {
                if (spawner != null)
                {
                    spawner.EnemySpawned -= Track;
                    spawner.Cleared -= OnSpawnerCleared;
                }
            }
            _spawners.Clear();
            if (_gate != null)
            {
                _gate.PlayerEntered -= OnPlayerEnteredGate;
                _gate = null;
            }
        }

        private void Track(EnemyController enemy)
        {
            if (enemy == null || enemy.IsDead || _tracked.Contains(enemy))
            {
                return;
            }
            _tracked.Add(enemy);
            _tally.AddEnemy();
            enemy.Died += OnEnemyDied;
            RaiseProgress();
        }

        private void OnEnemyDied(EnemyController enemy)
        {
            enemy.Died -= OnEnemyDied;
            _tracked.Remove(enemy);
            _tally.RemoveEnemy();
            RaiseProgress();
            CheckCleared();
        }

        private void OnSpawnerCleared()
        {
            _tally.CloseSpawner();
            CheckCleared();
        }

        private void CheckCleared()
        {
            if (_isCleared || !_tally.IsCleared)
            {
                return;
            }
            _isCleared = true;
            GameLog.Info($"[Purge] Sạch bóng địch ({_tally.Killed}/{_tally.Total}) — cổng ra mở khóa.");
            if (_gate == null)
            {
                Complete();
                return;
            }
            // Mở khóa xong người chơi vẫn phải đứng trong cổng bấm Lên (ExitGate) mới qua màn.
            _gate.Unlock();
        }

        private void OnPlayerEnteredGate(Rigidbody2D player)
        {
            if (_isCleared)
            {
                Complete();
            }
        }

        private void Complete()
        {
            if (IsCompleted)
            {
                return;
            }
            IsCompleted = true;
            Completed?.Invoke();
        }

        private void RaiseProgress() => ProgressChanged?.Invoke(_tally.Alive, _tally.Total);
    }
}

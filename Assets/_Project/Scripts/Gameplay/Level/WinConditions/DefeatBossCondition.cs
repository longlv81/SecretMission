using System;
using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Gameplay.Enemies.Bosses;
using UnityEngine;

namespace SecretMission.Gameplay.Level.WinConditions
{
    /// <summary>
    /// Màn Boss (Phase 5.6): cổng ra bị niêm phong tới khi mọi <see cref="IBoss"/> trong màn bị hạ → bùa cháy, cổng mở;
    /// người chơi đứng trong cổng bấm Lên → qua màn. Không có cổng thì qua màn ngay khi hạ boss. Màn không có boss nào
    /// (đặt nhầm loại) thì mở cổng ngay để không kẹt người chơi. Tiến độ (boss còn lại, tổng) qua
    /// <see cref="ProgressChanged"/> chỉ bắn (0, 0) — HUD dùng thanh máu boss riêng, không hiện ô đếm địch.
    /// </summary>
    public sealed class DefeatBossCondition : IWinCondition
    {
        private readonly List<IBoss> _remaining = new();
        private ExitGate _gate;
        private bool _isCleared;

        public event Action Completed;

        public event Action<int, int> ProgressChanged;

        public bool IsCompleted { get; private set; }

        public int Remaining => _remaining.Count;

        public void Initialize(LevelContext context)
        {
            _gate = context.ExitGate;
            if (_gate != null)
            {
                _gate.Lock();
                _gate.PlayerEntered += OnPlayerEnteredGate;
            }
            foreach (IBoss boss in context.Bosses)
            {
                if (boss == null || boss.IsDefeated || _remaining.Contains(boss))
                {
                    continue;
                }
                _remaining.Add(boss);
                boss.Defeated += OnBossDefeated;
            }
            if (_remaining.Count == 0)
            {
                GameLog.Warning("[Boss] Màn Boss không có boss nào trong scene — mở cổng ngay.");
            }
            ProgressChanged?.Invoke(0, 0);
            CheckCleared();
        }

        public void Dispose()
        {
            foreach (IBoss boss in _remaining)
            {
                if (boss != null)
                {
                    boss.Defeated -= OnBossDefeated;
                }
            }
            _remaining.Clear();
            if (_gate != null)
            {
                _gate.PlayerEntered -= OnPlayerEnteredGate;
                _gate = null;
            }
        }

        private void OnBossDefeated(IBoss boss)
        {
            boss.Defeated -= OnBossDefeated;
            _remaining.Remove(boss);
            CheckCleared();
        }

        private void CheckCleared()
        {
            if (_isCleared || _remaining.Count > 0)
            {
                return;
            }
            _isCleared = true;
            GameLog.Info("[Boss] Boss đã bị hạ — bùa niêm phong cháy, cổng ra mở.");
            if (_gate == null)
            {
                Complete();
                return;
            }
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
    }
}

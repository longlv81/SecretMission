using System;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Level.WinConditions
{
    /// <summary>
    /// Loại 1 — Journey (Phase 4.2): đi từ PlayerSpawn tới cổng ra (Torii / mật đạo). Cổng mở sẵn; người chơi bước vào
    /// cổng là qua màn.
    /// </summary>
    public sealed class ReachExitCondition : IWinCondition
    {
        private ExitGate _gate;

        public event Action Completed;

        // Journey không có tiến độ đếm được — giữ event cho đúng interface.
        public event Action<int, int> ProgressChanged
        {
            add { }
            remove { }
        }

        public bool IsCompleted { get; private set; }

        public void Initialize(LevelContext context)
        {
            _gate = context.ExitGate;
            if (_gate == null)
            {
                GameLog.Warning("[ReachExitCondition] Màn Journey không có ExitGate — không thể qua màn.");
                return;
            }
            _gate.Unlock();
            _gate.PlayerEntered += OnPlayerEntered;
        }

        public void Dispose()
        {
            if (_gate != null)
            {
                _gate.PlayerEntered -= OnPlayerEntered;
                _gate = null;
            }
        }

        private void OnPlayerEntered(Rigidbody2D player)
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

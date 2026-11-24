using System;

namespace SecretMission.Gameplay.Level.WinConditions
{
    /// <summary>
    /// Đếm cho màn Purge (thuần C# — test EditMode): số địch còn sống + số spawner chưa xong đợt cuối.
    /// Sạch bóng địch khi cả hai về 0. <see cref="Total"/> tăng dần khi spawner sinh thêm.
    /// </summary>
    public sealed class PurgeTally
    {
        public int Alive { get; private set; }

        public int Total { get; private set; }

        public int Killed { get; private set; }

        public int OpenSpawners { get; private set; }

        public bool IsCleared => Alive == 0 && OpenSpawners == 0;

        public void AddEnemy()
        {
            Alive++;
            Total++;
        }

        public void RemoveEnemy()
        {
            if (Alive <= 0)
            {
                throw new InvalidOperationException("Không còn địch nào để trừ.");
            }
            Alive--;
            Killed++;
        }

        public void OpenSpawner() => OpenSpawners++;

        public void CloseSpawner()
        {
            if (OpenSpawners <= 0)
            {
                throw new InvalidOperationException("Không còn spawner nào đang mở.");
            }
            OpenSpawners--;
        }
    }
}

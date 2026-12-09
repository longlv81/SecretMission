using System.Collections.Generic;
using SecretMission.Gameplay.Enemies;
using SecretMission.Gameplay.Enemies.Bosses;
using SecretMission.Gameplay.Enemies.Spawning;

namespace SecretMission.Gameplay.Level.WinConditions
{
    /// <summary>Những gì trong màn mà điều kiện thắng cần biết — <see cref="LevelManager"/> gom lúc vào màn.</summary>
    public sealed class LevelContext
    {
        public LevelContext(ExitGate exitGate, IReadOnlyList<EnemyController> enemies, IReadOnlyList<EnemySpawner> spawners,
            IReadOnlyList<IBoss> bosses = null)
        {
            Bosses = bosses ?? new List<IBoss>();
            ExitGate = exitGate;
            Enemies = enemies ?? new List<EnemyController>();
            Spawners = spawners ?? new List<EnemySpawner>();
        }

        /// <summary>Cổng ra (có thể null nếu màn chưa đặt cổng).</summary>
        public ExitGate ExitGate { get; }

        /// <summary>Kẻ địch đặt sẵn trong scene lúc vào màn.</summary>
        public IReadOnlyList<EnemyController> Enemies { get; }

        /// <summary>Spawner trong scene — địch chúng sinh ra cũng phải bị diệt ở màn Purge.</summary>
        public IReadOnlyList<EnemySpawner> Spawners { get; }

        /// <summary>Boss trong scene (màn Boss) — hạ hết thì cổng ra mở.</summary>
        public IReadOnlyList<IBoss> Bosses { get; }
    }
}

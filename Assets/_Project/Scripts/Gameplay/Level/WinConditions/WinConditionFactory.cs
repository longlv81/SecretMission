using System;
using SecretMission.Data;

namespace SecretMission.Gameplay.Level.WinConditions
{
    /// <summary>Tạo <see cref="IWinCondition"/> theo loại màn trong <see cref="LevelDataSO"/>.</summary>
    public static class WinConditionFactory
    {
        public static IWinCondition Create(LevelType type) => type switch
        {
            LevelType.Journey => new ReachExitCondition(),
            LevelType.Purge => new KillAllEnemiesCondition(),
            LevelType.Boss => new DefeatBossCondition(),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Loại màn chưa có điều kiện thắng."),
        };
    }
}

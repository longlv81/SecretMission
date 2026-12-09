using System;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Boss của màn (Kagemusha...). <c>LevelManager</c> gom mọi IBoss trong scene cho điều kiện thắng
    /// <c>DefeatBossCondition</c> — hạ hết boss thì cổng ra mở.
    /// </summary>
    public interface IBoss
    {
        /// <summary>Đã bị hạ (sau khi diễn xong cảnh tử trận).</summary>
        bool IsDefeated { get; }

        event Action<IBoss> Defeated;
    }
}

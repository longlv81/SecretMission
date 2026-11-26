namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// State của <c>Kagemusha_AC</c> (thân boss) — tên enum = tên state = tên clip bỏ tiền tố <c>Kagemusha_</c>.
    /// Sinh bởi <c>Tools/ArtGen/kagemusha_moveset.py</c>; thêm clip thì thêm giá trị ở đây.
    /// </summary>
    public enum KagemushaAnimation
    {
        ArmoredIdle,
        ArmoredWalk,
        HeavyCut1,
        HeavyCut2,
        WideSweep,
        Lunge,
        LungeRecover,
        LungeWhiff,
        JumpStompWindup,
        JumpStompRise,
        JumpStompFall,
        JumpStompLand,
        SmokeBomb,
        DecoyBurst,
        ArmorBreak,
        UnarmoredIdle,
        UnarmoredWalk,
        UnarmoredRun,
        FastCut1,
        FastCut2,
        FastSweep,
        RisingIai,
        SmokeTeleportOut,
        SmokeTeleportHidden,
        SmokeTeleportIn,
    }

    /// <summary>
    /// State của <c>Effects/KagemushaFX_AC</c> — hiệu ứng riêng (khói, bóng sàn, bụi dậm, kiếm gió). Aura và vệt lam của
    /// Tempest do curve trong clip thân điều khiển (con <c>PowerAura</c> / <c>SlashTrace</c>), không spawn qua pool.
    /// </summary>
    public enum KagemushaFxAnimation
    {
        SmokePuff,
        FloorShadow,
        StompDust,
        TeleportSmoke,
        WindSlash,
        WindImpact,
    }
}

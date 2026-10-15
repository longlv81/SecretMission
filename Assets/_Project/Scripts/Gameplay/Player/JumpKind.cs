namespace SecretMission.Gameplay.Player
{
    /// <summary>Kết quả xử lý một lần bấm Jump.</summary>
    public enum JumpKind
    {
        /// <summary>Không nhảy được (chưa bấm, hoặc đang trên không và đã hết lượt nhảy).</summary>
        None,

        /// <summary>Nhảy từ mặt đất — kể cả trong Coyote Time sau khi rời mép.</summary>
        Ground,

        /// <summary>Nhảy trên không (Double Jump).</summary>
        Air,
    }
}

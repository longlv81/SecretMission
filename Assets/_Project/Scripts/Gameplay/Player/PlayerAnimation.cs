namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Danh sách animation của Ninja tóc trắng. Tên enum = tên state trong <c>Player_AC.controller</c>
    /// = hậu tố sheet <c>Player_Ninja_&lt;Name&gt;.png</c>. Đổi tên ở đây thì chạy lại
    /// menu SecretMission ▸ Setup ▸ Build Player Animations (5.1).
    /// <c>Attack1…Attack5</c> phải liên tiếp — combo phát <c>Attack1 + (step - 1)</c>.
    /// </summary>
    public enum PlayerAnimation
    {
        Idle,
        Run,
        Jump,
        DoubleJump,
        Fall,
        Dash,
        Attack1,
        Attack2,
        Attack3,
        Attack4,
        Attack5,

        /// <summary>Tra kiếm vào bao khi combo dừng ở đòn 1–4 (đòn 5 tự kết thúc với kiếm trong vỏ).</summary>
        Sheathe,
        Hurt,
        Death,

        /// <summary>Chộp mép đá khi đang rơi (chạy một lần rồi chuyển sang <see cref="LedgeHang"/>).</summary>
        LedgeGrab,

        /// <summary>Treo trên mép (loop).</summary>
        LedgeHang,

        /// <summary>Đu người lên mép; frame cuối ngồi trên mặt đá — hết clip thì script dời collider lên đó.</summary>
        LedgeClimb,
    }
}

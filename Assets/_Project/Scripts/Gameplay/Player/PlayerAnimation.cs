namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Danh sách animation của Ninja tóc trắng. Tên enum = tên state trong <c>Player_AC.controller</c>
    /// = hậu tố sheet <c>Player_Ninja_&lt;Name&gt;.png</c>. Đổi tên ở đây thì chạy lại
    /// menu SecretMission ▸ Setup ▸ Build Player Animations (5.1).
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
        Hurt,
        Death,
    }
}

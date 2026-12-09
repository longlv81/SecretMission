namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Danh sách animation của Ninja tóc trắng (art redesign, <c>Art/Characters/Player/Redesign/</c>).
    /// Tên enum = tên state trong <c>Player_AC.controller</c> = mục <c>name</c> trong
    /// <c>Player_Ninja_Redesign_Gameplay.json</c> (sinh bởi <c>python3 Tools/ArtGen/player_redesign_gameplay.py</c>,
    /// bảng ANIMATIONS map sang clip art). Đổi ở đây thì đổi cả script đó, sinh lại manifest và chạy lại menu
    /// SecretMission ▸ Setup ▸ Build Player Animations (5.1).
    /// <c>Attack1…Attack3</c> phải liên tiếp — combo phát <c>Attack1 + (step - 1)</c>.
    /// </summary>
    public enum PlayerAnimation
    {
        /// <summary>Thở (Breath, loop).</summary>
        Idle,

        /// <summary>Đứng lâu: rút nửa kiếm kiểm tra lưỡi rồi tra lại (KatanaCheck, một lượt).</summary>
        IdleCheck,
        Run,

        /// <summary>Bay lên (JumpRise, giữ frame cuối).</summary>
        Jump,

        /// <summary>Đỉnh cú nhảy.</summary>
        JumpApex,

        /// <summary>Nhảy lần 2: lộn vòng về trước (đã vẽ sẵn cả vòng xoay — không xoay renderer).</summary>
        DoubleJump,
        Fall,

        /// <summary>Tiếp đất (đứng yên thì chạy hết, bấm hướng / nhảy / chém thì cắt ngang).</summary>
        Land,

        /// <summary>Đầu cú lướt (DashDepart) — xong clip thì Ninja biến mất tới hết pha lướt.</summary>
        Dash,

        /// <summary>Hiện ra và hãm lại sau cú lướt trên mặt đất.</summary>
        DashBrake,

        /// <summary>Rút kiếm trước đòn 1 khi kiếm đang trong vỏ.</summary>
        Draw,
        Attack1,
        Attack2,
        Attack3,

        /// <summary>Tra kiếm vào vỏ khi combo dừng (đứng yên).</summary>
        Sheathe,

        /// <summary>Đứng dậy về thế Idle sau khi tra kiếm.</summary>
        ReturnIdle,

        /// <summary>Trúng đòn khi kiếm trong vỏ.</summary>
        Hurt,

        /// <summary>Trúng đòn khi đang cầm kiếm.</summary>
        HurtDrawn,
        Death,

        /// <summary>Chộp mép đá — chưa có art redesign, tạm dùng LedgeHang.</summary>
        LedgeGrab,

        /// <summary>Treo trên mép (loop).</summary>
        LedgeHang,

        /// <summary>Đu người lên mép; hết clip thì script dời collider lên mặt đá.</summary>
        LedgeClimb,

        /// <summary>Vào thế kết ấn.</summary>
        HandSealEnter,

        /// <summary>Giữ ấn, chờ bấm hướng (loop).</summary>
        HandSealHold,

        /// <summary>Một động tác ấn (dùng chung cho mọi hướng).</summary>
        HandSealInput,

        /// <summary>Buông ấn về Idle (hủy / ấn sai).</summary>
        HandSealExit,

        /// <summary>Gama no Jutsu: áp tay xuống đất (event NinjutsuRelease = lúc chạm đất).</summary>
        GamaCast,

        /// <summary>Kuji-kiri: rút kiếm ngang mắt.</summary>
        KujiDraw,

        /// <summary>Kuji-kiri: nhảy lùi chém (event NinjutsuRelease = phóng lưới chín nhát).</summary>
        KujiSlash,
    }
}

using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Toạ độ bám mép (CLAUDE.md mục 1.2): đặt collider sao cho tay trong sprite LedgeGrab/LedgeHang nằm đúng
    /// mép đá, và chỗ đứng sau khi LedgeClimb xong. Số pixel đo trên art redesign
    /// (<c>Art/Characters/Player/Redesign/LedgeHang_Sheet.png</c>, frame 0: đầu ngón tay cao 125 px trên chân) —
    /// vẽ lại art hoặc đổi PPU thì đổi cả ở đây.
    /// Thuần C# để test được trong EditMode. Mọi vị trí là điểm giữa đáy collider. unityPivot của art đổi grip sang gốc chân này;
    /// pivot x tính với collider rộng 0.9 u và WallGap, nên đổi collider thì phải tạo lại metadata.
    /// </summary>
    public static class LedgeGeometry
    {
        /// <summary>PPU của bộ art Ninja redesign (<c>package_player_moveset.PPU</c>).</summary>
        public const float PixelsPerUnit = 43f;

        /// <summary>Tay bám cao hơn chân bao nhiêu khi treo (125 px trong LedgeHang).</summary>
        public const float HandHeight = 125f / PixelsPerUnit;

        /// <summary>
        /// Chân đứng cách điểm bám 54 px sau khi leo: khớp offset từ grip (96,144) đến chân idle (150,144).
        /// Sprite chứa chuyển động leo; collider chỉ dời đến điểm này khi clip kết thúc.
        /// </summary>
        public const float ClimbForward = 54f / PixelsPerUnit;

        /// <summary>Khe hở giữa collider và tường khi treo — không chồng lấn để solver không đẩy bật ra.</summary>
        public const float WallGap = 0.01f;

        /// <summary>Nâng chỗ đứng sau khi leo lên một chút để collider không bắt đầu lún trong mặt đá.</summary>
        public const float StandLift = 0.01f;

        /// <summary>
        /// Chỗ treo: collider sát mặt tường (<paramref name="wallX"/>) ở phía <c>-direction</c>, tay ngang mặt mép.
        /// </summary>
        /// <param name="direction">Hướng nhìn vào tường: +1 tường bên phải, -1 bên trái.</param>
        /// <param name="halfWidth">Nửa bề ngang collider.</param>
        public static Vector2 HangPosition(float wallX, float ledgeTopY, int direction, float halfWidth)
        {
            return new Vector2(wallX - direction * (halfWidth + WallGap), ledgeTopY - HandHeight);
        }

        /// <summary>Chỗ đứng trên mặt mép sau khi leo — khớp frame cuối của clip LedgeClimb.</summary>
        public static Vector2 ClimbPosition(float wallX, float ledgeTopY, int direction)
        {
            return new Vector2(wallX + direction * ClimbForward, ledgeTopY + StandLift);
        }

        /// <summary>Mặt trên của mép có nằm trong tầm chộp quanh tay (<paramref name="handY"/> ± window) không.</summary>
        public static bool IsWithinGrabWindow(float ledgeTopY, float handY, float window)
        {
            return Mathf.Abs(ledgeTopY - handY) <= window;
        }
    }
}

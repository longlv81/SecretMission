using System;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Nhận Animation Event từ các clip Player_* và phát lại thành C# event, để Hitbox / Combo /
    /// FSM đăng ký mà không phụ thuộc tên hàm trong clip.
    /// Đặt trên cùng GameObject với Animator (bắt buộc – Animation Event chỉ gọi component ở đó).
    /// Tên hàm khớp với <c>Player_Ninja_Redesign_Gameplay.json</c> (bảng EVENTS trong
    /// <c>Tools/ArtGen/player_redesign_gameplay.py</c>); đổi tên ở đây thì đổi cả ở đó.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerAnimationEvents : MonoBehaviour
    {
        /// <summary>
        /// Bật hitbox. Tham số: 1–3 = số liệu đòn combo tương ứng, 4 = nhát quét kết thúc của đòn 3
        /// (<c>PlayerStatsSO.ComboFinisher</c>). Mỗi lần mở reset danh sách mục tiêu đã trúng.
        /// </summary>
        public event Action<int> HitboxOpened;
        public event Action HitboxClosed;

        /// <summary>Từ đây input Attack đã buffer được phép nối sang đòn kế tiếp.</summary>
        public event Action ComboWindowOpened;

        /// <summary>Bắt đầu / kết thúc đoạn lướt tới của một đòn (KatanaAttackStep.LungeSpeed). Art redesign chưa dùng.</summary>
        public event Action LungeStarted;
        public event Action LungeEnded;

        /// <summary>Nhẫn thuật được phóng ra: GamaCast áp tay xuống đất / KujiSlash tung lưới chín nhát.</summary>
        public event Action NinjutsuReleased;

        public event Action AttackEnded;

        // Gọi bởi Animation Event – không gọi trực tiếp từ code.
        private void HitboxOpen(int hitId) => HitboxOpened?.Invoke(hitId);
        private void HitboxClose() => HitboxClosed?.Invoke();
        private void ComboWindowOpen() => ComboWindowOpened?.Invoke();
        private void LungeStart() => LungeStarted?.Invoke();
        private void LungeEnd() => LungeEnded?.Invoke();
        private void NinjutsuRelease() => NinjutsuReleased?.Invoke();
        private void AttackEnd() => AttackEnded?.Invoke();
    }
}

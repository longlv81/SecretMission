using System;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Nhận Animation Event từ các clip Player_* và phát lại thành C# event, để Hitbox / Combo /
    /// FSM đăng ký mà không phụ thuộc tên hàm trong clip.
    /// Đặt trên cùng GameObject với Animator (bắt buộc – Animation Event chỉ gọi component ở đó).
    /// Tên hàm khớp với <c>Player_Ninja_Animations.json</c>; đổi tên ở đây thì đổi cả trong JSON.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerAnimationEvents : MonoBehaviour
    {
        /// <summary>Bật hitbox của đòn thứ <c>comboStep</c> (1–5). Reset danh sách mục tiêu đã trúng.</summary>
        public event Action<int> HitboxOpened;
        public event Action HitboxClosed;

        /// <summary>Từ đây input Attack đã buffer được phép nối sang đòn kế tiếp.</summary>
        public event Action ComboWindowOpened;

        /// <summary>Bắt đầu / kết thúc đoạn lướt tới (Attack2, Attack4, Attack5) – xem KatanaComboSO.</summary>
        public event Action LungeStarted;
        public event Action LungeEnded;

        /// <summary>Đòn 5: các vệt chém phía sau nổ – lúc áp sát thương nhiều hit lên mục tiêu đã ghi nhận.</summary>
        public event Action FinisherTriggered;

        public event Action AttackEnded;

        // Gọi bởi Animation Event – không gọi trực tiếp từ code.
        private void HitboxOpen(int comboStep) => HitboxOpened?.Invoke(comboStep);
        private void HitboxClose() => HitboxClosed?.Invoke();
        private void ComboWindowOpen() => ComboWindowOpened?.Invoke();
        private void LungeStart() => LungeStarted?.Invoke();
        private void LungeEnd() => LungeEnded?.Invoke();
        private void FinisherBurst() => FinisherTriggered?.Invoke();
        private void AttackEnd() => AttackEnded?.Invoke();
    }
}

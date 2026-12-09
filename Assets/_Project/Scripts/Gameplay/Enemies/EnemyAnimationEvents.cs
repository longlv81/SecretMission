using System;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies
{
    /// <summary>
    /// Cầu nối animation → hệ thống combat. Chưa áp sát thương; consumer bật/tắt collider và
    /// reset danh sách mục tiêu theo từng HitboxOpened. Cùng GameObject với Animator.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class EnemyAnimationEvents : MonoBehaviour
    {
        public bool IsHitboxOpen { get; private set; }

        public event Action<int> HitboxOpened;
        public event Action HitboxClosed;

        private void OnDisable() => CancelAttack();

        /// <summary>Đóng cửa sổ khi animation bị ngắt, chết hoặc đối tượng bị tắt.</summary>
        public void CancelAttack()
        {
            if (!IsHitboxOpen)
            {
                return;
            }

            IsHitboxOpen = false;
            HitboxClosed?.Invoke();
        }

        // Tên hàm phải khớp Animation Event trong manifest art của từng loại địch (vd. Enemy_Ashigaru_Animations.json).
        private void HitboxOpen(int attackId)
        {
            CancelAttack();
            IsHitboxOpen = true;
            HitboxOpened?.Invoke(attackId);
        }

        private void HitboxClose() => CancelAttack();
    }
}

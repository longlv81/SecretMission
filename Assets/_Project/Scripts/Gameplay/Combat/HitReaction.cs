namespace SecretMission.Gameplay.Combat
{
    /// <summary>Kết quả một lần trúng đòn — chủ thể (Player / Enemy FSM) dựa vào đây để chọn phản ứng.</summary>
    public enum HitReaction
    {
        /// <summary>Không nhận (đã chết, đang i-frames).</summary>
        Ignored,

        /// <summary>Mất máu nhưng thanh tỉnh táo còn — tiếp tục động tác đang làm (super armor).</summary>
        Absorbed,

        /// <summary>Thanh tỉnh táo cạn — ngắt động tác, chuyển sang Hurt (khựng nhẹ).</summary>
        Staggered,

        /// <summary>Thanh tỉnh táo cạn bởi đòn nặng — ngắt động tác, ngã khuỵu (HurtHeavy).</summary>
        Knockdown,

        /// <summary>Hết máu.</summary>
        Killed,
    }

    public static class HitReactionExtensions
    {
        /// <summary>Đòn này ngắt động tác hiện tại (Hurt / ngã khuỵu).</summary>
        public static bool IsInterrupt(this HitReaction reaction) =>
            reaction == HitReaction.Staggered || reaction == HitReaction.Knockdown;
    }
}

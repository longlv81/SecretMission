using System;

namespace SecretMission.Gameplay.Vfx
{
    /// <summary>
    /// Tính frame của một flipbook theo thời gian đã chạy, với thời lượng riêng từng frame (smear ngắn, tan dài).
    /// Thuần C# (không phụ thuộc Unity) để test EditMode — <see cref="SpriteFlipbook"/> dùng nó mỗi frame.
    /// </summary>
    public static class FlipbookTimeline
    {
        /// <summary>Hết flipbook (đã qua frame cuối).</summary>
        public const int Finished = -1;

        /// <summary>Tổng thời lượng (s) của mọi frame.</summary>
        public static float TotalDuration(float[] frameDurations)
        {
            if (frameDurations == null)
            {
                return 0f;
            }
            float total = 0f;
            for (int i = 0; i < frameDurations.Length; i++)
            {
                total += Math.Max(0f, frameDurations[i]);
            }
            return total;
        }

        /// <summary>
        /// Frame hiển thị tại <paramref name="elapsed"/> giây kể từ lúc bắt đầu; <see cref="Finished"/> khi đã chạy hết
        /// (hoặc không có frame). Frame thời lượng 0 bị bỏ qua.
        /// </summary>
        public static int FrameAt(float[] frameDurations, float elapsed)
        {
            if (frameDurations == null || elapsed < 0f)
            {
                return frameDurations == null || frameDurations.Length == 0 ? Finished : 0;
            }
            float end = 0f;
            for (int i = 0; i < frameDurations.Length; i++)
            {
                end += Math.Max(0f, frameDurations[i]);
                if (elapsed < end)
                {
                    return i;
                }
            }
            return Finished;
        }
    }
}

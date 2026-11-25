using System.Globalization;
using UnityEngine;

namespace SecretMission.UI.Hud
{
    /// <summary>Quy đổi số liệu gameplay sang thứ HUD vẽ (tỉ lệ thanh, chữ). Thuần C#, test EditMode.</summary>
    public static class HudFormat
    {
        /// <summary>Ô tiền rộng 5 chữ số; quá thì giữ 99999 thay vì tràn khung.</summary>
        public const int MaxCoinDisplay = 99999;

        /// <summary>current / max kẹp [0, 1]; max ≤ 0 (chưa có dữ liệu) → 0.</summary>
        public static float Ratio(int current, int max) => max <= 0 ? 0f : Mathf.Clamp01((float)current / max);

        public static string Coins(int coins) =>
            Mathf.Clamp(coins, 0, MaxCoinDisplay).ToString(CultureInfo.InvariantCulture);

        /// <summary>"còn lại / tổng" cho ô đếm địch màn Purge.</summary>
        public static string Objective(int remaining, int total) =>
            $"{Mathf.Max(0, remaining).ToString(CultureInfo.InvariantCulture)} / " +
            Mathf.Max(0, total).ToString(CultureInfo.InvariantCulture);

        /// <summary>Tổng 0 = màn không có mục tiêu đếm (Journey) → ẩn ô đếm địch.</summary>
        public static bool ShowsObjective(int total) => total > 0;

        /// <summary>Số mạng "x3"; tối đa ≤ 0 (vô hạn) → chuỗi rỗng, HUD ẩn ô mạng.</summary>
        public static string Lives(int remaining, int max) =>
            max <= 0 ? string.Empty : "x" + Mathf.Max(0, remaining).ToString(CultureInfo.InvariantCulture);

        /// <summary>Tiến dần <paramref name="shown"/> về <paramref name="target"/> với tốc độ <paramref name="speed"/>/giây.</summary>
        public static float Approach(float shown, float target, float speed, float deltaTime) =>
            speed <= 0f ? target : Mathf.MoveTowards(shown, target, speed * deltaTime);
    }
}

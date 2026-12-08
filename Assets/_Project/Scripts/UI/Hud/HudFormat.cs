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

        /// <summary>Kênh ấn gửi chuỗi này khi đang ở thế kết ấn mà chưa có ấn nào (hiện ô trống).</summary>
        public const char SealStanceMarker = '+';

        /// <summary>
        /// Tách chuỗi ấn ("v ^ <", hoặc "+" = thế kết ấn chưa có ấn) thành ký hiệu từng ấn vào <paramref name="glyphs"/>.
        /// Nhiều hơn số ô thì giữ các ấn cuối. Trả số ấn đã ghi. Không cấp phát.
        /// </summary>
        public static int SealGlyphs(string seals, char[] glyphs)
        {
            if (string.IsNullOrEmpty(seals) || glyphs == null || glyphs.Length == 0)
            {
                return 0;
            }
            int total = 0;
            for (int i = 0; i < seals.Length; i++)
            {
                if (IsSealGlyph(seals[i]))
                {
                    total++;
                }
            }
            int skip = Mathf.Max(0, total - glyphs.Length);
            int count = 0;
            for (int i = 0; i < seals.Length; i++)
            {
                if (!IsSealGlyph(seals[i]))
                {
                    continue;
                }
                if (skip > 0)
                {
                    skip--;
                    continue;
                }
                glyphs[count++] = seals[i];
            }
            return count;
        }

        /// <summary>Có hiện hàng ô ấn không: chuỗi rỗng = không ở thế kết ấn.</summary>
        public static bool ShowsSeals(string seals) => !string.IsNullOrEmpty(seals);

        private static bool IsSealGlyph(char c) => c == '^' || c == 'v' || c == '<' || c == '>';

        /// <summary>Tên trận rỗng = không có trận boss → ẩn thanh máu boss.</summary>
        public static bool ShowsBossBar(string encounterName) => !string.IsNullOrEmpty(encounterName);

        /// <summary>Phase boss bằng số La Mã ASCII ("I", "II", "III") — font pixel chỉ có ASCII; ngoài 1–3 → rỗng.</summary>
        public static string BossPhase(int phase) => phase switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            _ => string.Empty,
        };

        /// <summary>Tiến dần <paramref name="shown"/> về <paramref name="target"/> với tốc độ <paramref name="speed"/>/giây.</summary>
        public static float Approach(float shown, float target, float speed, float deltaTime) =>
            speed <= 0f ? target : Mathf.MoveTowards(shown, target, speed * deltaTime);
    }
}

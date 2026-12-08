using System.Collections.Generic;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// So chuỗi ấn đã kết với chuỗi ấn của từng nhẫn thuật, và đổi input hướng thành ấn. Thuần C# (test EditMode).
    /// </summary>
    public static class SealResolver
    {
        /// <summary>Cần analog phải nghiêng quá ngưỡng này mới tính là một ấn.</summary>
        public const float AxisThreshold = 0.5f;

        /// <summary>
        /// Chuỗi gửi lên HUD khi đang ở thế kết ấn mà chưa có ấn nào — HUD hiện các ô ấn trống. Rỗng = không ở thế (ẩn).
        /// </summary>
        public const string StanceMarker = "+";

        /// <summary>
        /// Kết quả so khớp: thuật khớp trọn chuỗi (<see cref="SealMatch.Matched"/>), còn là phần đầu của ít nhất một
        /// thuật (<see cref="SealMatch.Pending"/>), hoặc không khớp thuật nào (<see cref="SealMatch.Failed"/>).
        /// </summary>
        public static SealMatch Resolve(IReadOnlyList<SealDirection> entered, NinjutsuData gama, NinjutsuData kuji,
            out NinjutsuKind kind)
        {
            kind = NinjutsuKind.None;
            if (entered == null || entered.Count == 0)
            {
                return SealMatch.Pending;
            }
            bool isPending = false;
            if (Check(entered, gama, ref isPending))
            {
                kind = NinjutsuKind.Gama;
                return SealMatch.Matched;
            }
            if (Check(entered, kuji, ref isPending))
            {
                kind = NinjutsuKind.Kuji;
                return SealMatch.Matched;
            }
            return isPending ? SealMatch.Pending : SealMatch.Failed;
        }

        /// <summary>Hướng trội của input di chuyển (trục lớn hơn thắng). Dưới ngưỡng → None.</summary>
        public static SealDirection FromAxis(Vector2 move)
        {
            float absX = Mathf.Abs(move.x);
            float absY = Mathf.Abs(move.y);
            if (Mathf.Max(absX, absY) < AxisThreshold)
            {
                return SealDirection.None;
            }
            if (absX >= absY)
            {
                return move.x > 0f ? SealDirection.Right : SealDirection.Left;
            }
            return move.y > 0f ? SealDirection.Up : SealDirection.Down;
        }

        /// <summary>Ký hiệu ASCII của một ấn cho HUD (font pixel không có mũi tên).</summary>
        public static char ToGlyph(SealDirection seal) => seal switch
        {
            SealDirection.Up => '^',
            SealDirection.Down => 'v',
            SealDirection.Left => '<',
            SealDirection.Right => '>',
            _ => ' ',
        };

        /// <summary>Chuỗi ấn dạng "v ^ v" cho HUD.</summary>
        public static string Format(IReadOnlyList<SealDirection> seals)
        {
            if (seals == null || seals.Count == 0)
            {
                return string.Empty;
            }
            var chars = new char[seals.Count * 2 - 1];
            for (int i = 0; i < seals.Count; i++)
            {
                chars[i * 2] = ToGlyph(seals[i]);
                if (i > 0)
                {
                    chars[i * 2 - 1] = ' ';
                }
            }
            return new string(chars);
        }

        /// <summary>Chuỗi cho HUD khi đang ở thế: chưa có ấn → <see cref="StanceMarker"/>, có thì như <see cref="Format"/>.</summary>
        public static string FormatStance(IReadOnlyList<SealDirection> seals) =>
            seals == null || seals.Count == 0 ? StanceMarker : Format(seals);

        private static bool Check(IReadOnlyList<SealDirection> entered, NinjutsuData jutsu, ref bool isPending)
        {
            SealDirection[] pattern = jutsu?.Seals;
            if (pattern == null || pattern.Length == 0 || entered.Count > pattern.Length)
            {
                return false;
            }
            for (int i = 0; i < entered.Count; i++)
            {
                if (entered[i] != pattern[i])
                {
                    return false;
                }
            }
            if (entered.Count == pattern.Length)
            {
                return true;
            }
            isPending = true;
            return false;
        }
    }

    public enum SealMatch
    {
        Pending,
        Matched,
        Failed,
    }
}

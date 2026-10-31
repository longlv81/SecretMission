using UnityEngine;

namespace SecretMission.Gameplay.Enemies
{
    /// <summary>
    /// Nón nhìn 2D quanh hướng mặt (trái/phải) — phép tính thuần, không phụ thuộc MonoBehaviour để test được trong EditMode.
    /// Chỉ trả lời "điểm có nằm trong nón không"; che khuất (line-of-sight) do <see cref="AshigaruController"/> kiểm tra bằng Linecast.
    /// </summary>
    public readonly struct VisionCone
    {
        public readonly float Range;
        public readonly float HalfAngleDegrees;

        /// <summary>cos(nửa góc) — so sánh bằng tích vô hướng, không cần Atan2/Acos mỗi lần kiểm tra.</summary>
        private readonly float _cosHalfAngle;

        public VisionCone(float range, float halfAngleDegrees)
        {
            Range = Mathf.Max(0f, range);
            HalfAngleDegrees = Mathf.Clamp(halfAngleDegrees, 0f, 180f);
            _cosHalfAngle = Mathf.Cos(HalfAngleDegrees * Mathf.Deg2Rad);
        }

        /// <summary>
        /// <paramref name="point"/> có nằm trong nón đặt tại <paramref name="eye"/>, nhìn theo <paramref name="facing"/>
        /// (+1 phải, -1 trái) không. Biên nón tính là thấy.
        /// </summary>
        public bool Contains(Vector2 eye, int facing, Vector2 point)
        {
            Vector2 toPoint = point - eye;
            float sqrDistance = toPoint.sqrMagnitude;
            if (sqrDistance > Range * Range)
            {
                return false;
            }
            if (sqrDistance <= Mathf.Epsilon)
            {
                return true;
            }

            // cos(góc giữa hướng nhìn (facing, 0) và toPoint) = toPoint.x * facing / |toPoint|.
            return toPoint.x * facing >= _cosHalfAngle * Mathf.Sqrt(sqrDistance);
        }

        /// <summary>
        /// Hướng (đã chuẩn hóa) của cạnh nón: <paramref name="side"/> = +1 cạnh trên, -1 cạnh dưới. Dùng để vẽ Gizmo.
        /// </summary>
        public Vector2 GetEdgeDirection(int facing, int side)
        {
            float radians = HalfAngleDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians) * facing, Mathf.Sin(radians) * side);
        }
    }
}

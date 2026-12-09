using UnityEngine;

namespace SecretMission.Gameplay.Traps
{
    /// <summary>Góc con lắc điều hòa cho khúc gỗ lắc (thuần — test EditMode). Góc 0 = treo thẳng đứng.</summary>
    public static class PendulumMotion
    {
        /// <param name="phase">Lệch pha (0..1 chu kỳ) — nhiều khúc gỗ cạnh nhau lắc so le.</param>
        public static float Angle(float time, float amplitude, float period, float phase) =>
            period <= 0f ? 0f : amplitude * Mathf.Sin((time / period + phase) * Mathf.PI * 2f);

        /// <summary>Đạo hàm của <see cref="Angle"/> (độ/giây) — dấu cho biết đang lắc về phía nào.</summary>
        public static float AngularVelocity(float time, float amplitude, float period, float phase) =>
            period <= 0f ? 0f : amplitude * Mathf.PI * 2f / period * Mathf.Cos((time / period + phase) * Mathf.PI * 2f);
    }
}

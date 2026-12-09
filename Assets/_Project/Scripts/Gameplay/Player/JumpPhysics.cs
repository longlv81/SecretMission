using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Công thức vật lý nhảy. Designer chỉnh theo "độ cao" và "thời gian lên đỉnh" (dễ hình dung hơn lực/gravity),
    /// code quy đổi ra trọng lực và vận tốc bật nhảy: g = 2h / t², v = √(2gh).
    /// </summary>
    public static class JumpPhysics
    {
        /// <summary>Trọng lực (unit/s², dương) để nhảy cao <paramref name="height"/> trong <paramref name="timeToApex"/> giây.</summary>
        public static float GravityFor(float height, float timeToApex)
        {
            if (height <= 0f || timeToApex <= 0f)
            {
                return 0f;
            }
            return 2f * height / (timeToApex * timeToApex);
        }

        /// <summary>Vận tốc bật lên (unit/s) để đạt độ cao <paramref name="height"/> dưới trọng lực <paramref name="gravity"/>.</summary>
        public static float LaunchVelocityFor(float height, float gravity)
        {
            if (height <= 0f || gravity <= 0f)
            {
                return 0f;
            }
            return Mathf.Sqrt(2f * gravity * height);
        }

        /// <summary>
        /// Hệ số nhân trọng lực theo pha nhảy:
        /// đang bay lên do nhảy mà đã nhả nút → <paramref name="jumpCutMultiplier"/> (variable jump height);
        /// đang rơi → <paramref name="fallMultiplier"/> (rơi nhanh, đỡ "lơ lửng"); còn lại → 1.
        /// </summary>
        public static float GravityMultiplier(float velocityY, bool isJumpRising, bool isJumpHeld,
            float fallMultiplier, float jumpCutMultiplier)
        {
            if (velocityY < 0f)
            {
                return fallMultiplier;
            }
            if (velocityY > 0f && isJumpRising && !isJumpHeld)
            {
                return jumpCutMultiplier;
            }
            return 1f;
        }
    }
}

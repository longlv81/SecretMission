using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Phép tính vận tốc ngang thuần (không phụ thuộc MonoBehaviour) để test được trong EditMode.
    /// Ba trường hợp: tăng tốc theo hướng bấm, quay đầu (bấm ngược hướng đang chạy), và giảm tốc khi nhả phím.
    /// </summary>
    public readonly struct HorizontalMotion
    {
        public readonly float MaxSpeed;
        public readonly float Acceleration;
        public readonly float Deceleration;
        public readonly float TurnAcceleration;

        public HorizontalMotion(float maxSpeed, float acceleration, float deceleration, float turnAcceleration)
        {
            MaxSpeed = maxSpeed;
            Acceleration = acceleration;
            Deceleration = deceleration;
            TurnAcceleration = turnAcceleration;
        }

        /// <summary>
        /// Vận tốc ngang sau một bước <paramref name="deltaTime"/>.
        /// </summary>
        /// <param name="currentVelocity">Vận tốc ngang hiện tại.</param>
        /// <param name="direction">Hướng bấm: -1, 0 hoặc +1 (đã lượng tử hóa từ input).</param>
        public float Step(float currentVelocity, int direction, float deltaTime)
        {
            if (direction == 0)
            {
                return Mathf.MoveTowards(currentVelocity, 0f, Deceleration * deltaTime);
            }

            float target = direction * MaxSpeed;
            bool isTurning = currentVelocity != 0f && Mathf.Sign(currentVelocity) != direction;
            float rate = isTurning ? TurnAcceleration : Acceleration;
            return Mathf.MoveTowards(currentVelocity, target, rate * deltaTime);
        }
    }
}

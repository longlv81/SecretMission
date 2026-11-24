using System;

namespace SecretMission.Gameplay.Traps
{
    public enum TrapdoorPhase
    {
        /// <summary>Đóng — đứng lên được.</summary>
        Closed,

        /// <summary>Có người đứng lên — rung báo hiệu, vẫn đứng được.</summary>
        Shaking,

        /// <summary>Sập — rơi xuyên qua.</summary>
        Open,
    }

    /// <summary>
    /// Chu trình cửa sập tre (thuần C# — test EditMode): Closed → (bị dẫm) Shaking → hết <see cref="ShakeTime"/> → Open →
    /// hết <see cref="OpenTime"/> và ô cửa trống → Closed.
    /// </summary>
    public sealed class TrapdoorCycle
    {
        public TrapdoorCycle(float shakeTime, float openTime) => Configure(shakeTime, openTime);

        public TrapdoorPhase Phase { get; private set; } = TrapdoorPhase.Closed;

        /// <summary>Thời gian đã ở pha hiện tại (s).</summary>
        public float PhaseTime { get; private set; }

        public float ShakeTime { get; private set; }

        public float OpenTime { get; private set; }

        public bool IsSolid => Phase != TrapdoorPhase.Open;

        public void Configure(float shakeTime, float openTime)
        {
            if (shakeTime < 0f || openTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(shakeTime), "Thời gian không được âm.");
            }
            ShakeTime = shakeTime;
            OpenTime = openTime;
        }

        /// <summary>Có người đứng lên. Chỉ có tác dụng khi đang đóng.</summary>
        public bool Trigger()
        {
            if (Phase != TrapdoorPhase.Closed)
            {
                return false;
            }
            SetPhase(TrapdoorPhase.Shaking);
            return true;
        }

        /// <param name="isOccupied">Có ai đang chồng lên ô cửa — đang mở thì chờ trống mới đóng (tránh kẹt trong ván).</param>
        public TrapdoorPhase Tick(float deltaTime, bool isOccupied)
        {
            PhaseTime += deltaTime;
            switch (Phase)
            {
                case TrapdoorPhase.Shaking when PhaseTime >= ShakeTime:
                    SetPhase(TrapdoorPhase.Open);
                    break;
                case TrapdoorPhase.Open when PhaseTime >= OpenTime && !isOccupied:
                    SetPhase(TrapdoorPhase.Closed);
                    break;
            }
            return Phase;
        }

        private void SetPhase(TrapdoorPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }
    }
}

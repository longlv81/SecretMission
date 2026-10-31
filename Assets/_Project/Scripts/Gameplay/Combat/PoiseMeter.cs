using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Thanh "tỉnh táo" (poise / stagger meter). Thuần C# để test trong EditMode.
    /// Mỗi đòn trúng trừ thanh; còn thanh thì chủ thể vẫn làm tiếp động tác (chỉ mất máu). Cạn thanh → bị ngắt
    /// (<see cref="Apply"/> trả true) và thanh hồi đầy ngay để không bị khóa liên hoàn. Max = 0 → đòn nào cũng ngắt.
    /// Không trúng đòn trong <c>regenDelay</c> giây thì thanh hồi dần với <c>regenRate</c> điểm/s.
    /// </summary>
    public sealed class PoiseMeter
    {
        private float _regenDelay;
        private float _regenRate;
        private float _timeSinceHit;

        public float Max { get; private set; }

        public float Current { get; private set; }

        /// <summary>Cập nhật thông số; giữ tỉ lệ thanh hiện tại khi đổi Max (designer chỉnh trong Play Mode).</summary>
        public void Configure(float max, float regenDelay, float regenRate)
        {
            max = Mathf.Max(0f, max);
            Current = Max > 0f ? Current / Max * max : max;
            Max = max;
            _regenDelay = Mathf.Max(0f, regenDelay);
            _regenRate = Mathf.Max(0f, regenRate);
        }

        public void Refill()
        {
            Current = Max;
            _timeSinceHit = 0f;
        }

        /// <summary>Trừ thanh. Trả true nếu thanh cạn (đòn này ngắt động tác) — khi đó thanh hồi đầy.</summary>
        public bool Apply(float poiseDamage)
        {
            _timeSinceHit = 0f;
            Current -= Mathf.Max(0f, poiseDamage);
            if (Current > 0f)
            {
                return false;
            }
            Current = Max;
            return true;
        }

        public void Tick(float deltaTime)
        {
            _timeSinceHit += deltaTime;
            if (_timeSinceHit >= _regenDelay && Current < Max)
            {
                Current = Mathf.Min(Max, Current + _regenRate * deltaTime);
            }
        }
    }
}

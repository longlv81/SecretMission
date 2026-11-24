using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Số mạng của Ninja trong một lần vào màn (Phase 6.3). Thuần C#, test EditMode.
    /// Mỗi lần tử trận mất 1 mạng; còn mạng thì hồi sinh ở hokora, hết mạng thì Game Over.
    /// <c>maxLives = 0</c> = vô hạn (hành vi cũ, tiện khi thử màn).
    /// </summary>
    public sealed class LifeCounter
    {
        public LifeCounter(int maxLives)
        {
            Max = Mathf.Max(0, maxLives);
            Remaining = Max;
        }

        public int Max { get; }

        public int Remaining { get; private set; }

        public bool IsUnlimited => Max == 0;

        public bool IsOut => !IsUnlimited && Remaining == 0;

        /// <summary>Trừ 1 mạng.</summary>
        /// <returns>true nếu còn được hồi sinh; false = Game Over.</returns>
        public bool LoseLife()
        {
            if (IsUnlimited)
            {
                return true;
            }
            if (Remaining > 0)
            {
                Remaining--;
            }
            return Remaining > 0;
        }

        public void Reset() => Remaining = Max;
    }
}

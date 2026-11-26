namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Luật chuyển phase của Kagemusha (thuần C#, test ở <c>Tests/EditMode/KagemushaPhaseRulesTests.cs</c>):
    /// máu <b>dưới hẳn</b> ngưỡng (không tính bằng) mới sang phase sau; chỉ tăng, không bao giờ quay lại phase trước
    /// (hồi máu cũng không); vượt cả hai ngưỡng bởi một đòn thì vào thẳng phase 3 (ArmorBreak, bỏ bom khói).
    /// </summary>
    public static class KagemushaPhaseRules
    {
        public const int FirstPhase = 1;
        public const int SmokePhase = 2;
        public const int UnarmoredPhase = 3;

        /// <param name="currentPhase">Phase hiện tại (1–3).</param>
        /// <param name="health">Máu hiện tại.</param>
        /// <param name="maxHealth">Máu tối đa (&gt; 0).</param>
        /// <param name="phase2Threshold">Tỉ lệ máu, vd. 0.5.</param>
        /// <param name="phase3Threshold">Tỉ lệ máu, vd. 0.2.</param>
        public static int Evaluate(int currentPhase, int health, int maxHealth, float phase2Threshold, float phase3Threshold)
        {
            if (maxHealth <= 0)
            {
                return currentPhase;
            }
            float ratio = (float)health / maxHealth;
            int target = FirstPhase;
            if (ratio < phase3Threshold)
            {
                target = UnarmoredPhase;
            }
            else if (ratio < phase2Threshold)
            {
                target = SmokePhase;
            }
            return target > currentPhase ? target : currentPhase;
        }
    }
}

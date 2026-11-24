using UnityEngine;

namespace SecretMission.Core.Timing
{
    /// <summary>
    /// Logic thuần của Hit-Stop (khựng hình khi trúng đòn — CLAUDE.md mục 1.2), test được trong EditMode.
    /// Nhiều yêu cầu chồng nhau (chém trúng 3 địch cùng frame) lấy <b>thời gian dài nhất</b> và <b>timeScale thấp nhất</b>,
    /// không cộng dồn — nếu cộng, chém trúng đám đông sẽ đứng hình quá lâu.
    /// Đếm bằng thời gian thật (unscaled) vì trong lúc khựng <c>Time.deltaTime</c> gần như bằng 0.
    /// </summary>
    public sealed class HitStopTimer
    {
        /// <summary>Thời gian khựng tối đa cho một yêu cầu (s) — chặn số liệu nhập nhầm làm game "đơ".</summary>
        public const float MaxDuration = 0.5f;

        private float _remaining;

        /// <summary>Đang khựng hình.</summary>
        public bool IsActive => _remaining > 0f;

        /// <summary>Thời gian khựng còn lại (s, thời gian thật).</summary>
        public float Remaining => _remaining;

        /// <summary>timeScale áp trong lúc khựng (0 = đứng hẳn). Trả 1 khi không khựng.</summary>
        public float TimeScale { get; private set; } = 1f;

        /// <summary>
        /// Yêu cầu khựng <paramref name="duration"/> giây ở <paramref name="timeScale"/>. Đang khựng thì giữ phần dài hơn
        /// và timeScale thấp hơn. duration ≤ 0 bị bỏ qua.
        /// </summary>
        /// <returns>true nếu yêu cầu này kéo dài hoặc làm sâu thêm lần khựng hiện tại.</returns>
        public bool Request(float duration, float timeScale)
        {
            duration = Mathf.Min(duration, MaxDuration);
            if (duration <= 0f)
            {
                return false;
            }

            timeScale = Mathf.Clamp01(timeScale);
            bool wasActive = IsActive;
            bool changed = !wasActive || duration > _remaining || timeScale < TimeScale;
            _remaining = Mathf.Max(_remaining, duration);
            TimeScale = wasActive ? Mathf.Min(TimeScale, timeScale) : timeScale;
            return changed;
        }

        /// <summary>Đếm lùi bằng thời gian thật. Trả true đúng một lần, ở lần gọi lần khựng vừa kết thúc.</summary>
        public bool Tick(float unscaledDeltaTime)
        {
            if (!IsActive)
            {
                return false;
            }

            _remaining = Mathf.Max(0f, _remaining - unscaledDeltaTime);
            if (IsActive)
            {
                return false;
            }
            TimeScale = 1f;
            return true;
        }

        /// <summary>Hủy lần khựng hiện tại (vd. mở Pause Menu, đổi scene).</summary>
        public void Cancel()
        {
            _remaining = 0f;
            TimeScale = 1f;
        }
    }
}

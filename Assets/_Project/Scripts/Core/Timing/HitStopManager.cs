using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretMission.Core.Timing
{
    /// <summary>
    /// Hit-Stop toàn cục (Phase 2.3): hạ <c>Time.timeScale</c> trong vài chục mili-giây khi đòn chém trúng / Ninja bị
    /// đánh, rồi trả lại như cũ. Là Manager hệ thống (CLAUDE.md 3.2) vì timeScale là trạng thái chung của cả game —
    /// mọi nguồn khựng phải đi qua một chỗ để không trả timeScale sai khi hai lần khựng chồng nhau.
    /// Logic đếm giờ nằm ở <see cref="HitStopTimer"/>. Đặt dưới <c>--- SYSTEMS ---</c> của Bootstrap; bấm Play thẳng từ
    /// Stage thì <see cref="GetOrCreate"/> tự tạo.
    /// </summary>
    public sealed class HitStopManager : Singleton<HitStopManager>
    {
        // 3. Private fields
        private readonly HitStopTimer _timer = new();

        /// <summary>timeScale trước lần khựng — trả lại đúng giá trị này (không mặc định 1, phòng khi đang slow-mo).</summary>
        private float _restoreTimeScale = 1f;

        // 4. Properties
        public bool IsStopping => _timer.IsActive;

        // 6. Unity lifecycle
        private void OnEnable() => SceneManager.activeSceneChanged += OnActiveSceneChanged;

        private void Update()
        {
            if (_timer.Tick(Time.unscaledDeltaTime))
            {
                Time.timeScale = _restoreTimeScale;
            }
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            Cancel();
        }

        // 7. Public methods
        /// <summary>Có sẵn thì dùng, chưa có (Play thẳng từ Stage / Sandbox) thì tạo mới.</summary>
        public static HitStopManager GetOrCreate()
        {
            if (HasInstance)
            {
                return Instance;
            }
            return new GameObject(nameof(HitStopManager)).AddComponent<HitStopManager>();
        }

        /// <summary>
        /// Khựng hình <paramref name="duration"/> giây (thời gian thật) ở <paramref name="timeScale"/> (0 = đứng hẳn).
        /// Gọi chồng nhau thì lấy thời gian dài nhất, không cộng dồn.
        /// </summary>
        public void Request(float duration, float timeScale = 0f)
        {
            // Game đang dừng hẳn (Pause Menu) thì không khựng — tránh trả timeScale về 1 khi hết khựng.
            if (!_timer.IsActive && Mathf.Approximately(Time.timeScale, 0f))
            {
                return;
            }
            if (!_timer.IsActive)
            {
                _restoreTimeScale = Time.timeScale;
            }
            if (_timer.Request(duration, timeScale))
            {
                Time.timeScale = _timer.TimeScale;
            }
        }

        /// <summary>Hủy khựng, trả timeScale ngay (Pause Menu, đổi scene, Ninja tử trận...).</summary>
        public void Cancel()
        {
            if (!_timer.IsActive)
            {
                return;
            }
            _timer.Cancel();
            Time.timeScale = _restoreTimeScale;
        }

        // 8. Private methods
        private void OnActiveSceneChanged(Scene previous, Scene next) => Cancel();
    }
}

using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Quyết định "đòn Katana nào phát tiếp" — input buffer và combo window (CLAUDE.md mục 1.2, 3.5).
    /// Thuần C# (không phụ thuộc MonoBehaviour) để test được trong EditMode.
    /// Bấm Attack trong lúc đang chém = xếp hàng đòn kế tiếp, nối ngay khi clip hiện tại kết thúc — hoặc sớm hơn,
    /// ngay khi clip mở "chain window" (Animation Event <c>ComboWindowOpen</c>) để cắt phần follow-through.
    /// Hết clip mà chưa bấm thì còn <c>comboWindow</c> giây để nối; quá hạn hoặc xong đòn cuối thì về đòn 1.
    /// Thứ tự gọi mỗi frame: <see cref="Configure"/> → <see cref="Tick"/>.
    /// </summary>
    public sealed class ComboTracker
    {
        private int _maxSteps;
        private float _comboWindow;

        private float _windowTimer;
        private bool _hasQueuedAttack;

        /// <summary>Đòn hiện tại (1-based). 0 = không trong chuỗi combo.</summary>
        public int CurrentStep { get; private set; }

        /// <summary>Đang phát clip chém (Player khóa di chuyển ngang trên mặt đất).</summary>
        public bool IsAttacking { get; private set; }

        /// <summary>Cập nhật thông số (gọi mỗi frame để designer chỉnh <c>PlayerStatsSO</c> ngay trong Play Mode).</summary>
        public void Configure(int maxSteps, float comboWindow)
        {
            _maxSteps = Mathf.Max(1, maxSteps);
            _comboWindow = Mathf.Max(0f, comboWindow);
        }

        /// <summary>Ghi nhận một lần bấm Attack; được xử lý ở <see cref="Tick"/> kế tiếp hoặc khi đòn hiện tại xong.</summary>
        public void QueueAttack() => _hasQueuedAttack = true;

        /// <summary>
        /// Tiến chuỗi combo một frame.
        /// </summary>
        /// <param name="isStepFinished">Clip của đòn hiện tại đã chạy hết.</param>
        /// <param name="isChainOpen">Clip đã qua điểm cho phép nối đòn sớm (bỏ phần follow-through nếu đã bấm).</param>
        /// <returns>Số đòn vừa bắt đầu (1..maxSteps) để phát animation; 0 nếu không có đòn mới.</returns>
        public int Tick(float deltaTime, bool isStepFinished, bool isChainOpen = false)
        {
            if (IsAttacking)
            {
                bool canCancelIntoNext = isChainOpen && _hasQueuedAttack && CurrentStep < _maxSteps;
                if (!isStepFinished && !canCancelIntoNext)
                {
                    return 0;
                }

                IsAttacking = false;
                if (CurrentStep >= _maxSteps)
                {
                    // Đòn kết thúc: bỏ input bấm dồn trong lúc chém để không tự lặp lại chuỗi.
                    Reset();
                    return 0;
                }
                _windowTimer = _comboWindow;
            }
            else if (CurrentStep > 0)
            {
                _windowTimer -= deltaTime;
                if (_windowTimer <= 0f && !_hasQueuedAttack)
                {
                    CurrentStep = 0;
                }
            }

            if (!_hasQueuedAttack)
            {
                return 0;
            }

            _hasQueuedAttack = false;
            CurrentStep = CurrentStep < _maxSteps ? CurrentStep + 1 : 1;
            IsAttacking = true;
            return CurrentStep;
        }

        /// <summary>Hủy chuỗi combo (vd. nhảy cắt đòn, bị trúng đòn, tắt component).</summary>
        public void Reset()
        {
            CurrentStep = 0;
            IsAttacking = false;
            _hasQueuedAttack = false;
            _windowTimer = 0f;
        }
    }
}

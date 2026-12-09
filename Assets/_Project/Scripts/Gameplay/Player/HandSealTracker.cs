using System.Collections.Generic;
using SecretMission.Data;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Thế kết ấn (HandSeal_State.json của art): vào thế (HandSealEnter) → giữ ấn (HandSealHold, chờ vô hạn) → mỗi lần
    /// bấm hướng là một động tác ấn (HandSealInput, 360 ms); bấm dồn thì xếp hàng FIFO, xong động tác này mới tới
    /// động tác kế → chỉ thoát khi bấm lại phím Ninjutsu (HandSealExit) hoặc thi triển thành công; chuỗi sai thì
    /// <see cref="ResetSequence"/> (vẫn giữ thế). Chỉ quyết định "phát clip nào, ấn nào vừa xong" — so khớp với
    /// nhẫn thuật ở <see cref="SealResolver"/>. Thuần C# để test trong EditMode.
    /// </summary>
    public sealed class HandSealTracker
    {
        /// <summary>Bấm dồn quá số này thì bỏ bớt (tránh hàng đợi dài vô lý khi giữ phím lặp).</summary>
        public const int MaxQueuedSeals = 8;

        private readonly Queue<SealDirection> _queue = new(MaxQueuedSeals);
        private readonly List<SealDirection> _entered = new(MaxQueuedSeals);
        private SealDirection _current;

        public HandSealPhase Phase { get; private set; }

        /// <summary>Đang ở thế kết ấn (kể cả đang vào / ra thế) — khóa di chuyển.</summary>
        public bool IsActive => Phase != HandSealPhase.None;

        /// <summary>Các ấn đã kết xong, theo thứ tự.</summary>
        public IReadOnlyList<SealDirection> Entered => _entered;

        /// <summary>Ấn đang làm động tác (None nếu không có).</summary>
        public SealDirection Current => Phase == HandSealPhase.Gesturing ? _current : SealDirection.None;

        public int QueuedCount => _queue.Count;

        /// <summary>Vào thế kết ấn. Đang trong thế thì bỏ qua.</summary>
        public bool Begin()
        {
            if (IsActive)
            {
                return false;
            }
            Clear();
            Phase = HandSealPhase.Entering;
            return true;
        }

        /// <summary>Ghi nhận một lần bấm hướng (cạnh lên, không tính phím lặp). Ngoài thế / đang ra thế thì bỏ qua.</summary>
        public bool QueueSeal(SealDirection seal)
        {
            bool canQueue = Phase == HandSealPhase.Entering || Phase == HandSealPhase.Holding
                || Phase == HandSealPhase.Gesturing;
            if (!canQueue || seal == SealDirection.None || _queue.Count >= MaxQueuedSeals)
            {
                return false;
            }
            _queue.Enqueue(seal);
            return true;
        }

        /// <summary>Hủy (bấm lại phím Ninjutsu): bỏ hàng đợi, phát HandSealExit.</summary>
        public void Cancel()
        {
            if (!IsActive || Phase == HandSealPhase.Exiting)
            {
                return;
            }
            _queue.Clear();
            Phase = HandSealPhase.Exiting;
        }

        /// <summary>
        /// Chuỗi ấn sai / thiếu Ki: xóa các ấn đã kết và hàng đợi nhưng vẫn giữ thế (về HandSealHold) để nhập lại từ đầu.
        /// </summary>
        public void ResetSequence()
        {
            if (Phase != HandSealPhase.Holding && Phase != HandSealPhase.Gesturing)
            {
                return;
            }
            _queue.Clear();
            _entered.Clear();
            _current = SealDirection.None;
            Phase = HandSealPhase.Holding;
        }

        /// <summary>Thoát thế ngay (thuật đã thi triển, bị đánh, chết) — không phát HandSealExit.</summary>
        public void Clear()
        {
            _queue.Clear();
            _entered.Clear();
            _current = SealDirection.None;
            Phase = HandSealPhase.None;
        }

        /// <summary>Tiến một frame. <paramref name="isClipFinished"/> = clip của pha hiện tại đã chạy hết.</summary>
        public HandSealStep Tick(bool isClipFinished)
        {
            switch (Phase)
            {
                case HandSealPhase.Entering:
                    if (!isClipFinished)
                    {
                        return HandSealStep.None;
                    }
                    Phase = HandSealPhase.Holding;
                    return _queue.Count > 0 ? StartGesture() : HandSealStep.PlayHold;

                case HandSealPhase.Holding:
                    return _queue.Count > 0 ? StartGesture() : HandSealStep.None;

                case HandSealPhase.Gesturing:
                    if (!isClipFinished)
                    {
                        return HandSealStep.None;
                    }
                    _entered.Add(_current);
                    _current = SealDirection.None;
                    Phase = HandSealPhase.Holding;
                    return HandSealStep.SealCompleted;

                case HandSealPhase.Exiting:
                    if (!isClipFinished)
                    {
                        return HandSealStep.None;
                    }
                    Clear();
                    return HandSealStep.Exited;

                default:
                    return HandSealStep.None;
            }
        }

        private HandSealStep StartGesture()
        {
            _current = _queue.Dequeue();
            Phase = HandSealPhase.Gesturing;
            return HandSealStep.PlayGesture;
        }
    }

    public enum HandSealPhase
    {
        None,
        Entering,
        Holding,
        Gesturing,
        Exiting,
    }

    /// <summary>Việc controller cần làm sau <see cref="HandSealTracker.Tick"/>.</summary>
    public enum HandSealStep
    {
        None,

        /// <summary>Phát HandSealHold (loop).</summary>
        PlayHold,

        /// <summary>Phát HandSealInput từ đầu cho <see cref="HandSealTracker.Current"/>.</summary>
        PlayGesture,

        /// <summary>Một ấn vừa kết xong — so khớp <see cref="HandSealTracker.Entered"/> với nhẫn thuật.</summary>
        SealCompleted,

        /// <summary>HandSealExit đã xong — trả điều khiển.</summary>
        Exited,
    }
}

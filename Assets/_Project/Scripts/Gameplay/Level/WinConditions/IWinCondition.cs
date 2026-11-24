using System;

namespace SecretMission.Gameplay.Level.WinConditions
{
    /// <summary>
    /// Điều kiện thắng của màn (Strategy — CLAUDE.md 3.5). <see cref="LevelManager"/> tạo theo <c>LevelDataSO.LevelType</c>
    /// qua <see cref="WinConditionFactory"/>; thêm loại màn mới = thêm class mới, không sửa LevelManager.
    /// </summary>
    public interface IWinCondition
    {
        /// <summary>Đã thỏa điều kiện — qua màn.</summary>
        event Action Completed;

        /// <summary>Tiến độ mục tiêu (còn lại, tổng) cho HUD — vd. số địch còn lại ở màn Purge. Journey không bắn.</summary>
        event Action<int, int> ProgressChanged;

        bool IsCompleted { get; }

        void Initialize(LevelContext context);

        void Dispose();
    }
}

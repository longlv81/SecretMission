namespace SecretMission.Core
{
    /// <summary>
    /// Một trạng thái của FSM (Player, Enemy...). Logic chuyển trạng thái nằm trong code,
    /// Animator chỉ phát animation — xem CLAUDE.md mục 3.3.
    /// </summary>
    public interface IState
    {
        void Enter();

        /// <summary>Gọi từ Update — đọc input, đếm timer, quyết định chuyển trạng thái.</summary>
        void Tick(float deltaTime);

        /// <summary>Gọi từ FixedUpdate — xử lý vật lý.</summary>
        void FixedTick(float deltaTime);

        void Exit();
    }
}

using SecretMission.Core;
using SecretMission.Core.Save;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Cầu nối giữa stage và file save:
    /// <list type="bullet">
    /// <item>Khi vào màn: nếu save có hokora của stage này → đưa người chơi tới đó (tiếp tục chơi).</item>
    /// <item>Khi chạm hokora mới (<see cref="StageRespawner.RespawnPointChanged"/>) → ghi save ngay.</item>
    /// <item><see cref="CompleteStage"/> → đánh dấu qua màn + mở khóa (LevelManager / cổng ra gọi ở roadmap 4.2).</item>
    /// </list>
    /// Đặt cạnh <see cref="StageRespawner"/> dưới <c>--- SYSTEMS ---</c>; menu Build Stage 01 tự gắn.
    /// </summary>
    public sealed class StageProgress : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private LevelDataSO _level;

        [Header("References")]
        [SerializeField] private StageRespawner _respawner;

        [Tooltip("Thân người chơi, được dịch tới hokora đã lưu khi vào màn.")]
        [SerializeField] private Rigidbody2D _player;

        [Tooltip("Mọi hokora trong màn (tìm theo Checkpoint.Id khi khôi phục).")]
        [SerializeField] private Checkpoint[] _checkpoints = new Checkpoint[0];

        // 3. Private fields
        private SaveManager _save;
        private bool _isRestoring;

        // 4. Properties
        public string StageId => _level != null ? _level.StageId : string.Empty;

        // 6. Unity lifecycle
        private void OnEnable()
        {
            if (_respawner != null)
            {
                _respawner.RespawnPointChanged += OnRespawnPointChanged;
                _respawner.GameOver += OnGameOver;
            }
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(StageId))
            {
                GameLog.Warning("StageProgress: thiếu LevelDataSO hoặc Stage Id → không lưu tiến trình màn này.", this);
                return;
            }
            _save = SaveManager.GetOrCreate();
            RestoreCheckpoint();
        }

        private void OnDisable()
        {
            if (_respawner != null)
            {
                _respawner.RespawnPointChanged -= OnRespawnPointChanged;
                _respawner.GameOver -= OnGameOver;
            }
        }

        // 7. Public methods

        /// <summary>Gọi khi người chơi qua màn (chạm cổng ra / diệt hết địch).</summary>
        [ContextMenu("Debug: Complete Stage")]
        public void CompleteStage()
        {
            if (_save == null)
            {
                return;
            }
            _save.RecordStageCleared(StageId, _level.UnlocksOnClear);
            GameLog.Info($"Save: qua màn {StageId}.", this);
        }

        // 8. Private methods
        private void RestoreCheckpoint()
        {
            string checkpointId = _save.Data.CheckpointIn(StageId);
            if (string.IsNullOrEmpty(checkpointId) || _respawner == null)
            {
                return;
            }

            Checkpoint checkpoint = FindCheckpoint(checkpointId);
            if (checkpoint == null)
            {
                // Layout đổi và hokora này không còn → chơi lại từ PlayerSpawn.
                GameLog.Warning($"Save: không thấy hokora '{checkpointId}' trong {StageId} → bắt đầu từ đầu màn.", this);
                return;
            }

            _isRestoring = true;
            _respawner.SetRespawnPoint(checkpoint.transform);
            _isRestoring = false;

            if (_player != null)
            {
                // Respawn tự báo Cinemachine → camera nhảy thẳng tới hokora thay vì lia dọc cả màn.
                _respawner.Respawn(_player);
            }
            GameLog.Info($"Save: tiếp tục {StageId} tại {checkpointId}.", this);
        }

        private Checkpoint FindCheckpoint(string checkpointId)
        {
            foreach (Checkpoint checkpoint in _checkpoints)
            {
                if (checkpoint != null && checkpoint.Id == checkpointId)
                {
                    return checkpoint;
                }
            }
            return null;
        }

        /// <summary>Hết mạng → xóa hokora đã lưu của màn này: Retry Stage / Continue chơi lại từ đầu màn.</summary>
        private void OnGameOver()
        {
            if (_save != null)
            {
                _save.ClearCheckpoint(StageId);
                GameLog.Info($"Save: Game Over ở {StageId} → xóa hokora đã lưu.", this);
            }
        }

        private void OnRespawnPointChanged(Transform point)
        {
            if (_isRestoring || _save == null || point == null || !point.TryGetComponent(out Checkpoint checkpoint))
            {
                return;
            }
            _save.RecordCheckpoint(StageId, checkpoint.Id);
        }
    }
}

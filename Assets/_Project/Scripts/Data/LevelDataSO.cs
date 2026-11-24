using System.Collections.Generic;
using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Dữ liệu tĩnh của một stage: id dùng trong file save, tên hiển thị, scene, loại màn và phần thưởng mở khóa.
    /// Asset: <c>Data/Levels/Level_&lt;Tên&gt;.asset</c>. <c>LevelManager</c> (4.1) đọc loại màn để chọn điều kiện thắng.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Level Data", fileName = "Level_New")]
    public sealed class LevelDataSO : ScriptableObject
    {
        // 2. Serialized fields
        [Header("Identity")]
        [Tooltip("Khóa trong file save. KHÔNG đổi sau khi phát hành — đổi là mất tiến trình của người chơi.")]
        [SerializeField] private string _stageId = string.Empty;

        [Tooltip("Tên hiển thị trên màn chọn stage.")]
        [SerializeField] private string _displayName = string.Empty;

        [Tooltip("Tên scene (phải có trong Build Profiles).")]
        [SerializeField] private string _sceneName = string.Empty;

        [Header("Rules")]
        [SerializeField] private LevelType _levelType = LevelType.Journey;

        [Header("Rewards")]
        [Tooltip("Id mở khóa ghi vào save khi qua màn (vd. stage.Stage02_BambooForest).")]
        [SerializeField] private string[] _unlocksOnClear = new string[0];

        [Header("Flow")]
        [Tooltip("Màn kế tiếp — qua màn xong LevelManager tải scene của nó. Để trống = màn cuối → LevelManager đưa về Main Menu.")]
        [SerializeField] private LevelDataSO _nextLevel;

        // 4. Properties
        public string StageId => _stageId;

        public string DisplayName => _displayName;

        public string SceneName => _sceneName;

        public LevelType LevelType => _levelType;

        public IReadOnlyList<string> UnlocksOnClear => _unlocksOnClear;

        public LevelDataSO NextLevel => _nextLevel;
    }
}

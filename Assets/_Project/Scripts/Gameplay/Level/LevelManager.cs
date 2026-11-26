using System;
using System.Collections;
using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Core.Events;
using SecretMission.Data;
using SecretMission.Gameplay.Enemies;
using SecretMission.Gameplay.Enemies.Bosses;
using SecretMission.Gameplay.Enemies.Spawning;
using SecretMission.Gameplay.Level.WinConditions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Điều phối một màn (Phase 4.1): đọc <see cref="LevelDataSO.LevelType"/>, tạo <see cref="IWinCondition"/> tương ứng
    /// (<see cref="WinConditionFactory"/> — Journey: tới cổng ra; Purge: diệt hết địch → cổng mở → bước qua), gom
    /// <see cref="LevelContext"/> (cổng ra, địch, spawner) lúc vào màn. Thỏa điều kiện → khóa input gameplay, ghi save qua
    /// <see cref="StageProgress.CompleteStage"/>, bắn <see cref="LevelCompleted"/> + kênh SO, rồi (nếu có
    /// <see cref="LevelDataSO.NextLevel"/>) tải màn kế sau <see cref="_nextLevelDelay"/> giây.
    /// Không phải Singleton (CLAUDE.md 3.2). Đặt dưới <c>--- SYSTEMS ---</c>; menu Build Stage 01 tự gắn.
    /// </summary>
    public sealed class LevelManager : MonoBehaviour
    {
        // 1. Constants
        private const string MainMenuSceneName = "MainMenu";

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private LevelDataSO _level;

        [Header("References")]
        [Tooltip("Để trống = tự tìm ExitGate trong scene.")]
        [SerializeField] private ExitGate _exitGate;

        [Tooltip("Để trống = tự tìm StageProgress trong scene.")]
        [SerializeField] private StageProgress _stageProgress;

        [Tooltip("Qua màn thì chuyển sang map UI để Ninja đứng yên. Để trống = không khóa input.")]
        [SerializeField] private InputReaderSO _input;

        [Header("Flow")]
        [Tooltip("Chờ bấy nhiêu giây (thời gian thật) sau khi qua màn rồi mới tải màn kế.")]
        [SerializeField, Min(0f)] private float _nextLevelDelay = 2.5f;

        [Tooltip("Màn không có Next Level: qua màn xong về scene MainMenu.")]
        [SerializeField] private bool _returnToMainMenuAfterLastStage = true;

        [Header("Event Channels (tùy chọn)")]
        [Tooltip("OnLevelCompleted — Stage Clear UI, nhạc thắng.")]
        [SerializeField] private VoidEventChannelSO _levelCompletedChannel;

        [Tooltip("(còn lại, tổng) số địch ở màn Purge — HUD 6.1.")]
        [SerializeField] private IntIntEventChannelSO _objectiveProgressChannel;

        // 3. Private fields
        private IWinCondition _condition;

        // 4. Properties
        public LevelDataSO Level => _level;

        public bool IsCompleted { get; private set; }

        /// <summary>Thời gian chơi màn này (s, thời gian có scale) — cho màn Stage Clear.</summary>
        public float ElapsedTime { get; private set; }

        public IWinCondition Condition => _condition;

        // 5. Events
        public event Action LevelCompleted;

        /// <summary>(còn lại, tổng) — chỉ màn có mục tiêu đếm được (Purge).</summary>
        public event Action<int, int> ObjectiveProgressChanged;

        // 6. Unity lifecycle
        private void Start()
        {
#if UNITY_EDITOR
            if (_level == null)
            {
                // Scene dựng lúc Level_StageXX.asset còn lỗi (GUID script sai) lưu tham chiếu rỗng; sửa asset không vá
                // được scene. Trong Editor tự tìm LevelDataSO theo tên scene để chơi thử vẫn qua màn được.
                _level = FindLevelDataForScene(gameObject.scene.name);
                if (_level != null)
                {
                    GameLog.Warning($"[LevelManager] Field Level trống — tạm dùng {_level.name} (khớp tên scene). " +
                        "Chạy SecretMission ▸ Level ▸ Build All Stages để lưu tham chiếu vào scene.", this);
                }
            }
#endif
            if (_level == null)
            {
                GameLog.Warning("[LevelManager] Thiếu LevelDataSO — màn này không có điều kiện thắng.", this);
                return;
            }
            if (_exitGate == null)
            {
                _exitGate = FindAnyObjectByType<ExitGate>();
            }
            if (_stageProgress == null)
            {
                _stageProgress = FindAnyObjectByType<StageProgress>();
            }
            if (_exitGate != null)
            {
                _exitGate.UseInputIfMissing(_input);
            }

            // Start (không phải Awake) để EnemyController / EnemySpawner đã Awake xong.
            var enemies = new List<EnemyController>(
                FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude));
            var spawners = new List<EnemySpawner>(
                FindObjectsByType<EnemySpawner>(FindObjectsInactive.Exclude));

            var bosses = new List<IBoss>();
            foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
            {
                if (behaviour is IBoss boss)
                {
                    bosses.Add(boss);
                }
            }

            _condition = WinConditionFactory.Create(_level.LevelType);
            _condition.Completed += OnConditionCompleted;
            _condition.ProgressChanged += OnProgressChanged;
            // (0, 0) = màn không có mục tiêu đếm → HUD ẩn ô đếm địch; xóa giá trị kênh còn sót từ màn trước.
            // Purge raise số thật ngay trong Initialize.
            OnProgressChanged(0, 0);
            _condition.Initialize(new LevelContext(_exitGate, enemies, spawners, bosses));
            GameLog.Info($"[LevelManager] {_level.StageId}: {_level.LevelType}, {enemies.Count} địch, " +
                $"{spawners.Count} spawner, {bosses.Count} boss.", this);
        }

        private void Update()
        {
            if (!IsCompleted)
            {
                ElapsedTime += Time.deltaTime;
            }
        }

        private void OnDestroy()
        {
            if (_condition == null)
            {
                return;
            }
            _condition.Completed -= OnConditionCompleted;
            _condition.ProgressChanged -= OnProgressChanged;
            _condition.Dispose();
            _condition = null;
        }

        // 8. Private methods
        private void OnProgressChanged(int remaining, int total)
        {
            ObjectiveProgressChanged?.Invoke(remaining, total);
            if (_objectiveProgressChannel != null)
            {
                _objectiveProgressChannel.Raise(remaining, total);
            }
        }

        private void OnConditionCompleted()
        {
            if (IsCompleted)
            {
                return;
            }
            IsCompleted = true;
            GameLog.Info($"[LevelManager] ✔ Qua màn {_level.StageId} sau {ElapsedTime:0.0}s.", this);

            if (_input != null)
            {
                _input.EnableUIInput();
            }
            if (_stageProgress != null)
            {
                _stageProgress.CompleteStage();
            }
            LevelCompleted?.Invoke();
            if (_levelCompletedChannel != null)
            {
                _levelCompletedChannel.Raise();
            }

            LevelDataSO next = _level.NextLevel;
            if (next != null && !string.IsNullOrEmpty(next.SceneName))
            {
                StartCoroutine(LoadNextLevel(next.SceneName));
            }
            else if (_returnToMainMenuAfterLastStage)
            {
                // Màn cuối: về màn hình chính (6.2) — Continue / Stage Select ở đó.
                StartCoroutine(LoadNextLevel(MainMenuSceneName));
            }
        }

        private IEnumerator LoadNextLevel(string sceneName)
        {
            yield return new WaitForSecondsRealtime(_nextLevelDelay);
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                // Scene Loader + màn chuyển cảnh mực sumi-e (4.6 / 8.1) sẽ thay lời gọi trực tiếp này.
                SceneManager.LoadScene(sceneName);
                yield break;
            }
#if UNITY_EDITOR
            // Trong Editor: scene đã dựng nhưng chưa vào Build Profiles vẫn chuyển được, để chơi thử liền mạch.
            string scenePath = FindSceneAssetPath(sceneName);
            if (scenePath != null)
            {
                GameLog.Warning($"[LevelManager] '{sceneName}' chưa có trong Build Profiles — Editor vẫn tải từ " +
                    $"{scenePath}. Bản build sẽ không chuyển màn được.", this);
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scenePath,
                    new LoadSceneParameters(LoadSceneMode.Single));
                yield break;
            }
#endif
            GameLog.Error($"[LevelManager] Không tìm thấy scene '{sceneName}' — chưa dựng màn kế? Chạy menu " +
                "SecretMission ▸ Level ▸ Build All Stages rồi chơi lại.", this);
        }

#if UNITY_EDITOR
        private static LevelDataSO FindLevelDataForScene(string sceneName)
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:LevelDataSO"))
            {
                var data = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDataSO>(
                    UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (data != null && data.SceneName == sceneName)
                {
                    return data;
                }
            }
            return null;
        }

        private static string FindSceneAssetPath(string sceneName)
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"{sceneName} t:Scene"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
                {
                    return path;
                }
            }
            return null;
        }
#endif
    }
}

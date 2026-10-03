using UnityEngine;
using UnityEngine.SceneManagement;

namespace SecretMission.Core
{
    /// <summary>
    /// Đặt trong scene Bootstrap (build index 0). Manager Singleton nằm cùng scene đã chạy
    /// Awake trước Start, nên tại Start mọi service đã sẵn sàng → chuyển sang scene đầu tiên.
    /// </summary>
    public sealed class BootstrapLoader : MonoBehaviour
    {
        [Tooltip("Scene load sau khi khởi tạo Manager. Phải có trong Build Profiles / Build Settings.")]
        [SerializeField] private string _firstSceneName = "MainMenu";

        private void Start()
        {
            if (!Application.CanStreamedLevelBeLoaded(_firstSceneName))
            {
                GameLog.Error($"Bootstrap: scene '{_firstSceneName}' không có trong Build Settings.", this);
                return;
            }

            GameLog.Info($"Bootstrap xong → load '{_firstSceneName}'.");
            SceneManager.LoadSceneAsync(_firstSceneName, LoadSceneMode.Single);
        }
    }
}

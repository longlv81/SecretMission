using UnityEngine;

namespace SecretMission.Core
{
    /// <summary>
    /// Base cho Manager toàn cục (GameManager, AudioManager, SceneLoader, SaveManager, PoolManager).
    /// Chỉ Manager hệ thống mới được kế thừa — xem CLAUDE.md mục 3.2.
    /// Manager được đặt trong scene Bootstrap và sống qua mọi lần đổi scene.
    /// </summary>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        public static T Instance { get; private set; }

        public static bool HasInstance => Instance != null;

        protected virtual void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Bootstrap được load lại (vd. quay về từ Stage) → giữ bản cũ, hủy bản mới.
                Destroy(gameObject);
                return;
            }

            Instance = this as T;

            // DontDestroyOnLoad chỉ áp dụng cho root GameObject.
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        protected virtual void OnDestroy()
        {
            // Tránh Instance trỏ tới object đã hủy (thoát Play Mode, test teardown).
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}

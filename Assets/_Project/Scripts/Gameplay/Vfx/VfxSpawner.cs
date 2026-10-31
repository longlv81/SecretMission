using UnityEngine;
using UnityEngine.Pool;

namespace SecretMission.Gameplay.Vfx
{
    /// <summary>
    /// Spawn VFX <see cref="SpriteFlipbook"/> từ một prefab, có Object Pool (CLAUDE.md mục 3.5 — tránh
    /// Instantiate/Destroy gây GC spike). Instance nằm ở gốc scene, KHÔNG làm con của chủ thể → đứng yên trong world
    /// cho tới khi chạy hết rồi mới về pool; nhiều instance có thể sống cùng lúc (chém liên tục, nhiều nhân vật).
    /// Đặt trên root của chủ thể (vd. Player — vệt chém đòn 5).
    /// </summary>
    public sealed class VfxSpawner : MonoBehaviour
    {
        // 1. Constants
        private const int DefaultCapacity = 2;
        private const int MaxPoolSize = 8;

        // 2. Serialized fields
        [Tooltip("Prefab VFX (có SpriteFlipbook). Menu Build Player Animations (5.1) tự gán VFX_SenkoSlash cho Player.")]
        [SerializeField] private SpriteFlipbook _prefab;

        // 3. Private fields
        private ObjectPool<SpriteFlipbook> _pool;

        // 4. Properties
        public bool HasPrefab => _prefab != null;

        // 6. Unity lifecycle
        private void Awake()
        {
            _pool = new ObjectPool<SpriteFlipbook>(Create, OnGet, OnRelease, OnDestroyInstance,
                collectionCheck: false, defaultCapacity: DefaultCapacity, maxSize: MaxPoolSize);
        }

        private void OnDestroy()
        {
            // Instance đang rảnh trong pool bị hủy theo; instance đang chạy dở tự hủy khi xong (xem ReturnToPool).
            _pool?.Clear();
        }

        // 7. Public methods
        /// <summary>
        /// Phát một instance tại <paramref name="position"/> (world) theo hướng <paramref name="facing"/>.
        /// Trả về instance (để gắn thêm dữ liệu, vd. <see cref="SecretMission.Gameplay.Combat.SlashBurstDamage"/>), null nếu chưa gán prefab.
        /// </summary>
        public SpriteFlipbook Spawn(Vector2 position, int facing)
        {
            if (_prefab == null)
            {
                return null;
            }
            SpriteFlipbook instance = _pool.Get();
            instance.Play(new Vector3(position.x, position.y, _prefab.transform.position.z), facing);
            return instance;
        }

        // 8. Private methods
        private SpriteFlipbook Create()
        {
            // parent = null: không đi theo chủ thể.
            SpriteFlipbook instance = Instantiate(_prefab);
            instance.name = _prefab.name;
            instance.Finished += ReturnToPool;
            return instance;
        }

        private static void OnGet(SpriteFlipbook instance) => instance.gameObject.SetActive(true);

        private static void OnRelease(SpriteFlipbook instance) => instance.gameObject.SetActive(false);

        private static void OnDestroyInstance(SpriteFlipbook instance)
        {
            if (instance != null)
            {
                Destroy(instance.gameObject);
            }
        }

        private void ReturnToPool(SpriteFlipbook instance)
        {
            // Chủ thể đã bị hủy (chết, đổi scene) trong lúc VFX còn chạy → không còn pool để trả về.
            if (this == null || _pool == null)
            {
                Destroy(instance.gameObject);
                return;
            }
            _pool.Release(instance);
        }
    }
}

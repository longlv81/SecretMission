using SecretMission.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Bắn <see cref="Projectile"/> từ một prefab, có Object Pool (CLAUDE.md 3.5 — tránh Instantiate/Destroy gây GC spike).
    /// Đạn nằm ở gốc scene (không đi theo người ném). Kẻ ném bị hủy → đạn đang rảnh trong pool bị hủy theo, đạn đang bay
    /// tự hủy khi chạm đích. Đặt trên root kẻ địch có đòn tầm xa — <c>EnemyController</c> tự gắn khi
    /// <see cref="EnemyDataSO.HasRangedAttack"/>.
    /// </summary>
    public sealed class ProjectileLauncher : MonoBehaviour
    {
        // 1. Constants
        private const int DefaultCapacity = 3;
        private const int MaxPoolSize = 12;

        // 3. Private fields
        private ObjectPool<Projectile> _pool;
        private Projectile _prefab;

        // 6. Unity lifecycle
        private void OnDestroy()
        {
            _pool?.Clear();
            _pool = null;
        }

        // 7. Public methods
        /// <summary>
        /// Bắn một viên từ <paramref name="position"/> theo <paramref name="direction"/> (±1). Prefab thiếu component
        /// <see cref="Projectile"/> thì bỏ qua và trả null.
        /// </summary>
        public Projectile Fire(GameObject prefab, Vector2 position, int direction, float speed, float lifetime,
            AttackData attack, int targetMask)
        {
            if (!EnsurePool(prefab))
            {
                return null;
            }
            Projectile projectile = _pool.Get();
            var velocity = new Vector2((direction >= 0 ? 1f : -1f) * speed, 0f);
            projectile.Launch(position, velocity, attack, targetMask, gameObject, lifetime, ReturnToPool);
            return projectile;
        }

        // 8. Private methods
        private bool EnsurePool(GameObject prefab)
        {
            if (prefab == null || !prefab.TryGetComponent(out Projectile projectilePrefab))
            {
                return false;
            }
            if (_pool != null && _prefab == projectilePrefab)
            {
                return true;
            }

            // Đổi prefab (designer chỉnh trong Play Mode) → bỏ pool cũ.
            _pool?.Clear();
            _prefab = projectilePrefab;
            _pool = new ObjectPool<Projectile>(Create, OnGet, OnRelease, OnDestroyInstance,
                collectionCheck: false, defaultCapacity: DefaultCapacity, maxSize: MaxPoolSize);
            return true;
        }

        private Projectile Create()
        {
            Projectile instance = Instantiate(_prefab);
            instance.gameObject.SetActive(false);
            return instance;
        }

        private static void OnGet(Projectile projectile) => projectile.gameObject.SetActive(true);

        private static void OnRelease(Projectile projectile) => projectile.gameObject.SetActive(false);

        private static void OnDestroyInstance(Projectile projectile)
        {
            if (projectile != null)
            {
                Destroy(projectile.gameObject);
            }
        }

        private void ReturnToPool(Projectile projectile)
        {
            if (_pool == null || projectile == null)
            {
                if (projectile != null)
                {
                    Destroy(projectile.gameObject);
                }
                return;
            }
            _pool.Release(projectile);
        }
    }
}

using System;
using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Đạn bay thẳng (shuriken của Ninja đối thủ — Phase 3.4). Không dùng Rigidbody: mỗi bước vật lý quét một vòng tròn
    /// từ vị trí cũ tới vị trí mới (không xuyên qua mục tiêu khi bay nhanh). Trúng <see cref="Hurtbox"/> trên layer mục tiêu
    /// → gây sát thương theo <see cref="AttackData"/> rồi về pool; trúng địa hình rắn hoặc hết thời gian → về pool.
    /// Mục tiêu đang i-frames (Dash) thì đạn bay xuyên qua — lướt né shuriken là kỹ năng của người chơi.
    /// Sinh / tái sử dụng bởi <see cref="ProjectileLauncher"/> (Object Pool — CLAUDE.md 3.5).
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        // 1. Constants
        private const int HitCapacity = 4;

        // 2. Serialized fields
        [Tooltip("Bán kính va chạm (unit).")]
        [SerializeField, Min(0.01f)] private float _radius = 0.18f;

        [Header("Visual")]
        [Tooltip("Hình xoay (con có SpriteRenderer). Để trống = chính GameObject này.")]
        [SerializeField] private Transform _visual;

        [Tooltip("Xoay theo từng nấc (độ) thay vì mượt — giữ pixel art sắc nét.")]
        [SerializeField, Min(0f)] private float _spinStepDegrees = 45f;

        [Tooltip("Thời gian giữa hai nấc xoay (s).")]
        [SerializeField, Min(0.01f)] private float _spinStepInterval = 0.05f;

        // 3. Private fields
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[HitCapacity];
        private ContactFilter2D _filter;
        private Vector2 _velocity;
        private AttackData _attack;
        private GameObject _source;
        private Hurtbox _ignoredTarget;
        private float _lifetime;
        private float _spinTimer;
        private float _spinAngle;
        private Action<Projectile> _release;
        private bool _isFlying;

        // 4. Properties
        public bool IsFlying => _isFlying;

        // 5. Events
        /// <summary>Trúng mục tiêu (HitReaction khác Ignored) — SFX, VFX tia lửa.</summary>
        public event Action<Projectile, Hurtbox, HitReaction> Hit;

        // 6. Unity lifecycle
        private void Awake()
        {
            if (_visual == null)
            {
                _visual = transform;
            }
        }

        private void Update()
        {
            if (!_isFlying || _spinStepDegrees <= 0f)
            {
                return;
            }
            _spinTimer += Time.deltaTime;
            if (_spinTimer < _spinStepInterval)
            {
                return;
            }
            _spinTimer -= _spinStepInterval;
            // Bay sang phải thì xoay theo chiều kim đồng hồ (góc z âm) như lăn tới trước.
            _spinAngle -= Mathf.Sign(_velocity.x == 0f ? 1f : _velocity.x) * _spinStepDegrees;
            _visual.localRotation = Quaternion.Euler(0f, 0f, _spinAngle);
        }

        private void FixedUpdate()
        {
            if (!_isFlying)
            {
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            _lifetime -= deltaTime;
            if (_lifetime <= 0f)
            {
                Release();
                return;
            }

            Vector2 position = transform.position;
            Vector2 step = _velocity * deltaTime;
            float distance = step.magnitude;
            if (distance > 0f && Sweep(position, step / distance, distance))
            {
                return;
            }
            transform.position = position + step;
        }

        private void OnDisable() => _isFlying = false;

        // 7. Public methods
        /// <summary>
        /// Bắn từ <paramref name="position"/> với <paramref name="velocity"/>. <paramref name="targetMask"/>: layer mục tiêu
        /// (vd. <see cref="GameLayers.PlayerMask"/>); địa hình rắn luôn chặn đạn. <paramref name="release"/> trả đạn về pool.
        /// </summary>
        public void Launch(Vector2 position, Vector2 velocity, AttackData attack, int targetMask, GameObject source,
            float lifetime, Action<Projectile> release)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _velocity = velocity;
            _attack = attack;
            _source = source;
            _lifetime = lifetime;
            _release = release;
            _ignoredTarget = null;
            _spinTimer = 0f;
            _spinAngle = 0f;
            _visual.localRotation = Quaternion.identity;
            _filter = new ContactFilter2D { useTriggers = true };
            _filter.SetLayerMask(targetMask | GameLayers.SolidGroundMask);
            _isFlying = true;
        }

        // 8. Private methods
        /// <returns>true nếu đạn đã dừng (trúng mục tiêu / tường) ở bước này.</returns>
        private bool Sweep(Vector2 origin, Vector2 direction, float distance)
        {
            int count = Physics2D.CircleCast(origin, _radius, direction, _filter, _hits, distance);
            // Kết quả CircleCast xếp theo khoảng cách — xử lý vật gần nhất trước.
            for (int i = 0; i < count; i++)
            {
                Collider2D other = _hits[i].collider;
                if ((GameLayers.SolidGroundMask & (1 << other.gameObject.layer)) != 0)
                {
                    Release();
                    return true;
                }
                if (!other.TryGetComponent(out Hurtbox target) || target == _ignoredTarget)
                {
                    continue;
                }

                int facing = _velocity.x >= 0f ? 1 : -1;
                HitReaction reaction = target.ReceiveHit(DamageInfo.FromAttack(_attack, facing, _source));
                if (reaction == HitReaction.Ignored)
                {
                    // Mục tiêu đang i-frames: bay xuyên, không đánh lại họ khi i-frames vừa hết.
                    _ignoredTarget = target;
                    continue;
                }
                Hit?.Invoke(this, target, reaction);
                Release();
                return true;
            }
            return false;
        }

        private void Release()
        {
            _isFlying = false;
            Action<Projectile> release = _release;
            _release = null;
            if (release != null)
            {
                release(this);
            }
            else
            {
                // Launcher đã bị hủy (kẻ ném chết) — không còn pool để về.
                Destroy(gameObject);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_isFlying)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, _radius);
            }
        }
#endif
    }
}

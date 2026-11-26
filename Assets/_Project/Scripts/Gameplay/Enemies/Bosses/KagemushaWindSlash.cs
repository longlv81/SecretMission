using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Kiếm gió của Bão kiếm gió (Tempest, phase 3): bay ngang theo hướng boss đã khóa lúc tụ lực, không đuổi theo Ninja.
    /// Mỗi bước vật lý quét hộp va chạm (<c>KagemushaDataSO.WindSlash</c>: Hitbox Offset / Size) từ chỗ cũ tới chỗ mới
    /// trên địa hình rắn — chạm tường thì tan, không xuyên. Trúng Ninja đi qua <see cref="KagemushaBoss.TryTempestHit"/>
    /// (chung khóa với nhát chém gần cùng nhát, trừ chỗ trú, tôn trọng i-frames); trúng được nhận thì tan ngay. Hết
    /// <c>WindLifetime</c> / <c>WindMaxDistance</c> cũng tan. Tan = phát <c>WindImpact</c> (chỉ hình, không sát thương)
    /// rồi về pool của boss. Gốc object = chân (cùng pivot sprite với thân boss), sprite lật theo hướng bay.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class KagemushaWindSlash : MonoBehaviour
    {
        // 1. Constants
        private const string FlightState = "WindSlash";

        // 3. Private fields
        private KagemushaBoss _boss;
        private SpriteRenderer _renderer;
        private Animator _animator;
        private AttackData _attack;
        private int _direction = 1;
        private int _castId;
        private int _strike;
        private float _age;
        private float _travelled;

        // 4. Properties
        public bool IsFlying { get; private set; }

        public int CastId => _castId;

        // 6. Unity lifecycle
        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<Animator>();
        }

        private void FixedUpdate()
        {
            if (!IsFlying || _boss == null || _attack == null)
            {
                return;
            }
            float deltaTime = Time.fixedDeltaTime;
            KagemushaDataSO data = _boss.Data;
            float step = data.WindSpeed * deltaTime;
            Vector2 size = _attack.HitboxSize;
            Vector2 center = GetCenter();
            var direction = new Vector2(_direction, 0f);

            RaycastHit2D wall = Physics2D.BoxCast(center, size, 0f, direction, step, GameLayers.SolidGroundMask);
            if (wall.collider != null)
            {
                transform.position += (Vector3)(direction * wall.distance);
                Retire();
                return;
            }
            transform.position += (Vector3)(direction * step);
            _travelled += step;
            _age += deltaTime;

            if (_boss.TryTempestHit(_attack, GetCenter(), size, _castId, _strike, _direction))
            {
                Retire();
                return;
            }
            if (_age >= data.WindLifetime || _travelled >= data.WindMaxDistance)
            {
                Retire();
            }
        }

        // 7. Public methods
        /// <summary>Phóng từ <paramref name="rootPosition"/> (chân) theo <paramref name="direction"/> (±1).</summary>
        public void Launch(KagemushaBoss boss, Vector2 rootPosition, int direction, int castId, int strike)
        {
            // Bật trước: object tạo lúc tắt thì Awake chỉ chạy khi bật lần đầu.
            gameObject.SetActive(true);
            _boss = boss;
            _attack = boss.Data.WindSlash;
            _direction = direction >= 0 ? 1 : -1;
            _castId = castId;
            _strike = strike;
            _age = 0f;
            _travelled = 0f;
            transform.position = rootPosition;
            _renderer.flipX = _direction < 0;
            IsFlying = true;
            _animator.Play(FlightState, 0, 0f);
        }

        /// <summary>Tan ngay (WindImpact) — hết tầm, chạm tường, trúng Ninja.</summary>
        public void Retire()
        {
            if (!IsFlying)
            {
                return;
            }
            Despawn();
            if (_boss != null)
            {
                _boss.SpawnFx(KagemushaFxAnimation.WindImpact, transform.position, _direction < 0);
            }
        }

        /// <summary>Biến mất không hiệu ứng (hủy chiêu, boss chết / reset, tắt boss).</summary>
        public void Despawn()
        {
            IsFlying = false;
            gameObject.SetActive(false);
        }

        // 8. Private methods
        private Vector2 GetCenter() =>
            (Vector2)transform.position + new Vector2(_attack.HitboxOffset.x * _direction, _attack.HitboxOffset.y);

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!IsFlying || _attack == null)
            {
                return;
            }
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireCube(GetCenter(), _attack.HitboxSize);
        }
#endif
    }
}

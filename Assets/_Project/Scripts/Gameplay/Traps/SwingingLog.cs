using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Traps
{
    /// <summary>
    /// Khúc gỗ lắc (Phase 4.4): treo bằng dây ở gốc (GameObject này = điểm treo, có Rigidbody2D kinematic) và lắc như con
    /// lắc (<see cref="PendulumMotion"/>, góc / chu kỳ ở <see cref="TrapDataSO"/> ▸ Swing). Khúc gỗ là con có collider
    /// trigger trên layer Trap: Ninja chạm vào → mất máu, bị hất theo hướng gỗ đang lắc. Dash (i-frames) lướt qua được.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class SwingingLog : MonoBehaviour
    {
        // 2. Serialized fields
        [SerializeField] private TrapDataSO _data;

        [Tooltip("Lệch pha (0..1 chu kỳ) — đặt so le cho nhiều khúc gỗ liền nhau.")]
        [SerializeField, Range(0f, 1f)] private float _phase;

        // 3. Private fields
        private Rigidbody2D _body;
        private float _time;
        private float _angularVelocity;

        // 6. Unity lifecycle
        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
        }

        private void FixedUpdate()
        {
            if (_data == null)
            {
                return;
            }
            _time += Time.fixedDeltaTime;
            float angle = PendulumMotion.Angle(_time, _data.SwingAmplitude, _data.SwingPeriod, _phase);
            _angularVelocity = PendulumMotion.AngularVelocity(_time, _data.SwingAmplitude, _data.SwingPeriod, _phase);
            _body.MoveRotation(angle);
        }

        // Rigidbody2D nhận cả trigger của collider con (khúc gỗ).
        private void OnTriggerStay2D(Collider2D other)
        {
            if (_data == null)
            {
                return;
            }
            // Góc tăng (ngược chiều kim đồng hồ) → đầu dưới khúc gỗ đi sang phải.
            int facing;
            if (Mathf.Abs(_angularVelocity) > 1f)
            {
                facing = _angularVelocity > 0f ? 1 : -1;
            }
            else
            {
                Vector2 target = other.attachedRigidbody != null ? other.attachedRigidbody.position : (Vector2)other.transform.position;
                facing = TrapDamage.DirectionAway(_body.position, target);
            }
            TrapDamage.TryHitPlayer(other, _data.Hit, facing, gameObject);
        }
    }
}

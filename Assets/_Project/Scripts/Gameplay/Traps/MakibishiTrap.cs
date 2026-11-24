using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Traps
{
    /// <summary>
    /// Chông sắt makibishi rải trên sàn (Phase 4.4): collider trigger trên layer Trap. Ninja chạm vào → mất máu, bị hất
    /// lên và lùi ra xa tâm bãi chông. Hurt i-frames chặn trúng liên tục; Dash (i-frames) lướt qua được.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class MakibishiTrap : MonoBehaviour
    {
        // 2. Serialized fields
        [SerializeField] private TrapDataSO _data;

        // 6. Unity lifecycle
        // Stay (không chỉ Enter): đứng lì trên chông thì hết i-frames lại bị đâm tiếp.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (_data == null)
            {
                return;
            }
            Vector2 target = other.attachedRigidbody != null ? other.attachedRigidbody.position : (Vector2)other.transform.position;
            TrapDamage.TryHitPlayer(other, _data.Hit, TrapDamage.DirectionAway(transform.position, target), gameObject);
        }
    }
}

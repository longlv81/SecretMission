using UnityEngine;

namespace SecretMission.Core.Events
{
    /// <summary>Kênh sự kiện mang 1 số nguyên (vd. OnEnemyKilled → số địch còn lại).</summary>
    [CreateAssetMenu(menuName = "SecretMission/Events/Int Event Channel", fileName = "OnIntEvent")]
    public sealed class IntEventChannelSO : EventChannelSO<int>
    {
    }
}

using System;
using UnityEngine;

namespace SecretMission.Core.Events
{
    /// <summary>
    /// Kênh sự kiện (current, max) — dùng cho OnPlayerHealthChanged, OnPlayerStaminaChanged.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Events/Int Int Event Channel", fileName = "OnIntIntEvent")]
    public sealed class IntIntEventChannelSO : ScriptableObject
    {
        [TextArea]
        [SerializeField] private string _description;

        public event Action<int, int> Raised;

        public void Raise(int current, int max) => Raised?.Invoke(current, max);
    }
}

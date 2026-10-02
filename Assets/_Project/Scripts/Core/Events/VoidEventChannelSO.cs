using System;
using UnityEngine;

namespace SecretMission.Core.Events
{
    /// <summary>
    /// Kênh sự kiện không tham số (vd. OnPlayerDied, OnLevelCompleted).
    /// Đăng ký trong OnEnable, hủy trong OnDisable — xem CLAUDE.md mục 3.4.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Events/Void Event Channel", fileName = "OnEvent")]
    public sealed class VoidEventChannelSO : ScriptableObject
    {
        [TextArea]
        [SerializeField] private string _description;

        public event Action Raised;

        public void Raise() => Raised?.Invoke();
    }
}

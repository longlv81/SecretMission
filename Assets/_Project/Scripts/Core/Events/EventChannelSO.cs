using System;
using UnityEngine;

namespace SecretMission.Core.Events
{
    /// <summary>
    /// Base cho kênh sự kiện 1 tham số. Tạo class con không generic (Unity không tạo được
    /// asset từ class generic), vd. <see cref="IntEventChannelSO"/>.
    /// </summary>
    public abstract class EventChannelSO<T> : ScriptableObject
    {
        [TextArea]
        [SerializeField] private string _description;

        public event Action<T> Raised;

        public void Raise(T value) => Raised?.Invoke(value);
    }
}

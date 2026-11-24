using System;
using UnityEngine;

namespace SecretMission.Core.Events
{
    /// <summary>
    /// Kênh sự kiện (current, max) — dùng cho OnPlayerHealthChanged, OnPlayerStaminaChanged, OnObjectiveProgressChanged.
    /// Nhớ cặp giá trị gần nhất (<see cref="TryGetLast"/>) cho người nghe đăng ký muộn.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Events/Int Int Event Channel", fileName = "OnIntIntEvent")]
    public sealed class IntIntEventChannelSO : ScriptableObject
    {
        [TextArea]
        [SerializeField] private string _description;

        [NonSerialized] private bool _hasLast;
        [NonSerialized] private int _lastCurrent;
        [NonSerialized] private int _lastMax;

        public event Action<int, int> Raised;

        public void Raise(int current, int max)
        {
            _hasLast = true;
            _lastCurrent = current;
            _lastMax = max;
            Raised?.Invoke(current, max);
        }

        /// <summary>Cặp giá trị raise gần nhất trong phiên chơi này; false nếu chưa raise lần nào.</summary>
        public bool TryGetLast(out int current, out int max)
        {
            current = _lastCurrent;
            max = _lastMax;
            return _hasLast;
        }

        /// <summary>Quên giá trị cũ (asset SO sống qua nhiều lần vào Play Mode khi tắt Domain Reload).</summary>
        public void ClearLast()
        {
            _hasLast = false;
            _lastCurrent = 0;
            _lastMax = 0;
        }

        private void OnEnable() => ClearLast();
    }
}

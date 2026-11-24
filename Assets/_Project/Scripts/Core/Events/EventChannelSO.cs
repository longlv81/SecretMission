using System;
using UnityEngine;

namespace SecretMission.Core.Events
{
    /// <summary>
    /// Base cho kênh sự kiện 1 tham số. Tạo class con không generic (Unity không tạo được
    /// asset từ class generic), vd. <see cref="IntEventChannelSO"/>.
    /// Kênh nhớ giá trị raise gần nhất (<see cref="TryGetLast"/>) để người nghe đăng ký muộn (HUD bật sau Player)
    /// vẫn hiện đúng ngay — không cần chờ lần đổi kế tiếp.
    /// </summary>
    public abstract class EventChannelSO<T> : ScriptableObject
    {
        [TextArea]
        [SerializeField] private string _description;

        [NonSerialized] private bool _hasLast;
        [NonSerialized] private T _last;

        public event Action<T> Raised;

        public void Raise(T value)
        {
            _hasLast = true;
            _last = value;
            Raised?.Invoke(value);
        }

        /// <summary>Giá trị raise gần nhất trong phiên chơi này; false nếu chưa raise lần nào.</summary>
        public bool TryGetLast(out T value)
        {
            value = _last;
            return _hasLast;
        }

        /// <summary>Quên giá trị cũ (asset SO sống qua nhiều lần vào Play Mode khi tắt Domain Reload).</summary>
        public void ClearLast()
        {
            _hasLast = false;
            _last = default;
        }

        private void OnEnable() => ClearLast();
    }
}

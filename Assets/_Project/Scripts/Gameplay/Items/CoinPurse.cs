using System;
using SecretMission.Core.Events;
using UnityEngine;

namespace SecretMission.Gameplay.Items
{
    /// <summary>
    /// Túi tiền của Ninja (Phase 4.5): đếm mon / koban nhặt trong màn. Đặt trên root Player — <see cref="Pickup"/> tự gắn
    /// nếu thiếu. HUD nghe <see cref="CoinsChanged"/> hoặc kênh <see cref="_coinsChangedChannel"/>. Chưa ghi vào save.
    /// </summary>
    public sealed class CoinPurse : MonoBehaviour
    {
        // 2. Serialized fields
        [Tooltip("OnCoinsChanged — HUD đếm tiền (tùy chọn).")]
        [SerializeField] private IntEventChannelSO _coinsChangedChannel;

        // 4. Properties
        public int Coins { get; private set; }

        // 5. Events
        public event Action<int> CoinsChanged;

        // 7. Public methods
        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            Coins += amount;
            CoinsChanged?.Invoke(Coins);
            if (_coinsChangedChannel != null)
            {
                _coinsChangedChannel.Raise(Coins);
            }
        }
    }
}

using System;
using SecretMission.Core.Events;
using SecretMission.Core.Save;
using UnityEngine;

namespace SecretMission.Gameplay.Items
{
    /// <summary>
    /// Túi tiền của Ninja (Phase 4.5 / 6.4): đếm mon / koban. Đặt trên root Player — <see cref="Pickup"/> tự gắn nếu
    /// thiếu, menu Build HUD (6.1) lưu vào prefab kèm kênh. Tổng tiền nằm trong <c>save.json</c>
    /// (<see cref="SaveData.Coins"/>): vào màn thì đọc lại, mỗi lần nhặt thì ghi ngay — mang qua mọi stage, không mất khi
    /// tử trận. HUD nghe <see cref="CoinsChanged"/> hoặc kênh <see cref="_coinsChangedChannel"/>.
    /// </summary>
    public sealed class CoinPurse : MonoBehaviour
    {
        // 2. Serialized fields
        [Tooltip("OnCoinsChanged — HUD đếm tiền (tùy chọn).")]
        [SerializeField] private IntEventChannelSO _coinsChangedChannel;

        [Tooltip("Tắt = chỉ đếm trong màn, không đọc / ghi save (bù nhìn thử, test).")]
        [SerializeField] private bool _persistToSave = true;

        // 3. Private fields
        private SaveManager _save;
        private bool _isLoaded;

        // 4. Properties
        public int Coins { get; private set; }

        // 5. Events
        public event Action<int> CoinsChanged;

        // 6. Unity lifecycle
        private void Start() => EnsureLoaded();

        // 7. Public methods
        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            EnsureLoaded();
            Coins += amount;
            if (_save != null)
            {
                _save.RecordCoins(Coins);
            }
            RaiseChanged();
        }

        // 8. Private methods
        private void EnsureLoaded()
        {
            if (_isLoaded)
            {
                return;
            }
            _isLoaded = true;
            if (_persistToSave)
            {
                _save = SaveManager.GetOrCreate();
                Coins = Math.Max(Coins, _save.Data.Coins);
            }
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            CoinsChanged?.Invoke(Coins);
            if (_coinsChangedChannel != null)
            {
                _coinsChangedChannel.Raise(Coins);
            }
        }
    }
}

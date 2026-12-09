using System;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Gameplay.Items
{
    /// <summary>
    /// Vật phẩm nằm trong màn (Phase 4.5): collider trigger trên layer Interactable (chỉ va chạm Player). Ninja chạm vào →
    /// áp hiệu ứng của <see cref="ItemDataSO"/> (hồi máu qua <c>Health.Heal</c>, hồi thể lực qua
    /// <see cref="PlayerController.RestoreStamina"/>, cộng tiền vào <see cref="CoinPurse"/>) rồi biến mất. Đồ hồi phục
    /// nằm lại nếu Ninja đang đầy (<see cref="ItemDataSO.SkipWhenFull"/>). Hình nhấp nhô nhẹ (theo nấc 1 pixel).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Pickup : MonoBehaviour
    {
        // 1. Constants
        private const float PixelsPerUnit = 16f;

        // 2. Serialized fields
        [SerializeField] private ItemDataSO _item;

        [Header("Visual")]
        [Tooltip("Con có SpriteRenderer — nhấp nhô. Để trống = không nhấp nhô.")]
        [SerializeField] private Transform _visual;

        [Tooltip("Biên độ nhấp nhô (pixel).")]
        [SerializeField, Min(0f)] private float _bobPixels = 1f;

        [Tooltip("Chu kỳ nhấp nhô (s).")]
        [SerializeField, Min(0.1f)] private float _bobPeriod = 1.4f;

        // 3. Private fields
        private Vector3 _visualRestPosition;
        private float _phase;

        // 4. Properties
        public ItemDataSO Item => _item;

        // 5. Events
        /// <summary>Đã nhặt (SFX, VFX lấp lánh, đếm cho Stage Clear).</summary>
        public event Action<Pickup, PlayerController> Collected;

        // 6. Unity lifecycle
        private void Awake()
        {
            if (_visual != null)
            {
                _visualRestPosition = _visual.localPosition;
            }
            // Lệch pha theo vị trí để hàng đồng xu không nhấp nhô đồng loạt.
            _phase = transform.position.x * 0.37f;
        }

        private void Update()
        {
            if (_visual == null || _bobPixels <= 0f)
            {
                return;
            }
            float wave = Mathf.Sin((Time.time / _bobPeriod + _phase) * Mathf.PI * 2f);
            float offset = Mathf.Round(wave * _bobPixels) / PixelsPerUnit;
            _visual.localPosition = _visualRestPosition + new Vector3(0f, offset, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);

        // Đầy máu lúc chạm thì nằm lại — bị đánh xong đứng yên trên cơm nắm cũng nhặt được.
        private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

        // 8. Private methods
        private void TryCollect(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (_item == null || body == null || body.gameObject.layer != GameLayers.Player
                || !body.TryGetComponent(out PlayerController player) || player.IsDead)
            {
                return;
            }
            if (!Apply(player))
            {
                return;
            }
            Collected?.Invoke(this, player);
            gameObject.SetActive(false);
        }

        /// <returns>true nếu vật phẩm được dùng (biến mất).</returns>
        private bool Apply(PlayerController player)
        {
            bool canHeal = _item.HealAmount > 0 && player.Health.CurrentHealth < player.Health.MaxHealth;
            bool canRestore = _item.StaminaAmount > 0f && player.CurrentStamina < player.MaxStamina;
            bool hasCoins = _item.CoinValue > 0;
            if (_item.SkipWhenFull && !canHeal && !canRestore && !hasCoins)
            {
                return false;
            }

            if (_item.HealAmount > 0)
            {
                player.Health.Heal(_item.HealAmount);
            }
            if (_item.StaminaAmount > 0f)
            {
                player.RestoreStamina(_item.StaminaAmount);
            }
            if (hasCoins)
            {
                CoinPurse purse = player.TryGetComponent(out CoinPurse existing)
                    ? existing
                    : player.gameObject.AddComponent<CoinPurse>();
                purse.Add(_item.CoinValue);
            }
            return true;
        }
    }
}

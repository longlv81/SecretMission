using System;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Điểm B của màn (cổng Torii / mật đạo — Phase 4.2): collider trigger trên layer Interactable (chỉ va chạm Player).
    /// Người chơi bước vào khi cổng mở → <see cref="PlayerEntered"/>. Màn Purge (4.3) khóa cổng tới khi diệt hết địch:
    /// lúc khóa thì hiện <see cref="_sealVisual"/> (bùa niêm phong ofuda / chấn song), mở khóa thì ẩn đi. Nếu người chơi
    /// đang đứng trong cổng lúc mở khóa thì tính là đã bước vào ngay.
    /// <see cref="LevelManager"/> + <see cref="IWinCondition"/> quyết định khi nào qua màn — cổng chỉ báo sự kiện.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ExitGate : MonoBehaviour
    {
        // 2. Serialized fields
        [Tooltip("Hiện khi cổng bị niêm phong (màn Purge). Để trống nếu chưa có art.")]
        [SerializeField] private GameObject _sealVisual;

        [SerializeField] private bool _startsLocked;

        // 3. Private fields
        private Rigidbody2D _playerInside;

        // 4. Properties
        public bool IsLocked { get; private set; }

        // 5. Events
        /// <summary>Người chơi bước vào cổng đang mở.</summary>
        public event Action<Rigidbody2D> PlayerEntered;

        /// <summary>Đổi trạng thái khóa (true = vừa khóa) — SFX, VFX bùa cháy.</summary>
        public event Action<bool> LockChanged;

        // 6. Unity lifecycle
        private void Awake()
        {
            IsLocked = _startsLocked;
            RefreshSeal();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (body == null || body.gameObject.layer != GameLayers.Player)
            {
                return;
            }
            _playerInside = body;
            if (IsLocked)
            {
                return;
            }
            if (PlayerEntered == null)
            {
                // Không ai nghe: scene thiếu LevelManager (dựng trước Phase 4), hoặc LevelManager thiếu LevelDataSO nên
                // không tạo điều kiện thắng → chạm cổng không có tác dụng gì.
                LevelManager manager = FindAnyObjectByType<LevelManager>();
                string cause = manager == null
                    ? "Không có LevelManager trong scene"
                    : manager.Level == null
                        ? "LevelManager thiếu LevelDataSO (field Level trống)"
                        : $"LevelManager ({manager.Level.LevelType}) không nối với cổng này — cổng khác với field Exit Gate?";
                GameLog.Warning($"[ExitGate] {cause} — chạy lại menu SecretMission ▸ Level ▸ Build All Stages để cổng " +
                    "ra hoạt động.", this);
                return;
            }
            PlayerEntered.Invoke(body);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.attachedRigidbody == _playerInside)
            {
                _playerInside = null;
            }
        }

        // 7. Public methods
        public void Lock() => SetLocked(true);

        public void Unlock() => SetLocked(false);

        // 8. Private methods
        private void SetLocked(bool isLocked)
        {
            if (IsLocked == isLocked)
            {
                return;
            }
            IsLocked = isLocked;
            RefreshSeal();
            LockChanged?.Invoke(isLocked);
            if (!isLocked && _playerInside != null)
            {
                PlayerEntered?.Invoke(_playerInside);
            }
        }

        private void RefreshSeal()
        {
            if (_sealVisual != null)
            {
                _sealVisual.SetActive(IsLocked);
            }
        }
    }
}

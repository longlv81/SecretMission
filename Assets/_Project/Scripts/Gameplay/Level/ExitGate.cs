using System;
using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Điểm B của màn (cổng Torii / mật đạo — Phase 4.2): collider trigger trên layer Interactable (chỉ va chạm Player).
    /// Người chơi đứng trong cổng đang mở rồi **bấm Lên** (W / mũi tên Lên / cần analog hay D-pad lên — action Move)
    /// → <see cref="PlayerEntered"/>. Phải là lần bấm mới: giữ Lên từ trước khi bước vào không tính. Màn Purge (4.3) khóa
    /// cổng tới khi diệt hết địch: lúc khóa thì hiện <see cref="_sealVisual"/> (bùa niêm phong ofuda / chấn song), mở khóa
    /// thì ẩn đi. Thiếu <see cref="_input"/> (scene cũ) thì <see cref="LevelManager"/> gán giúp; vẫn thiếu thì chạm là vào.
    /// <see cref="LevelManager"/> + <see cref="IWinCondition"/> quyết định khi nào qua màn — cổng chỉ báo sự kiện.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ExitGate : MonoBehaviour
    {
        // 1. Constants
        /// <summary>Move.y từ mức này trở lên = đang bấm Lên (cần analog nghiêng hẳn lên, tránh bấm nhầm khi chạy chéo).</summary>
        private const float UpInputThreshold = 0.5f;

        // 2. Serialized fields
        [Tooltip("InputReader_Main — đọc Move.y để bấm Lên đi vào cổng.")]
        [SerializeField] private InputReaderSO _input;

        [Tooltip("Hiện khi cổng bị niêm phong (màn Purge). Để trống nếu chưa có art.")]
        [SerializeField] private GameObject _sealVisual;

        [SerializeField] private bool _startsLocked;

        // 3. Private fields
        private Rigidbody2D _playerInside;
        private bool _wasUpHeld;

        // 4. Properties
        public bool IsLocked { get; private set; }

        // 5. Events
        /// <summary>Người chơi đứng trong cổng đang mở và bấm Lên.</summary>
        public event Action<Rigidbody2D> PlayerEntered;

        /// <summary>Đổi trạng thái khóa (true = vừa khóa) — SFX, VFX bùa cháy.</summary>
        public event Action<bool> LockChanged;

        // 6. Unity lifecycle
        private void Awake()
        {
            IsLocked = _startsLocked;
            RefreshSeal();
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }
            bool isUpHeld = _input.Move.y >= UpInputThreshold;
            bool isUpPressed = isUpHeld && !_wasUpHeld;
            _wasUpHeld = isUpHeld;
            if (isUpPressed && _playerInside != null && !IsLocked)
            {
                Enter(_playerInside);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (body == null || body.gameObject.layer != GameLayers.Player)
            {
                return;
            }
            _playerInside = body;
            if (_input == null && !IsLocked)
            {
                // Scene cũ chưa gán InputReader → giữ kiểu chạm là vào.
                Enter(body);
            }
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

        /// <summary>Gán InputReader nếu cổng chưa có (scene dựng trước khi cổng cần bấm Lên).</summary>
        public void UseInputIfMissing(InputReaderSO input)
        {
            if (_input == null)
            {
                _input = input;
            }
        }

        // 8. Private methods
        private void Enter(Rigidbody2D body)
        {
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

        private void SetLocked(bool isLocked)
        {
            if (IsLocked == isLocked)
            {
                return;
            }
            IsLocked = isLocked;
            RefreshSeal();
            LockChanged?.Invoke(isLocked);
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

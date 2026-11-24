using System;
using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Traps
{
    /// <summary>
    /// Cửa sập bằng tre (Phase 4.4): một tấm sàn rắn (BoxCollider2D, layer Ground — đứng / bám mép được). Ninja hoặc kẻ địch
    /// đứng lên → rung báo hiệu <see cref="TrapDataSO.TrapdoorShakeTime"/> → sập (tắt collider, tấm ván quay xuống quanh bản
    /// lề) → sau <see cref="TrapDataSO.TrapdoorOpenTime"/> và khi ô cửa trống thì đóng lại. Logic ở <see cref="TrapdoorCycle"/>.
    /// Đặt dưới hố gai / hào để thành bẫy thật; tự nó không gây sát thương.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class BambooTrapdoor : MonoBehaviour
    {
        // 1. Constants
        private const float PixelsPerUnit = 16f;

        /// <summary>Chân phải nằm trên mặt ván trong khoảng này (unit) mới tính là đứng lên (không tính đụng cạnh).</summary>
        private const float StandTolerance = 0.1f;

        /// <summary>Thiếu TrapDataSO thì dùng tạm (bằng giá trị mặc định của TrapDataSO).</summary>
        private const float FallbackShakeTime = 0.45f;
        private const float FallbackOpenTime = 2.5f;

        // 2. Serialized fields
        [SerializeField] private TrapDataSO _data;

        [Header("Visual")]
        [Tooltip("Tấm ván (con có SpriteRenderer), gốc đặt ở bản lề — quay xuống khi sập.")]
        [SerializeField] private Transform _panel;

        [Tooltip("Góc tấm ván khi mở (độ, âm = quay theo chiều kim đồng hồ).")]
        [SerializeField] private float _openAngle = -80f;

        [Tooltip("Biên độ rung khi báo hiệu (pixel).")]
        [SerializeField, Min(0f)] private float _shakePixels = 1f;

        [Tooltip("Đổi hướng rung mỗi bấy nhiêu giây.")]
        [SerializeField, Min(0.01f)] private float _shakeInterval = 0.04f;

        // 3. Private fields
        private BoxCollider2D _collider;
        private TrapdoorCycle _cycle;
        private Vector3 _panelRestPosition;
        private TrapdoorPhase _shownPhase = TrapdoorPhase.Closed;

        // 4. Properties
        public TrapdoorPhase Phase => _cycle != null ? _cycle.Phase : TrapdoorPhase.Closed;

        // 5. Events
        /// <summary>Đổi pha (SFX tre kẽo kẹt khi rung, rắc khi sập).</summary>
        public event Action<TrapdoorPhase> PhaseChanged;

        // 6. Unity lifecycle
        private void Awake()
        {
            _collider = GetComponent<BoxCollider2D>();
            _cycle = new TrapdoorCycle(GetShakeTime(), GetOpenTime());
            if (_panel != null)
            {
                _panelRestPosition = _panel.localPosition;
            }
        }

        private void FixedUpdate()
        {
            if (_cycle.Phase == TrapdoorPhase.Closed)
            {
                return;
            }
            _cycle.Configure(GetShakeTime(), GetOpenTime());
            bool isOccupied = _cycle.Phase == TrapdoorPhase.Open && IsOccupied();
            _cycle.Tick(Time.fixedDeltaTime, isOccupied);
            ApplyPhase();
        }

        private void Update()
        {
            if (_panel == null || _cycle.Phase != TrapdoorPhase.Shaking || _shakePixels <= 0f)
            {
                return;
            }
            // Rung theo nấc pixel để giữ nét pixel art.
            int step = Mathf.FloorToInt(_cycle.PhaseTime / _shakeInterval);
            float offset = (step % 2 == 0 ? 1f : -1f) * _shakePixels / PixelsPerUnit;
            _panel.localPosition = _panelRestPosition + new Vector3(offset, 0f, 0f);
        }

        private void OnCollisionEnter2D(Collision2D collision) => CheckStepOn(collision);

        private void OnCollisionStay2D(Collision2D collision) => CheckStepOn(collision);

        // 8. Private methods
        private void CheckStepOn(Collision2D collision)
        {
            if (_cycle.Phase != TrapdoorPhase.Closed)
            {
                return;
            }
            int layer = collision.gameObject.layer;
            if (layer != GameLayers.Player && layer != GameLayers.Enemy)
            {
                return;
            }
            // Chỉ khi chân ở trên mặt ván (đụng cạnh bên không tính).
            if (collision.collider.bounds.min.y < _collider.bounds.max.y - StandTolerance)
            {
                return;
            }
            if (_cycle.Trigger())
            {
                ApplyPhase();
            }
        }

        private bool IsOccupied()
        {
            Bounds bounds = _collider.bounds;
            return Physics2D.OverlapBox(bounds.center, bounds.size, 0f, GameLayers.PlayerMask | GameLayers.EnemyMask) != null;
        }

        private void ApplyPhase()
        {
            TrapdoorPhase phase = _cycle.Phase;
            if (phase == _shownPhase)
            {
                return;
            }
            _shownPhase = phase;
            _collider.enabled = phase != TrapdoorPhase.Open;
            if (_panel != null)
            {
                _panel.localPosition = _panelRestPosition;
                _panel.localRotation = Quaternion.Euler(0f, 0f, phase == TrapdoorPhase.Open ? _openAngle : 0f);
            }
            PhaseChanged?.Invoke(phase);
        }

        private float GetShakeTime() => _data != null ? _data.TrapdoorShakeTime : FallbackShakeTime;

        private float GetOpenTime() => _data != null ? _data.TrapdoorOpenTime : FallbackOpenTime;
    }
}

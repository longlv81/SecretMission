using System;
using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Thông số một đòn trong chuỗi Katana. Timing hình ảnh (frame, hitbox bật/tắt) nằm trong
    /// AnimationClip; ở đây chỉ là số liệu cân bằng gameplay (CLAUDE.md 3.1 – không hard-code).
    /// </summary>
    [Serializable]
    public sealed class KatanaAttackStep
    {
        [SerializeField] private string _displayName;
        [Tooltip("Tên state trong Player_AC (Animator.Play).")]
        [SerializeField] private string _animationState;

        [Header("Damage")]
        [SerializeField, Min(0)] private int _damagePerHit = 1;
        [Tooltip("Số hit lên mỗi mục tiêu. Đòn 3 (2 vòng chém) và đòn 5 (liên trảm) > 1.")]
        [SerializeField, Min(1)] private int _hitCount = 1;
        [SerializeField] private Vector2 _knockbackDirection = Vector2.right;
        [SerializeField, Min(0f)] private float _knockbackForce = 2f;
        [Tooltip("Khựng hình khi trúng (giây) – CLAUDE.md 1.2: 0.05–0.1.")]
        [SerializeField, Range(0f, 0.2f)] private float _hitStop = 0.05f;

        [Header("Movement")]
        [Tooltip("Quãng lướt tới giữa LungeStart → LungeEnd (unit).")]
        [SerializeField, Min(0f)] private float _lungeDistance;
        [Tooltip("Bất tử trong lúc lướt.")]
        [SerializeField] private bool _isInvulnerableDuringLunge;
        [Tooltip("Lướt xuyên qua kẻ địch (Player ↔ Enemy vốn không va chạm thân – CLAUDE.md 3.6).")]
        [SerializeField] private bool _canPassThroughEnemies;

        [Header("Combo")]
        [Tooltip("Thời gian (giây) sau ComboWindowOpen còn nhận input nối đòn kế tiếp.")]
        [SerializeField, Min(0f)] private float _comboWindow = 0.35f;

        public string DisplayName => _displayName;
        public string AnimationState => _animationState;
        public int DamagePerHit => _damagePerHit;
        public int HitCount => _hitCount;
        public Vector2 KnockbackDirection => _knockbackDirection;
        public float KnockbackForce => _knockbackForce;
        public float HitStop => _hitStop;
        public float LungeDistance => _lungeDistance;
        public bool IsInvulnerableDuringLunge => _isInvulnerableDuringLunge;
        public bool CanPassThroughEnemies => _canPassThroughEnemies;
        public float ComboWindow => _comboWindow;
    }

    /// <summary>
    /// Chuỗi combo Katana của Ninja tóc trắng (5 đòn – xem Docs/Characters/Player_Ninja.md).
    /// Asset: Assets/_Project/Data/Player/KatanaCombo_Gekka.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Player/Katana Combo", fileName = "KatanaCombo_")]
    public sealed class KatanaComboSO : ScriptableObject
    {
        [Tooltip("Input Attack nhấn trước khi combo window mở vẫn được ghi nhận trong khoảng này.")]
        [SerializeField, Min(0f)] private float _inputBufferTime = 0.15f;
        [Tooltip("Hết combo window mà không nối đòn → phát state này (tra kiếm).")]
        [SerializeField] private string _sheatheState = "Sheathe";
        [SerializeField] private KatanaAttackStep[] _steps = Array.Empty<KatanaAttackStep>();

        public float InputBufferTime => _inputBufferTime;
        public string SheatheState => _sheatheState;
        public int StepCount => _steps.Length;

        /// <param name="index">0-based: 0 = đòn 1.</param>
        public KatanaAttackStep GetStep(int index) => _steps[index];
    }
}

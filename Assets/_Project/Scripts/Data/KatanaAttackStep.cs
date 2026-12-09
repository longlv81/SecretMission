using System;
using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Số liệu một đòn trong combo Katana "Gekka" (CLAUDE.md mục 1.2). Timing hình ảnh (frame, lúc bắt đầu /
    /// kết thúc lướt, lúc mở combo window) nằm trong Animation Event của clip — ở đây chỉ là số cân bằng gameplay.
    /// Phần tử thứ i của <see cref="PlayerStatsSO"/>.ComboSteps ứng với clip <c>Attack{i+1}</c>.
    /// </summary>
    [Serializable]
    public sealed class KatanaAttackStep
    {
        [Tooltip("Tên đòn (chỉ để đọc trong Inspector).")]
        [SerializeField] private string _displayName;

        [Tooltip("Sau khi clip đòn này kết thúc, còn khoảng này (s) để bấm Attack nối đòn kế; quá hạn thì tra kiếm, về đòn 1.")]
        [SerializeField, Min(0f)] private float _comboWindow = 0.25f;

        [Tooltip("Vận tốc lướt tới (unit/s) giữa event LungeStart → LungeEnd của clip. 0 = không lướt. " +
                 "Quãng lướt = vận tốc × thời lượng đoạn đó trong clip (vd. đòn 5: 35 × 0.1 s = 3.5 unit).")]
        [SerializeField, Min(0f)] private float _lungeSpeed;

        [Tooltip("Bất tử (i-frames) trong lúc lướt — đòn 5 lướt xuyên qua kẻ địch.")]
        [SerializeField] private bool _isInvulnerableDuringLunge;

        [Tooltip("Sát thương, poise damage, đẩy lùi và vùng chém — áp trong đoạn HitboxOpen → HitboxClose của clip.")]
        [SerializeField] private AttackData _hit = new AttackData();

        public KatanaAttackStep()
        {
        }

        public KatanaAttackStep(string displayName, float comboWindow, float lungeSpeed, bool isInvulnerableDuringLunge,
            AttackData hit)
        {
            _displayName = displayName;
            _comboWindow = comboWindow;
            _lungeSpeed = lungeSpeed;
            _isInvulnerableDuringLunge = isInvulnerableDuringLunge;
            _hit = hit ?? new AttackData();
        }

        public string DisplayName => _displayName;
        public float ComboWindow => _comboWindow;
        public float LungeSpeed => _lungeSpeed;
        public bool IsInvulnerableDuringLunge => _isInvulnerableDuringLunge;
        public AttackData Hit => _hit;
    }
}

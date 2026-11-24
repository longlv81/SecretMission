using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Số liệu bẫy (Phase 4.4). Mỗi loại bẫy một asset <c>Data/Traps/TrapData_&lt;Tên&gt;.asset</c>; component bẫy chỉ đọc
    /// phần liên quan: chông makibishi dùng <see cref="Hit"/>; cửa sập tre dùng <i>Trapdoor</i>; khúc gỗ lắc dùng
    /// <see cref="Hit"/> + <i>Swing</i>.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Trap Data", fileName = "TrapData_New")]
    public sealed class TrapDataSO : ScriptableObject
    {
        // 2. Serialized fields
        [Header("Damage")]
        [Tooltip("Sát thương khi chạm. Hurt i-frames của Ninja chặn trúng liên tục; Dash i-frames lướt qua an toàn.")]
        [SerializeField] private AttackData _hit = new AttackData(15, 0f, false, 6f, 9f, Vector2.zero, Vector2.zero);

        [Header("Trapdoor (cửa sập tre)")]
        [Tooltip("Rung báo hiệu bấy nhiêu giây sau khi có người đứng lên rồi mới sập (s).")]
        [SerializeField, Min(0f)] private float _trapdoorShakeTime = 0.45f;

        [Tooltip("Mở bấy nhiêu giây rồi đóng lại (s). Còn ai chồng lên ô cửa thì chờ tới khi trống.")]
        [SerializeField, Min(0.1f)] private float _trapdoorOpenTime = 2.5f;

        [Header("Swing (khúc gỗ lắc)")]
        [Tooltip("Góc lắc tối đa mỗi bên (độ).")]
        [SerializeField, Range(0f, 89f)] private float _swingAmplitude = 60f;

        [Tooltip("Thời gian một chu kỳ qua lại (s).")]
        [SerializeField, Min(0.1f)] private float _swingPeriod = 2.6f;

        // 4. Properties
        public AttackData Hit => _hit;
        public float TrapdoorShakeTime => _trapdoorShakeTime;
        public float TrapdoorOpenTime => _trapdoorOpenTime;
        public float SwingAmplitude => _swingAmplitude;
        public float SwingPeriod => _swingPeriod;
    }
}

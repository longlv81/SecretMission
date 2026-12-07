using System;
using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Số liệu một nhẫn thuật: chuỗi ấn tay kích hoạt, giá Ki và đòn gây ra (sóng chấn động của Gama / lưới chém Kuji).
    /// Thời điểm (rơi xuống, phóng chém) do art quyết định — xem <c>Player_Ninja_Redesign_Gameplay.json</c>.
    /// </summary>
    [Serializable]
    public sealed class NinjutsuData
    {
        [Tooltip("Tên hiển thị (khóa dịch — tiếng Anh, chỉ ASCII).")]
        [SerializeField] private string _displayName;

        [Tooltip("Chuỗi ấn tay trong thế kết ấn. Nhập đúng thứ tự là thi triển; sai một ấn là tan ấn.")]
        [SerializeField] private SealDirection[] _seals = Array.Empty<SealDirection>();

        [Tooltip("Ki tiêu khi thuật được phóng ra (bị đánh ngắt trước đó thì không mất Ki).")]
        [SerializeField, Min(0f)] private float _kiCost = 100f;

        [Tooltip("Sát thương, poise, đẩy lùi và vùng trúng. Gama: hộp quanh điểm cóc đáp (gốc = chân Ninja, quay mặt phải). " +
                 "Kuji: hộp quanh tâm lưới chém bay (Offset không dùng).")]
        [SerializeField] private AttackData _hit = new AttackData();

        public NinjutsuData()
        {
        }

        public NinjutsuData(string displayName, SealDirection[] seals, float kiCost, AttackData hit)
        {
            _displayName = displayName;
            _seals = seals ?? Array.Empty<SealDirection>();
            _kiCost = kiCost;
            _hit = hit ?? new AttackData();
        }

        public string DisplayName => _displayName;
        public SealDirection[] Seals => _seals;
        public float KiCost => _kiCost;
        public AttackData Hit => _hit;
    }
}

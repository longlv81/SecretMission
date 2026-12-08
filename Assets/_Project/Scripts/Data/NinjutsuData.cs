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

        [Tooltip("Chuỗi ấn tay trong thế kết ấn. Nhập đúng thứ tự là thi triển; sai một ấn thì chuỗi xóa về đầu (vẫn giữ thế).")]
        [SerializeField] private SealDirection[] _seals = Array.Empty<SealDirection>();

        [Tooltip("Ki tiêu khi thuật được phóng ra, tính theo tỉ lệ trần Ki (0.5 = nửa thanh). Bị đánh ngắt trước đó thì không mất Ki.")]
        [SerializeField, Range(0f, 1f)] private float _kiCostRatio = 0.5f;

        [Tooltip("Sát thương, poise, đẩy lùi và vùng trúng. Gama: hộp quanh điểm cóc đáp (gốc = chân Ninja, quay mặt phải). " +
                 "Kuji: hộp quanh tâm lưới chém bay (Offset không dùng).")]
        [SerializeField] private AttackData _hit = new AttackData();

        public NinjutsuData()
        {
        }

        public NinjutsuData(string displayName, SealDirection[] seals, float kiCostRatio, AttackData hit)
        {
            _displayName = displayName;
            _seals = seals ?? Array.Empty<SealDirection>();
            _kiCostRatio = kiCostRatio;
            _hit = hit ?? new AttackData();
        }

        public string DisplayName => _displayName;
        public SealDirection[] Seals => _seals;
        /// <summary>Giá Ki theo tỉ lệ trần (0–1).</summary>
        public float KiCostRatio => _kiCostRatio;
        public AttackData Hit => _hit;

        /// <summary>Giá Ki thật cho trần <paramref name="maxKi"/>.</summary>
        public float GetKiCost(float maxKi) => Mathf.Clamp01(_kiCostRatio) * Mathf.Max(0f, maxKi);
    }
}

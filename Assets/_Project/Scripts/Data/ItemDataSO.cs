using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Vật phẩm nhặt được (Phase 4.5): cơm nắm onigiri / bình sake hồi máu, trà xanh / dango hồi thể lực, đồng mon /
    /// thỏi koban cộng tiền. Một vật phẩm có thể làm nhiều việc cùng lúc. Asset: <c>Data/Items/ItemData_&lt;Tên&gt;.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Item Data", fileName = "ItemData_New")]
    public sealed class ItemDataSO : ScriptableObject
    {
        // 2. Serialized fields
        [SerializeField] private string _displayName = string.Empty;

        [Header("Effects")]
        [Tooltip("Hồi bấy nhiêu máu (Ninja 100 HP).")]
        [SerializeField, Min(0)] private int _healAmount;

        [Tooltip("Hồi bấy nhiêu thể lực.")]
        [SerializeField, Min(0f)] private float _staminaAmount;

        [Tooltip("Cộng bấy nhiêu tiền (mon).")]
        [SerializeField, Min(0)] private int _coinValue;

        [Header("Pickup Rules")]
        [Tooltip("Đầy máu + đầy thể lực thì để vật phẩm hồi phục nằm lại (không phí). Tiền thì luôn nhặt.")]
        [SerializeField] private bool _skipWhenFull = true;

        // 4. Properties
        public string DisplayName => _displayName;
        public int HealAmount => _healAmount;
        public float StaminaAmount => _staminaAmount;
        public int CoinValue => _coinValue;
        public bool SkipWhenFull => _skipWhenFull;
    }
}

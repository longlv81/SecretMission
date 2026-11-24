using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Spawning
{
    /// <summary>
    /// Factory (CLAUDE.md 3.5): tạo kẻ địch từ <see cref="EnemyDataSO"/> — prefab lấy ở <see cref="EnemyDataSO.Prefab"/>.
    /// Tách việc tạo đối tượng khỏi logic màn (<see cref="EnemySpawner"/>, sau này LevelManager / màn Purge).
    /// </summary>
    public static class EnemyFactory
    {
        /// <param name="facing">+1 nhìn phải, -1 nhìn trái, 0 giữ hướng của prefab.</param>
        /// <returns>Controller của địch vừa tạo, hoặc null nếu dữ liệu thiếu prefab / prefab không có EnemyController.</returns>
        public static EnemyController Create(EnemyDataSO data, Vector2 position, int facing, Transform parent = null)
        {
            if (data == null || data.Prefab == null)
            {
                GameLog.Warning($"[EnemyFactory] {(data != null ? data.name : "EnemyDataSO null")} chưa gán Prefab (mục Spawning).");
                return null;
            }

            // Instantiate chạy Awake của root lẫn con (EnemyAnimator) ngay — HomePosition lấy đúng vị trí sinh.
            GameObject instance = Object.Instantiate(data.Prefab, position, Quaternion.identity, parent);
            if (!instance.TryGetComponent(out EnemyController controller))
            {
                GameLog.Error($"[EnemyFactory] Prefab {data.Prefab.name} không có EnemyController — hủy.", instance);
                Object.Destroy(instance);
                return null;
            }
            if (controller.Data != data)
            {
                GameLog.Warning($"[EnemyFactory] Prefab {data.Prefab.name} đang trỏ tới {(controller.Data != null ? controller.Data.name : "null")}, " +
                    $"không phải {data.name} — AI dùng số liệu của prefab.", instance);
            }
            if (facing != 0 && controller.enabled)
            {
                controller.Face(facing);
            }
            return controller;
        }
    }
}

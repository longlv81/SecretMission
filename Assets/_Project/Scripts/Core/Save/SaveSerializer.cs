using System;
using UnityEngine;

namespace SecretMission.Core.Save
{
    /// <summary>
    /// Chuyển <see cref="SaveData"/> ↔ JSON bằng <see cref="JsonUtility"/> và nâng cấp file save cũ.
    /// Không ném exception: JSON hỏng hoặc của bản game mới hơn → trả về false để <see cref="SaveService"/> xử lý.
    /// </summary>
    public static class SaveSerializer
    {
        public static string ToJson(SaveData data) => JsonUtility.ToJson(data, true);

        public static bool TryFromJson(string json, out SaveData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            SaveData parsed;
            try
            {
                parsed = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException)
            {
                // JsonUtility ném ArgumentException khi JSON sai cú pháp.
                return false;
            }

            // Version > hiện tại = save từ bản game mới hơn → coi như không đọc được.
            if (parsed == null || parsed.Version <= 0 || parsed.Version > SaveData.CurrentVersion)
            {
                return false;
            }

            Migrate(parsed);
            parsed.Normalize();
            data = parsed;
            return true;
        }

        /// <summary>
        /// Nâng cấp từng bước: <c>if (data.Version == 1) { ...; data.Version = 2; }</c>.
        /// </summary>
        private static void Migrate(SaveData data)
        {
            if (data.Version < 2)
            {
                // v1 → v2: thêm _coins. File cũ không có field này → JsonUtility để 0, đúng là "chưa có tiền".
                data.Version = 2;
            }
            data.Version = SaveData.CurrentVersion;
        }
    }
}

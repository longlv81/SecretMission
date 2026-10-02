using System.Diagnostics;
using Object = UnityEngine.Object;

namespace SecretMission.Core
{
    /// <summary>
    /// Wrapper Debug.Log — lời gọi bị compiler loại bỏ hoàn toàn trong bản build release
    /// (không tốn chi phí tạo chuỗi); giữ lại trong Editor và code variant Debug. Xem CLAUDE.md mục 4.4.
    /// Error luôn được giữ vì cần cho crash report.
    /// </summary>
    public static class GameLog
    {
        private const string Prefix = "[SecretMission] ";

        [Conditional("UNITY_EDITOR"), Conditional("DEBUG")]
        public static void Info(string message, Object context = null) =>
            UnityEngine.Debug.Log(Prefix + message, context);

        [Conditional("UNITY_EDITOR"), Conditional("DEBUG")]
        public static void Warning(string message, Object context = null) =>
            UnityEngine.Debug.LogWarning(Prefix + message, context);

        public static void Error(string message, Object context = null) =>
            UnityEngine.Debug.LogError(Prefix + message, context);
    }
}

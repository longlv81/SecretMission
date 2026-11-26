using UnityEngine;

namespace SecretMission.Core.Events
{
    /// <summary>
    /// Kênh sự kiện mang 1 chuỗi — vd. <c>OnBossEncounterChanged</c>: tên boss khi vào trận, chuỗi rỗng khi trận kết thúc
    /// (thắng hoặc reset sau khi người chơi tử trận). Nhớ giá trị gần nhất cho người nghe đăng ký muộn.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Events/String Event Channel", fileName = "OnStringEvent")]
    public sealed class StringEventChannelSO : EventChannelSO<string>
    {
    }
}

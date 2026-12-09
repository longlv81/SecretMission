namespace SecretMission.Data
{
    /// <summary>
    /// Đội binh chủng của kẻ địch theo vũ khí chính — gom loại địch thành nhóm (thư mục asset, spawner, màn Purge...).
    /// Giá trị lưu số trong asset: chỉ thêm giá trị mới ở cuối, không đổi số của giá trị cũ.
    /// </summary>
    public enum EnemyCorps
    {
        /// <summary>Chưa xếp đội.</summary>
        Unassigned = 0,

        /// <summary>Đội giáo (yari-gumi): lính Ashigaru và đội trưởng Kumigashira.</summary>
        Yari = 1,

        /// <summary>Đội kiếm: Samurai cầm katana hai tay.</summary>
        Katana = 2,
    }
}

namespace SecretMission.Core.Save
{
    /// <summary>
    /// Nơi đặt chuỗi JSON của file save. Bản thật: <see cref="FileSaveStorage"/>; test dùng bản trong bộ nhớ.
    /// Sau này thêm Unity Cloud Save chỉ cần một implementation mới.
    /// </summary>
    public interface ISaveStorage
    {
        /// <summary>Đọc file save chính. false nếu chưa có hoặc không đọc được.</summary>
        bool TryRead(out string json);

        /// <summary>Đọc bản sao lưu (bản trước lần ghi gần nhất).</summary>
        bool TryReadBackup(out string json);

        /// <summary>Ghi an toàn: bản chính cũ trở thành bản sao lưu. Ném IOException nếu thất bại.</summary>
        void Write(string json);

        /// <summary>Xóa cả bản chính và bản sao lưu.</summary>
        void Delete();
    }
}

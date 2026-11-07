namespace SecretMission.Core.Save
{
    /// <summary>Kết quả <see cref="SaveService.Load"/>.</summary>
    public enum SaveLoadResult
    {
        /// <summary>Chưa có file save → tiến trình mới.</summary>
        NoSave,

        /// <summary>Đọc file save chính thành công.</summary>
        Loaded,

        /// <summary>File chính hỏng, đã khôi phục từ bản sao lưu <c>.bak</c>.</summary>
        RestoredFromBackup,

        /// <summary>Cả hai đều hỏng → tiến trình mới (file hỏng bị ghi đè ở lần lưu sau).</summary>
        Corrupted,
    }
}

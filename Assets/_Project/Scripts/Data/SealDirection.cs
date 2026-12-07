namespace SecretMission.Data
{
    /// <summary>
    /// Một ấn tay (kết ấn) trong lúc giữ thế HandSeal — bấm một hướng (WASD / mũi tên / cần analog / D-pad).
    /// Art dùng cùng một động tác HandSealInput cho mọi hướng (HandSeal_State.json).
    /// </summary>
    public enum SealDirection
    {
        None,
        Up,
        Down,
        Left,
        Right,
    }
}

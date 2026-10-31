namespace SecretMission.Gameplay.Enemies
{
    /// <summary>
    /// Bộ animation chung của mọi kẻ địch cận chiến (tên state trong Animator Controller = tên enum).
    /// Đòn đánh luôn là chuỗi Telegraph (báo hiệu) → Attack (đòn ra, có HitboxOpen/Close) → Recover.
    /// Art của từng loại địch có thể đặt tên khác cho clip (vd. Ashigaru: sheet <c>Thrust</c> ↔ state <c>Attack</c>)
    /// — tool Editor của loại đó tự map khi sinh Animator Controller.
    /// </summary>
    public enum EnemyAnimation
    {
        Idle,
        Walk,
        Chase,
        Turn,
        Telegraph,
        Attack,
        Recover,
        HurtLight,
        HurtHeavy,
        Death,
    }
}

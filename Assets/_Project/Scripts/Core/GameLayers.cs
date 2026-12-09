namespace SecretMission.Core
{
    /// <summary>
    /// Nguồn duy nhất cho Physics Layer &amp; Sorting Layer của dự án (CLAUDE.md mục 3.6, 5.3).
    /// Index được cố định để code dùng const thay vì LayerMask.NameToLayer() lúc runtime.
    /// Đổi tên/thứ tự ở đây thì chạy lại menu SecretMission ▸ Setup ▸ Setup Layers (0.5).
    /// </summary>
    public static class GameLayers
    {
        // ── Physics Layers (user layer 6–13; 0–5 là built-in của Unity) ──
        public const int Default = 0;
        public const int Player = 6;
        public const int Enemy = 7;
        public const int PlayerHitbox = 8;
        public const int EnemyHitbox = 9;
        public const int Ground = 10;
        public const int OneWayPlatform = 11;
        public const int Trap = 12;
        public const int Interactable = 13;

        public const string PlayerName = "Player";
        public const string EnemyName = "Enemy";
        public const string PlayerHitboxName = "PlayerHitbox";
        public const string EnemyHitboxName = "EnemyHitbox";
        public const string GroundName = "Ground";
        public const string OneWayPlatformName = "OneWayPlatform";
        public const string TrapName = "Trap";
        public const string InteractableName = "Interactable";

        // ── Masks dùng cho Raycast / OverlapBox (ground check, hitbox query...) ──
        public const int GroundMask = (1 << Ground) | (1 << OneWayPlatform);
        public const int SolidGroundMask = 1 << Ground;
        public const int PlayerMask = 1 << Player;
        public const int EnemyMask = 1 << Enemy;

        /// <summary>Sorting Layer, xếp từ sau ra trước (CLAUDE.md mục 5.3).</summary>
        public static class Sorting
        {
            public const string Background = "Background";
            public const string Midground = "Midground";
            public const string Props = "Props";
            public const string Enemies = "Enemies";
            public const string Player = "Player";
            public const string Vfx = "VFX";
            public const string Foreground = "Foreground";
            public const string UI = "UI";
        }
    }
}

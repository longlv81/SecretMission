namespace SecretMission.Gameplay.Combat
{
    /// <summary>Đối tượng nhận sát thương được (Player, Enemy, bù nhìn rơm, đồ phá được...).</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        HitReaction TakeDamage(in DamageInfo info);
    }
}

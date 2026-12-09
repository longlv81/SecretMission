// Animation event bridge only; a boss/arena consumer supplies gameplay behavior.
using System;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    public enum KagemushaCue
    {
        ReleaseSmokeBomb = 1,
        RevealDecoys = 2,
        ClearDecoys = 3,
        ArmorRemoved = 4,
        LanternWarning = 8,
        LanternRelease = 9,
        FireImpact = 10,
        FireExtinguished = 11,
        DecoyBurstStarted = 12,
        LungeStart = 13,
        LungeStop = 14,
        UnarmoredPoseReady = 5,
        LockStompTarget = 15,
        StompTakeoff = 16,
        StompImpact = 17,
        TeleportWarning = 18,
        TeleportVanish = 19,
        TeleportRelocate = 20,
        TeleportReveal = 21,
        ReserveTempestEscape = 6,
        PowerUpStarted = 22,
        ReleaseWindSlashOne = 23,
        ReleaseWindSlashTwo = 24,
        ReleaseWindSlashThree = 25,
        PowerUpEnded = 26,
    }

    /// <summary>Place beside the Animator; cancels open damage windows on interruption/disable.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class KagemushaAnimationEvents : MonoBehaviour
    {
        public bool IsHitboxOpen { get; private set; }
        public event Action<int> HitboxOpened;
        public event Action HitboxClosed;
        public event Action<KagemushaCue> CueRaised;

        public void CancelAttack()
        {
            CloseWindow();
            GetComponent<KagemushaTraceVisual>()?.Clear();
        }

        private void CloseWindow()
        {
            if (!IsHitboxOpen) return;
            IsHitboxOpen = false;
            HitboxClosed?.Invoke();
        }

        private void OnDisable() => CancelAttack();

        private void HitboxOpen(int attackId)
        {
            CloseWindow();
            IsHitboxOpen = true;
            HitboxOpened?.Invoke(attackId);
        }

        private void HitboxClose() => CloseWindow();

        private void BossCue(int cueId)
        {
            if (Enum.IsDefined(typeof(KagemushaCue), cueId))
                CueRaised?.Invoke((KagemushaCue)cueId);
        }
    }
}

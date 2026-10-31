using System.Collections.Generic;
using SecretMission.Data;
using SecretMission.Gameplay.Vfx;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Sát thương "nổ" của vệt chém đòn 5 (Senkō Rengiri) — đặt trên prefab <c>VFX_SenkoSlash</c> cạnh
    /// <see cref="SpriteFlipbook"/>. Lúc spawn, <see cref="Arm"/> chụp lại danh sách mục tiêu mà <see cref="Hitbox"/>
    /// của người chém đã trúng trong đoạn lướt; tới frame cue (vệt chém nổ) thì đánh thêm 1 lần lên đúng các mục tiêu đó.
    /// Mỗi instance giữ danh sách riêng → nhiều vệt chém cùng lúc không lẫn mục tiêu, và vệt vẫn nổ đúng chỗ
    /// kể cả khi người chém đã Nhảy / Dash cắt ngang đòn.
    /// </summary>
    [RequireComponent(typeof(SpriteFlipbook))]
    public sealed class SlashBurstDamage : MonoBehaviour
    {
        // 1. Constants
        private const int TargetCapacity = 8;

        // 3. Private fields
        private readonly List<Hurtbox> _targets = new(TargetCapacity);
        private SpriteFlipbook _flipbook;
        private Hitbox _source;
        private AttackData _attack;
        private int _facing = 1;

        // 6. Unity lifecycle
        private void Awake() => _flipbook = GetComponent<SpriteFlipbook>();

        private void OnEnable() => _flipbook.Cued += OnCued;

        private void OnDisable()
        {
            _flipbook.Cued -= OnCued;
            Disarm();
        }

        // 7. Public methods
        /// <summary>Gọi ngay sau khi spawn: nổ bằng <paramref name="attack"/> lên các mục tiêu <paramref name="source"/> vừa trúng.</summary>
        public void Arm(Hitbox source, AttackData attack, int facing)
        {
            _source = source;
            _attack = attack;
            _facing = facing >= 0 ? 1 : -1;
            _targets.Clear();
            if (source != null)
            {
                source.CopyHitTargets(_targets);
            }
        }

        // 8. Private methods
        private void OnCued(SpriteFlipbook _)
        {
            // Người chém đã bị hủy thì thôi — DamageInfo cần Source còn sống (hướng knockback, ghi nhận kill).
            if (_source != null && _attack != null)
            {
                _source.Rehit(_targets, _attack, _facing);
            }
            Disarm();
        }

        private void Disarm()
        {
            _targets.Clear();
            _source = null;
            _attack = null;
        }
    }
}

using System;
using System.Collections.Generic;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Vùng gây sát thương của đòn đánh (CLAUDE.md mục 3.6). Chủ thể gọi <see cref="Open"/> / <see cref="Close"/>
    /// theo Animation Event HitboxOpen / HitboxClose. Trong lúc mở, mỗi bước vật lý quét một hộp (kích thước và vị trí
    /// theo <see cref="AttackData"/> của đòn, lật theo hướng nhìn) trên layer mục tiêu — không cần collider trigger con,
    /// mỗi đòn có vùng chém riêng. Mỗi lần mở chỉ trúng mỗi mục tiêu 1 lần; danh sách mục tiêu giữ tới lần mở kế
    /// để <see cref="RehitAll"/> đánh thêm (đòn kết liễu nhiều hit).
    /// Đặt trên root (cùng chỗ với chủ thể); gốc vùng chém = <c>transform.position</c> (chân).
    /// </summary>
    public sealed class Hitbox : MonoBehaviour
    {
        // 1. Constants
        private const int OverlapCapacity = 8;

#if UNITY_EDITOR
        private static readonly Color OpenColor = new Color(1f, 0.2f, 0.2f, 0.9f);
#endif

        // 2. Serialized fields
        [Tooltip("Layer bị quét. Chủ thể tự đặt khi khởi tạo (Player → Enemy, Enemy → Player).")]
        [SerializeField] private LayerMask _targetMask;

        // 3. Private fields
        private readonly Collider2D[] _overlapResults = new Collider2D[OverlapCapacity];
        private readonly List<Hurtbox> _hitTargets = new(OverlapCapacity);
        private ContactFilter2D _filter;
        private IDamageable _self;
        private AttackData _attack;
        private int _facing = 1;

        // 4. Properties
        public bool IsOpen { get; private set; }

        // 5. Events
        /// <summary>Mỗi lần đòn trúng một mục tiêu và được nhận — dùng cho Hit-Stop, Camera Shake, VFX (Phase 2.3).</summary>
        public event Action<Hurtbox, HitReaction> Hit;

        // 6. Unity lifecycle
        private void Awake()
        {
            _self = GetComponentInParent<IDamageable>();
            RebuildFilter();
        }

        private void FixedUpdate()
        {
            if (IsOpen)
            {
                Sweep();
            }
        }

        private void OnDisable() => Close();

        // 7. Public methods
        public void SetTargetMask(int mask)
        {
            _targetMask = mask;
            RebuildFilter();
        }

        /// <summary>Mở vùng chém của đòn mới (xóa danh sách đã trúng) và quét ngay frame này.</summary>
        public void Open(AttackData attack, int facing)
        {
            if (attack == null)
            {
                return;
            }
            _attack = attack;
            _facing = facing >= 0 ? 1 : -1;
            _hitTargets.Clear();
            IsOpen = true;
            Sweep();
        }

        public void Close() => IsOpen = false;

        /// <summary>
        /// Đánh một lần tại hộp có tâm <paramref name="center"/> (world) — không mở vùng chém theo thời gian
        /// (sóng chấn động Gama no Jutsu tại điểm cóc đáp). Kích thước theo <see cref="AttackData.HitboxSize"/>.
        /// </summary>
        public void Strike(AttackData attack, Vector2 center, int facing)
        {
            if (attack == null)
            {
                return;
            }
            int direction = facing >= 0 ? 1 : -1;
            var info = DamageInfo.FromAttack(attack, direction, gameObject);
            int count = Physics2D.OverlapBox(center, attack.HitboxSize, 0f, _filter, _overlapResults);
            for (int i = 0; i < count; i++)
            {
                if (_overlapResults[i].TryGetComponent(out Hurtbox target) && target.Owner != _self)
                {
                    Deliver(target, info);
                }
            }
        }

        /// <summary>Đánh thêm một lần bằng <paramref name="attack"/> lên mọi mục tiêu đã trúng ở lần mở gần nhất.</summary>
        public void RehitAll(AttackData attack, int facing) => Rehit(_hitTargets, attack, facing);

        /// <summary>
        /// Chép các mục tiêu đã trúng ở lần mở gần nhất vào <paramref name="destination"/> (không xóa trước) —
        /// để hiệu ứng gây sát thương trễ giữ danh sách riêng, không bị lần mở kế tiếp xóa mất.
        /// </summary>
        public void CopyHitTargets(List<Hurtbox> destination)
        {
            for (int i = 0; i < _hitTargets.Count; i++)
            {
                if (_hitTargets[i] != null)
                {
                    destination.Add(_hitTargets[i]);
                }
            }
        }

        /// <summary>
        /// Đánh thêm một lần bằng <paramref name="attack"/> lên <paramref name="targets"/> (bỏ mục tiêu đã bị hủy khỏi
        /// danh sách). Trúng vẫn phát <see cref="Hit"/> như đòn thường.
        /// </summary>
        public void Rehit(List<Hurtbox> targets, AttackData attack, int facing)
        {
            if (attack == null || targets == null)
            {
                return;
            }
            var info = DamageInfo.FromAttack(attack, facing >= 0 ? 1 : -1, gameObject);
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                Hurtbox target = targets[i];
                if (target == null)
                {
                    targets.RemoveAt(i);
                    continue;
                }
                Deliver(target, info);
            }
        }

        // 8. Private methods
        private void RebuildFilter()
        {
            // Hurtbox có thể là collider thân (không trigger) hoặc trigger riêng.
            _filter = new ContactFilter2D { useTriggers = true };
            _filter.SetLayerMask(_targetMask);
        }

        private Vector2 GetCenter() =>
            (Vector2)transform.position + new Vector2(_attack.HitboxOffset.x * _facing, _attack.HitboxOffset.y);

        private void Sweep()
        {
            int count = Physics2D.OverlapBox(GetCenter(), _attack.HitboxSize, 0f, _filter, _overlapResults);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = _overlapResults[i];
                if (!other.TryGetComponent(out Hurtbox target) || target.Owner == _self || _hitTargets.Contains(target))
                {
                    continue;
                }

                // Ghi nhận cả khi mục tiêu đang i-frames: đòn này không đánh lại họ khi i-frames vừa hết.
                _hitTargets.Add(target);
                Deliver(target, DamageInfo.FromAttack(_attack, _facing, gameObject));
            }
        }

        private void Deliver(Hurtbox target, in DamageInfo info)
        {
            HitReaction reaction = target.ReceiveHit(info);
            if (reaction != HitReaction.Ignored)
            {
                Hit?.Invoke(target, reaction);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!IsOpen || _attack == null)
            {
                return;
            }
            Gizmos.color = OpenColor;
            Gizmos.DrawWireCube(GetCenter(), _attack.HitboxSize);
        }
#endif
    }
}

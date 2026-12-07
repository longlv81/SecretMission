using System;
using System.Collections.Generic;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Lưới chín nhát Kuji-kiri (5 nhát dọc cong + 4 nhát ngang, mỗi nhát một SpriteRenderer con — art
    /// <c>Redesign/projectiles/KujiCut_*.png</c>). Bay thẳng về trước <see cref="_travel"/> trong <see cref="_lifetime"/>,
    /// hiện dần / mờ dần theo art (<c>Ninjutsu.json</c> ▸ kuji), xuyên địa hình (là nhẫn thuật, không phải vật thể).
    /// Mỗi bước vật lý quét một hộp quanh tâm lưới trên layer Enemy; mỗi mục tiêu trúng một lần, giao qua
    /// <see cref="Hitbox"/> của Ninja nên Hit-Stop / rung camera chạy như nhát chém thường.
    /// Prefab <c>Prefabs/VFX/Jutsu_Kuji.prefab</c> dựng bởi menu Build Player Animations (5.1). Đặt ở gốc scene.
    /// </summary>
    public sealed class KujiCutWave : MonoBehaviour
    {
        // 1. Constants
        private const int OverlapCapacity = 8;

        // 2. Serialized fields
        [Tooltip("Các nhát chém con (dựng bởi menu 5.1).")]
        [SerializeField] private SpriteRenderer[] _cuts = Array.Empty<SpriteRenderer>();

        [Tooltip("Tâm lưới lúc phóng so với chân Ninja (unit, quay mặt phải) — Ninjutsu.json ▸ kuji.originOffset.")]
        [SerializeField] private Vector2 _launchOffset = new(1.44f, 1.28f);

        [Tooltip("Quãng bay (unit, quay mặt phải).")]
        [SerializeField] private Vector2 _travel = new(9.21f, 0f);

        [SerializeField, Min(0.01f)] private float _lifetime = 0.9f;
        [SerializeField, Min(0f)] private float _fadeInTime = 0.05f;
        [SerializeField, Min(0f)] private float _fadeOutStart = 0.65f;

        // 3. Private fields
        private readonly Collider2D[] _overlapResults = new Collider2D[OverlapCapacity];
        private readonly List<Hurtbox> _hitTargets = new(OverlapCapacity);
        private readonly List<Hurtbox> _deliverBuffer = new(1);
        private ContactFilter2D _filter;
        private Hitbox _owner;
        private AttackData _attack;
        private Vector2 _origin;
        private int _facing = 1;
        private float _elapsed;

        // 4. Properties
        public bool IsFlying { get; private set; }

        // 6. Unity lifecycle
        private void Update()
        {
            if (!IsFlying)
            {
                return;
            }
            _elapsed += Time.deltaTime;
            if (_elapsed >= _lifetime)
            {
                Stop();
                return;
            }
            float t = _elapsed / _lifetime;
            transform.position = _origin + new Vector2(_travel.x * _facing, _travel.y) * t;
            ApplyAlpha(Alpha(_elapsed));
        }

        private void FixedUpdate()
        {
            if (IsFlying && _owner != null)
            {
                Sweep();
            }
        }

        // 7. Public methods
        /// <summary>
        /// Phóng lưới chém từ chân Ninja <paramref name="feet"/> (world, cộng <see cref="_launchOffset"/> lật theo hướng) theo <paramref name="facing"/>. Sát thương / vùng trúng
        /// (<see cref="AttackData.HitboxSize"/> quanh tâm lưới) theo <paramref name="attack"/>; giao qua
        /// <paramref name="owner"/> (Hitbox của Ninja — dùng chung bộ lọc layer mục tiêu).
        /// </summary>
        public void Launch(Vector2 feet, int facing, AttackData attack, Hitbox owner, int targetMask)
        {
            gameObject.SetActive(true);
            _facing = facing < 0 ? -1 : 1;
            Vector2 origin = feet + new Vector2(_launchOffset.x * _facing, _launchOffset.y);
            _origin = origin;
            _attack = attack;
            _owner = owner;
            _filter = new ContactFilter2D { useTriggers = true };
            _filter.SetLayerMask(targetMask);
            _hitTargets.Clear();
            _elapsed = 0f;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * _facing;
            transform.localScale = scale;
            transform.position = origin;
            ApplyAlpha(Alpha(0f));
            IsFlying = true;
        }

        public void Stop()
        {
            IsFlying = false;
            gameObject.SetActive(false);
        }

        // 8. Private methods
        private float Alpha(float time)
        {
            if (_fadeInTime > 0f && time < _fadeInTime)
            {
                return time / _fadeInTime;
            }
            if (time > _fadeOutStart && _lifetime > _fadeOutStart)
            {
                return 1f - (time - _fadeOutStart) / (_lifetime - _fadeOutStart);
            }
            return 1f;
        }

        private void ApplyAlpha(float alpha)
        {
            for (int i = 0; i < _cuts.Length; i++)
            {
                if (_cuts[i] == null)
                {
                    continue;
                }
                Color color = _cuts[i].color;
                color.a = Mathf.Clamp01(alpha);
                _cuts[i].color = color;
            }
        }

        private void Sweep()
        {
            if (_attack == null)
            {
                return;
            }
            int count = Physics2D.OverlapBox(transform.position, _attack.HitboxSize, 0f, _filter, _overlapResults);
            for (int i = 0; i < count; i++)
            {
                if (!_overlapResults[i].TryGetComponent(out Hurtbox target) || _hitTargets.Contains(target))
                {
                    continue;
                }
                _hitTargets.Add(target);
                _deliverBuffer.Clear();
                _deliverBuffer.Add(target);
                _owner.Rehit(_deliverBuffer, _attack, _facing);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (IsFlying && _attack != null)
            {
                Gizmos.color = new Color(0.6f, 0.8f, 1f, 0.9f);
                Gizmos.DrawWireCube(transform.position, _attack.HitboxSize);
            }
        }
#endif
    }
}

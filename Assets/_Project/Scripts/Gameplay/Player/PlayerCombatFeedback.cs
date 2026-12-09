using SecretMission.Core.Timing;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using Unity.Cinemachine;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Cảm giác lực của đòn (Phase 2.3) phía Ninja:
    /// <list type="bullet">
    /// <item>Katana chém trúng (<see cref="Hitbox.Hit"/>) → Hit-Stop + rung camera theo hướng chém; mạnh dần theo kết quả
    /// (trúng thường / làm ngã khuỵu / kết liễu).</item>
    /// <item>Ninja bị đánh (<see cref="Health.Damaged"/>) → Hit-Stop + rung mạnh hơn theo hướng bị đẩy.</item>
    /// </list>
    /// Đẩy lùi đã có từ 2.1 (<see cref="DamageInfo.KnockbackVelocity"/>), flash trắng ở <see cref="HitFlash"/>.
    /// Số liệu ở <see cref="PlayerStatsSO"/> ▸ Hit Feel. Rung camera = <see cref="CinemachineImpulseSource"/> trên Player,
    /// <c>CinemachineImpulseListener</c> trên <c>CM_FollowPlayer</c> (menu 1.6 gắn; thiếu thì tự gắn lúc chạy).
    /// Đặt trên root Player — <see cref="PlayerController"/> tự gắn nếu prefab thiếu.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health), typeof(Hitbox))]
    public sealed class PlayerCombatFeedback : MonoBehaviour
    {
        // 1. Constants
        /// <summary>Rung khi bị đánh: thêm thành phần dọc (tỉ lệ so với lực) để cú rung "nặng" hơn rung ngang thuần.</summary>
        private const float VerticalShakeRatio = 0.5f;

        // 3. Private fields
        private PlayerController _controller;
        private Health _health;
        private Hitbox _hitbox;
        private CinemachineImpulseSource _impulse;

        // 6. Unity lifecycle
        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _hitbox = GetComponent<Hitbox>();
            if (!TryGetComponent(out _impulse))
            {
                _impulse = gameObject.AddComponent<CinemachineImpulseSource>();
                ConfigureImpulse(_impulse);
            }
        }

        private void OnEnable()
        {
            _hitbox.Hit += OnHitLanded;
            _health.Damaged += OnDamaged;
        }

        private void Start()
        {
            // Rung vẫn chạy trong lúc Hit-Stop (timeScale ≈ 0) — nếu không, cú rung bị "nén" lại tới sau khi khựng xong.
            CinemachineImpulseManager.Instance.IgnoreTimeScale = true;
            EnsureImpulseListener();
        }

        private void OnDisable()
        {
            _hitbox.Hit -= OnHitLanded;
            _health.Damaged -= OnDamaged;
        }

        // 7. Public methods
        /// <summary>Dạng rung: giật mạnh rồi tắt nhanh (Recoil), như nhau mọi khoảng cách. Menu Setup Combat dùng chung.</summary>
        public static void ConfigureImpulse(CinemachineImpulseSource impulse)
        {
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Recoil;
            impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        }

        /// <summary>Rung camera dọc (cóc Gama đáp đất) — không Hit-Stop.</summary>
        public void Rumble(float strength)
        {
            if (strength > 0f)
            {
                Feedback(0f, new Vector2(0f, -strength));
            }
        }

        // 8. Private methods
        private PlayerStatsSO Stats => _controller.Stats;

        private void OnHitLanded(Hurtbox target, HitReaction reaction)
        {
            float hitStop;
            float shake;
            switch (reaction)
            {
                case HitReaction.Killed:
                    hitStop = Stats.HitStopKill;
                    shake = Stats.ShakeKill;
                    break;
                case HitReaction.Knockdown:
                    hitStop = Stats.HitStopHeavy;
                    shake = Stats.ShakeHeavy;
                    break;
                default:
                    hitStop = Stats.HitStopLight;
                    shake = Stats.ShakeLight;
                    break;
            }

            // Rung theo hướng từ Ninja tới mục tiêu (nhát chém "đẩy" khung hình đi).
            float direction = target != null && target.transform.position.x < transform.position.x ? -1f : 1f;
            Feedback(hitStop, new Vector2(direction * shake, 0f));
        }

        private void OnDamaged(DamageInfo info, HitReaction reaction)
        {
            Vector2 knockback = info.KnockbackDirection;
            float x = Mathf.Approximately(knockback.x, 0f) ? 0f : Mathf.Sign(knockback.x);
            float shake = Stats.HurtShake;
            Feedback(Stats.HurtHitStop, new Vector2(x * shake, -shake * VerticalShakeRatio));
        }

        private void Feedback(float hitStop, Vector2 shakeVelocity)
        {
            if (hitStop > 0f)
            {
                HitStopManager.GetOrCreate().Request(hitStop, Stats.HitStopTimeScale);
            }
            if (shakeVelocity.sqrMagnitude > 0f)
            {
                _impulse.ImpulseDefinition.ImpulseDuration = Stats.ShakeDuration;
                _impulse.GenerateImpulseWithVelocity(shakeVelocity);
            }
        }

        /// <summary>Scene dựng trước Phase 2.3 chưa có listener trên camera ảo → gắn một lần lúc vào màn.</summary>
        private static void EnsureImpulseListener()
        {
            if (FindAnyObjectByType<CinemachineImpulseListener>() != null)
            {
                return;
            }
            CinemachineCamera virtualCamera = FindAnyObjectByType<CinemachineCamera>();
            if (virtualCamera != null)
            {
                virtualCamera.gameObject.AddComponent<CinemachineImpulseListener>();
            }
        }
    }
}

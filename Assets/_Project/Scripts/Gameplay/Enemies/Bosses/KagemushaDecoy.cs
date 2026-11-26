using SecretMission.Core;
using SecretMission.Gameplay.Combat;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Bóng thế thân Phase 2 (bom khói): bản sao con <c>Visual</c> của boss (cùng sprite, nhuộm màu
    /// <c>KagemushaDataSO.DecoyTint</c>), đứng lệch một khoảng cố định so với boss thật và diễn y hệt boss (đi, chém, nhảy)
    /// nên người chơi chỉ phân biệt được bằng <b>bóng sàn</b> — chỉ boss thật có. Không gây sát thương (không có Hitbox).
    /// Trúng một đòn → vỡ (clip DecoyBurst, 450 ms) rồi tan thành khói. Hết <c>DecoyLifetime</c> cũng tan.
    /// <see cref="KagemushaBoss"/> tạo sẵn (<see cref="Create"/>) và bật / tắt khi cần.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class KagemushaDecoy : MonoBehaviour, IDamageable
    {
        // 3. Private fields
        private KagemushaBoss _boss;
        private KagemushaAnimator _animator;
        private Vector2 _offset;
        private float _lifetime;
        private bool _isBursting;

        // 4. Properties
        public bool IsAlive => gameObject.activeInHierarchy && !_isBursting;

        public bool IsActive => gameObject.activeSelf;

        // 6. Unity lifecycle
        private void Update()
        {
            if (_isBursting)
            {
                if (_animator.IsFinished)
                {
                    Dismiss();
                }
                return;
            }
            _lifetime -= Time.deltaTime;
            if (_lifetime <= 0f)
            {
                Dismiss();
            }
        }

        private void LateUpdate()
        {
            if (_isBursting || _boss == null)
            {
                return;
            }
            // Đứng lệch cố định so với boss thật — boss bước / nhảy thì bóng cũng bước / nhảy theo.
            Vector2 position = _boss.Position + _offset;
            position.x = _boss.ClampToFloor(position.x);
            transform.position = position;
            if (_boss.CanTurn && _boss.HasTarget)
            {
                _animator.Face(_boss.TargetPosition.x >= position.x ? 1 : -1);
            }
        }

        private void OnDisable()
        {
            if (_boss != null && _boss.Animator != null)
            {
                _boss.Animator.Played -= OnBossPlayed;
            }
        }

        // 7. Public methods
        /// <summary>Tạo một bóng (tắt sẵn) từ con Visual của boss. Gọi lúc boss Awake — trước mọi flash trắng.</summary>
        public static KagemushaDecoy Create(KagemushaBoss boss, KagemushaAnimator source, Vector2 colliderSize,
            Vector2 colliderOffset)
        {
            var root = new GameObject("Kagemusha_Decoy") { layer = GameLayers.Enemy };
            root.SetActive(false);
            var box = root.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = colliderSize;
            box.offset = colliderOffset;
            // Thêm IDamageable trước Hurtbox để Hurtbox.Awake tìm thấy chủ.
            var decoy = root.AddComponent<KagemushaDecoy>();
            root.AddComponent<Hurtbox>();
            GameObject visual = Instantiate(source.gameObject, root.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            decoy._boss = boss;
            decoy._animator = visual.GetComponent<KagemushaAnimator>();
            decoy._animator.Renderer.color = boss.Data.DecoyTint;
            return decoy;
        }

        /// <summary>Hiện bóng tại <paramref name="position"/> (boss thật đang ở <paramref name="bossPosition"/>).</summary>
        public void Activate(Vector2 position, Vector2 bossPosition, float lifetime)
        {
            _offset = position - bossPosition;
            _lifetime = lifetime;
            _isBursting = false;
            transform.position = position;
            gameObject.SetActive(true);
            _animator.Face(_boss.Animator.FacingDirection);
            _animator.Play(_boss.Animator.Current, startTime: _boss.Animator.Elapsed);
            _boss.Animator.Played -= OnBossPlayed;
            _boss.Animator.Played += OnBossPlayed;
        }

        /// <summary>Tan thành khói ngay (hết giờ, vỡ xong, boss vỡ giáp / tử trận / reset).</summary>
        public void Dismiss()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }
            _boss.SpawnFx(KagemushaFxAnimation.SmokePuff, transform.position);
            gameObject.SetActive(false);
        }

        public HitReaction TakeDamage(in DamageInfo info)
        {
            if (!IsAlive)
            {
                return HitReaction.Ignored;
            }
            _isBursting = true;
            _boss.Animator.Played -= OnBossPlayed;
            _animator.Play(KagemushaAnimation.DecoyBurst);
            return HitReaction.Killed;
        }

        // 8. Private methods
        private void OnBossPlayed(KagemushaAnimation animation)
        {
            if (!_isBursting)
            {
                _animator.Play(animation);
            }
        }
    }
}

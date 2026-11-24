using System;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Enemies.States;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies
{
    /// <summary>
    /// AI cận chiến dùng chung cho mọi kẻ địch (Phase 3.1 — bản đầu dựng cho Ashigaru): tuần tra qua lại quanh điểm đặt,
    /// nhìn bằng nón từ mắt (có kiểm tra che khuất bởi địa hình), thấy Ninja thì đuổi theo và ra đòn khi tới gần.
    /// Loại địch mới = prefab mới + <see cref="EnemyDataSO"/> riêng + Animator Controller có đủ state của
    /// <see cref="EnemyAnimation"/>; không cần viết lại AI.
    /// FSM: Patrol ⇄ Turn ⇄ Chase ⇄ Attack, Any → Hurt → Chase, Any → Death — logic ở các state trong
    /// <c>Enemies/States/</c>, Animator chỉ phát clip qua <see cref="EnemyAnimator"/> (CLAUDE.md mục 3.3).
    /// Mọi chỉ số đọc từ <see cref="EnemyDataSO"/>.
    /// Combat (Phase 2.1): vùng đòn là <see cref="Hitbox"/> mở theo event HitboxOpen của clip Attack (số liệu
    /// <see cref="EnemyDataSO.Attack"/>). <see cref="Health"/> nhận đòn: còn thanh tỉnh táo thì chỉ mất máu và đánh tiếp
    /// (bị đánh lén thì quay sang truy đuổi), cạn thanh → Hurt (HurtLight / HurtHeavy), hết máu → Death.
    /// Đặt trên root (cùng Rigidbody2D + collider); <see cref="EnemyAnimator"/> ở con <c>Visual</c>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class EnemyController : MonoBehaviour
    {
        // 1. Constants
        /// <summary>Điểm "đầu" trên collider người chơi (tỉ lệ từ chân lên) — thấy đầu hoặc thân đều tính là thấy.</summary>
        private const float TargetHeadHeightRatio = 0.85f;

        /// <summary>Tia dò tường bắn ngang ở độ cao này trên chân (unit) — chặn cả bậc cao 1 ô.</summary>
        private const float WallProbeHeight = 0.25f;

        /// <summary>Điểm bắt đầu tia dò mép nhích lên trên chân bấy nhiêu (unit) để không bắt đầu sẵn trong mặt đất.</summary>
        private const float LedgeProbeLift = 0.05f;

        /// <summary>Khi đã báo động, kẻ địch cảnh giác mọi hướng (vẫn giới hạn tầm nhìn và bị địa hình che).</summary>
        private const float AlertedHalfAngle = 180f;

#if UNITY_EDITOR
        private const int GizmoArcSegments = 16;
        private static readonly Color PatrolConeColor = new Color(1f, 0.85f, 0.2f, 0.9f);
        private static readonly Color AlertedConeColor = new Color(1f, 0.25f, 0.2f, 0.9f);
        private static readonly Color PatrolRangeColor = new Color(0.4f, 0.8f, 1f, 0.9f);
#endif

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private EnemyDataSO _data;

        [Header("References")]
        [Tooltip("Để trống sẽ tự tìm trong con (Visual).")]
        [SerializeField] private EnemyAnimator _animator;

        // 3. Private fields
        private Rigidbody2D _rigidbody;
        private Collider2D _collider;
        private StateMachine _stateMachine;
        private EnemyPatrolState _patrolState;
        private EnemyTurnState _turnState;
        private EnemyChaseState _chaseState;
        private EnemyAttackState _attackState;
        private EnemyHurtState _hurtState;
        private EnemyDeathState _deathState;
        private float _attackCooldownTimer;
        private Health _health;
        private Hitbox _hitbox;
        private EnemyAnimationEvents _animationEvents;

        // 4. Properties
        public EnemyDataSO Data => _data;

        public EnemyAnimator Animator => _animator;

        /// <summary>Vị trí đặt trong scene — tâm đoạn tuần tra và mốc giới hạn truy đuổi.</summary>
        public Vector2 HomePosition { get; private set; }

        /// <summary>+1 phải, -1 trái.</summary>
        public int FacingDirection => _animator.FacingDirection;

        public Vector2 EyePosition => GetEyePosition(FacingDirection);

        /// <summary>Đang truy đuổi / tấn công (kể cả lúc quay đầu giữa cuộc đuổi).</summary>
        public bool IsAlerted { get; private set; }

        /// <summary>Frame này có nhìn thấy người chơi không.</summary>
        public bool CanSeeTarget { get; private set; }

        /// <summary>Vị trí chân người chơi lần cuối nhìn thấy.</summary>
        public Vector2 LastKnownTargetPosition { get; private set; }

        public float TimeSinceTargetSeen { get; private set; } = float.PositiveInfinity;

        public bool CanAttack => _attackCooldownTimer <= 0f;

        public bool IsDead { get; private set; }

        public Health Health => _health;

        /// <summary>Nhìn thấy người chơi ở phía trước, trong tầm đòn và không chênh lệch độ cao quá nhiều.</summary>
        public bool IsTargetInAttackRange
        {
            get
            {
                if (!CanSeeTarget)
                {
                    return false;
                }
                Vector2 toTarget = LastKnownTargetPosition - (Vector2)transform.position;
                return toTarget.x * FacingDirection >= 0f
                    && Mathf.Abs(toTarget.x) <= _data.AttackRange
                    && Mathf.Abs(toTarget.y) <= _data.AttackMaxHeightDifference;
            }
        }

        // 5. Events
        /// <summary>Bắn khi phát hiện người chơi và chuyển sang truy đuổi (SFX hô hoán, dấu "!").</summary>
        public event Action Alerted;

        /// <summary>Bắn khi mất dấu / bỏ cuộc, quay về tuần tra.</summary>
        public event Action GaveUp;

        /// <summary>Bắn khi hết máu (đếm địch cho màn Purge, rơi đồ...).</summary>
        public event Action<EnemyController> Died;

        // 6. Unity lifecycle
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<EnemyAnimator>();
            }
            if (_data == null || _animator == null)
            {
                GameLog.Error("[EnemyController] Thiếu EnemyDataSO hoặc EnemyAnimator — tắt AI.", this);
                enabled = false;
                return;
            }

            HomePosition = transform.position;
            _stateMachine = new StateMachine();
            _patrolState = new EnemyPatrolState(this);
            _turnState = new EnemyTurnState(this);
            _chaseState = new EnemyChaseState(this);
            _attackState = new EnemyAttackState(this);
            _hurtState = new EnemyHurtState(this);
            _deathState = new EnemyDeathState(this);

            // Prefab cũ chưa có component combat thì gắn lúc chạy — chạy lại menu Setup Combat (2.1) để lưu vào prefab.
            _health = GetOrAddComponent<Health>();
            GetOrAddComponent<Hurtbox>();
            _hitbox = GetOrAddComponent<Hitbox>();
            _hitbox.SetTargetMask(GameLayers.PlayerMask);
            _health.Configure(_data.Combat, refill: true);
            // Phase 2.3: flash trắng mỗi lần trúng đòn (kể cả khi poise "nuốt" đòn — người chơi vẫn thấy đã chém trúng).
            GetOrAddComponent<HitFlash>();
            _animationEvents = _animator.GetComponent<EnemyAnimationEvents>();
        }

        private void OnEnable()
        {
            if (_health == null)
            {
                return;
            }
            _health.Damaged += OnDamaged;
            _animationEvents.HitboxOpened += OnHitboxOpened;
            _animationEvents.HitboxClosed += OnHitboxClosed;
        }

        private void Start()
        {
            // Start (không phải Awake) để EnemyAnimator ở con đã Awake xong trước lần Play đầu tiên.
            ChangeToPatrol(startWaiting: false);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (IsDead)
            {
                _stateMachine.Tick(deltaTime);
                return;
            }

            // Cập nhật trần máu/poise mỗi frame để designer chỉnh EnemyDataSO trong Play Mode.
            _health.Configure(_data.Combat);
            if (_attackCooldownTimer > 0f)
            {
                _attackCooldownTimer -= deltaTime;
            }
            SenseTarget(deltaTime);
            _stateMachine.Tick(deltaTime);
        }

        private void FixedUpdate() => _stateMachine.FixedTick(Time.fixedDeltaTime);

        private void OnDisable()
        {
            if (_health == null)
            {
                return;
            }
            _health.Damaged -= OnDamaged;
            _animationEvents.HitboxOpened -= OnHitboxOpened;
            _animationEvents.HitboxClosed -= OnHitboxClosed;
            _hitbox.Close();
        }

        // 7. Public methods

        /// <summary>Tiến/giảm tốc ngang về phía <paramref name="direction"/> (0 = dừng). Gọi trong FixedTick.</summary>
        public void Move(int direction, float maxSpeed, float deltaTime)
        {
            var motion = new HorizontalMotion(maxSpeed, _data.Acceleration, _data.Deceleration, _data.Deceleration);
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = motion.Step(velocity.x, direction, deltaTime);
            _rigidbody.linearVelocity = velocity;
        }

        /// <summary>Phía trước có tường hoặc mép vực — kẻ địch không tự nhảy/rơi (moveset: stopAtLedges).</summary>
        public bool IsPathBlocked(int direction)
        {
            if (direction == 0)
            {
                return false;
            }

            Bounds bounds = _collider.bounds;
            var wallOrigin = new Vector2(bounds.center.x, bounds.min.y + WallProbeHeight);
            float wallDistance = bounds.extents.x + _data.WallProbeDistance;
            if (Physics2D.Raycast(wallOrigin, new Vector2(direction, 0f), wallDistance, GameLayers.SolidGroundMask))
            {
                return true;
            }

            float frontX = direction > 0 ? bounds.max.x : bounds.min.x;
            var ledgeOrigin = new Vector2(frontX + direction * _data.LedgeProbeAhead, bounds.min.y + LedgeProbeLift);
            return !Physics2D.Raycast(ledgeOrigin, Vector2.down, _data.LedgeProbeDepth + LedgeProbeLift, GameLayers.GroundMask);
        }

        /// <summary>Đặt thẳng vận tốc (đẩy lùi khi bị đánh). Gọi trong FixedTick.</summary>
        public void SetVelocity(Vector2 velocity) => _rigidbody.linearVelocity = velocity;

        public void StartAttackCooldown() => _attackCooldownTimer = _data.AttackCooldown;

        /// <summary>
        /// Bị ngắt động tác (thanh tỉnh táo cạn). Trúng thêm đòn ngắt lúc đang Hurt thì phát lại clip từ đầu
        /// (StateMachine bỏ qua đổi sang chính state hiện tại nên gọi lại Enter).
        /// </summary>
        public void ChangeToHurt(bool isHeavy, Vector2 knockback)
        {
            _hurtState.Prepare(isHeavy, knockback);
            if (_stateMachine.CurrentState == _hurtState)
            {
                _hurtState.Enter();
                return;
            }
            _stateMachine.ChangeState(_hurtState);
        }

        public void ChangeToPatrol(bool startWaiting)
        {
            if (IsAlerted)
            {
                IsAlerted = false;
                GaveUp?.Invoke();
            }
            _patrolState.Prepare(startWaiting);
            _stateMachine.ChangeState(_patrolState);
        }

        public void ChangeToChase()
        {
            if (!IsAlerted)
            {
                IsAlerted = true;
                Alerted?.Invoke();
            }
            _stateMachine.ChangeState(_chaseState);
        }

        public void ChangeToAttack() => _stateMachine.ChangeState(_attackState);

        /// <summary>Phát Turn rồi mới lật hướng; xong thì về Chase (<paramref name="resumeChase"/>) hoặc Patrol.</summary>
        public void ChangeToTurn(bool resumeChase)
        {
            _turnState.Prepare(resumeChase);
            _stateMachine.ChangeState(_turnState);
        }

        // 8. Private methods
        private T GetOrAddComponent<T>() where T : Component =>
            TryGetComponent(out T component) ? component : gameObject.AddComponent<T>();

        private void OnHitboxOpened(int attackId) => _hitbox.Open(_data.GetAttack(attackId), FacingDirection);

        private void OnHitboxClosed() => _hitbox.Close();

        private void OnDamaged(DamageInfo info, HitReaction reaction)
        {
            if (reaction == HitReaction.Killed)
            {
                Die(info);
                return;
            }

            // Bị đánh từ ngoài tầm nhìn: biết ngay kẻ đánh ở đâu và quay sang truy đuổi.
            if (info.Source != null)
            {
                Vector2 source = info.Source.transform.position;
                LastKnownTargetPosition = source;
                TimeSinceTargetSeen = 0f;
            }

            if (reaction.IsInterrupt())
            {
                IsAlerted = true;
                ChangeToHurt(reaction == HitReaction.Knockdown, info.KnockbackVelocity);
                return;
            }

            // Còn thanh tỉnh táo: đòn đang ra (Attack) không bị ngắt; đang tuần tra thì báo động.
            if (!IsAlerted)
            {
                ChangeToChase();
            }
        }

        private void Die(in DamageInfo info)
        {
            if (IsDead)
            {
                return;
            }
            IsDead = true;
            IsAlerted = false;
            CanSeeTarget = false;
            _hitbox.Close();
            _deathState.Prepare(info.KnockbackVelocity);
            _stateMachine.ChangeState(_deathState);
            Died?.Invoke(this);
        }

        private Vector2 GetEyePosition(int facing) =>
            (Vector2)transform.position + new Vector2(_data.EyeOffset.x * facing, _data.EyeOffset.y);

        private void SenseTarget(float deltaTime)
        {
            Vector2 eye = EyePosition;
            Collider2D target = Physics2D.OverlapCircle(eye, _data.VisionRange, GameLayers.PlayerMask);
            CanSeeTarget = target != null && IsVisible(target.bounds, eye);
            if (CanSeeTarget)
            {
                Bounds bounds = target.bounds;
                LastKnownTargetPosition = new Vector2(bounds.center.x, bounds.min.y);
                TimeSinceTargetSeen = 0f;
            }
            else
            {
                TimeSinceTargetSeen += deltaTime;
            }
        }

        private bool IsVisible(Bounds targetBounds, Vector2 eye)
        {
            var cone = new VisionCone(_data.VisionRange, IsAlerted ? AlertedHalfAngle : _data.VisionHalfAngle);
            Vector2 body = targetBounds.center;
            var head = new Vector2(body.x, Mathf.Lerp(targetBounds.min.y, targetBounds.max.y, TargetHeadHeightRatio));
            return IsPointVisible(cone, eye, body) || IsPointVisible(cone, eye, head);
        }

        private bool IsPointVisible(VisionCone cone, Vector2 eye, Vector2 point)
        {
            // Chỉ địa hình rắn che tầm nhìn — ván một chiều mỏng thì nhìn xuyên qua.
            return cone.Contains(eye, FacingDirection, point)
                && !Physics2D.Linecast(eye, point, GameLayers.SolidGroundMask);
        }

#if UNITY_EDITOR
        // Nón nhìn luôn vẽ (bật nút Gizmos ở Game view để xem khi chơi): vàng = tuần tra, đỏ = đang truy đuổi.
        private void OnDrawGizmos()
        {
            if (_data == null)
            {
                return;
            }

            int facing = Application.isPlaying && _animator != null ? FacingDirection : GetEditorFacing();
            Vector2 eye = GetEyePosition(facing);
            var cone = new VisionCone(_data.VisionRange, _data.VisionHalfAngle);
            bool isAlerted = Application.isPlaying && IsAlerted;
            Gizmos.color = isAlerted ? AlertedConeColor : PatrolConeColor;

            Vector2 upperEdge = eye + cone.GetEdgeDirection(facing, 1) * cone.Range;
            Gizmos.DrawLine(eye, upperEdge);
            Gizmos.DrawLine(eye, eye + cone.GetEdgeDirection(facing, -1) * cone.Range);
            Vector2 previous = upperEdge;
            for (int i = 1; i <= GizmoArcSegments; i++)
            {
                float angle = Mathf.Lerp(cone.HalfAngleDegrees, -cone.HalfAngleDegrees, i / (float)GizmoArcSegments) * Mathf.Deg2Rad;
                Vector2 point = eye + new Vector2(Mathf.Cos(angle) * facing, Mathf.Sin(angle)) * cone.Range;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }

            if (Application.isPlaying && CanSeeTarget)
            {
                Gizmos.color = AlertedConeColor;
                Gizmos.DrawLine(eye, LastKnownTargetPosition);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_data == null)
            {
                return;
            }

            Vector2 home = Application.isPlaying ? HomePosition : (Vector2)transform.position;
            var left = new Vector2(home.x - _data.PatrolDistance, home.y);
            var right = new Vector2(home.x + _data.PatrolDistance, home.y);
            Gizmos.color = PatrolRangeColor;
            Gizmos.DrawLine(left, right);
            Gizmos.DrawLine(left, left + Vector2.up);
            Gizmos.DrawLine(right, right + Vector2.up);
        }

        private int GetEditorFacing()
        {
            SpriteRenderer spriteRenderer = _animator != null
                ? _animator.GetComponent<SpriteRenderer>()
                : GetComponentInChildren<SpriteRenderer>();
            return spriteRenderer != null && spriteRenderer.flipX ? -1 : 1;
        }
#endif
    }
}

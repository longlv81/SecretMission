using System;
using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Core.Events;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Enemies.Bosses.States;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>Đòn có hồi chiêu riêng của Kagemusha.</summary>
    public enum KagemushaMove
    {
        Lunge,
        Stomp,
        SmokeBomb,
        Tempest,
        Teleport,
    }

    /// <summary>
    /// Boss Kagemusha — kẻ thế thân (Phase 5.6, <c>Docs/Characters/Boss_Kagemusha.md</c> + <c>Kagemusha_Moveset.md</c>).
    /// FSM (state trong <c>Bosses/States/</c>, Animator chỉ phát clip qua <see cref="KagemushaAnimator"/>):
    /// <list type="bullet">
    /// <item><b>Phase 1</b> — đấu tay đôi: combo chém nặng 3 nhát (nhát 3 quét rộng, né bằng Dash i-frames), đâm lướt
    /// (hụt thì đứng thở dốc — LungeWhiff — cửa phạt đòn), nhảy dậm có dấu báo chỗ đáp.</item>
    /// <item><b>Phase 2</b> (máu dưới 50%): bom khói → 2 rồi 3 bóng thế thân diễn y hệt; chỉ bản thật có bóng sàn,
    /// chém trúng bóng thì bóng vỡ.</item>
    /// <item><b>Phase 3</b> (dưới 20%): vỡ giáp, đòn nhanh, độn khói áp sát, <b>Bão kiếm gió</b> (Tempest Barrage):
    /// tụ lực 1.7 s (aura + vùng cảnh báo đỏ trên sân) rồi chuỗi cố định 3 nhát chém rộng (301 chém xuống → 302 chém
    /// ngược lên → 303 quét ngang), mỗi nhát phóng một kiếm gió (<see cref="KagemushaWindSlash"/>) bay ngang tới tường.
    /// Chém gần + gió cùng nhát chỉ trừ máu một lần (<see cref="KagemushaTempestLedger"/>); trú trên mép thềm / ván giữa
    /// sân thì an toàn. Đèn lồng rơi lửa.</item>
    /// </list>
    /// Đổi phase chỉ diễn ra khi đã xong đòn đang cam kết (state Neutral áp dụng); tử trận thắng mọi thứ.
    /// Poise rất lớn: đòn của Ninja không ngắt động tác boss. Mọi số liệu ở <see cref="KagemushaDataSO"/>.
    /// Trận bắt đầu khi <see cref="KagemushaArena"/> gọi <see cref="Engage"/>; Ninja tử trận thì đấu trường gọi
    /// <see cref="ResetToStart"/> (đầy máu, về phase 1, khoác giáp lại). HUD nghe 3 kênh: máu boss, tên trận (rỗng = ẩn
    /// thanh máu), phase. Hạ boss → <see cref="Defeated"/> cho <c>DefeatBossCondition</c> mở cổng ra.
    /// Đặt trên root (Rigidbody2D + CapsuleCollider2D, layer Enemy); <see cref="KagemushaAnimator"/> ở con <c>Visual</c>.
    /// Prefab: menu SecretMission ▸ Level ▸ Build Stage 03 (Kagemusha Courtyard).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class KagemushaBoss : MonoBehaviour, IBoss
    {
        // 1. Constants
        private const float GroundProbeLift = 0.05f;
        private const float GroundProbeDepth = 0.15f;
        private const float WallProbeHeight = 0.4f;
        private const float FloorProbeDepth = 20f;
        private const float DecoyFloorMargin = 1f;

        /// <summary>Hiện ra cách Ninja thêm chừng này ngoài khoảng tối thiểu (unit).</summary>
        private const float TeleportGapPadding = 0.5f;
        private const int ShadowSortingOffset = -1;
        private const int FxSortingOffset = 2;
        private const string WindSlashName = "Kagemusha_WindSlash";
        private static readonly int MoveCount = Enum.GetValues(typeof(KagemushaMove)).Length;

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private KagemushaDataSO _data;

        [Header("References")]
        [Tooltip("Để trống sẽ tự tìm trong con (Visual).")]
        [SerializeField] private KagemushaAnimator _animator;

        [Tooltip("Đấu trường (biên sân, chỗ trú, vùng cảnh báo Tempest, đèn lồng). Builder gán; để trống sẽ tự tìm trong scene.")]
        [SerializeField] private KagemushaArena _arena;

        [Tooltip("Effects/KagemushaFX_AC — khói, bóng sàn, bụi dậm.")]
        [SerializeField] private RuntimeAnimatorController _fxController;

        [Header("Event Channels (HUD)")]
        [Tooltip("(máu, máu tối đa) của boss — OnBossHealthChanged.")]
        [SerializeField] private IntIntEventChannelSO _healthChannel;

        [Tooltip("Tên boss khi vào trận, chuỗi rỗng khi trận kết thúc — OnBossEncounterChanged.")]
        [SerializeField] private StringEventChannelSO _encounterChannel;

        [Tooltip("Phase hiện tại (1–3) — OnBossPhaseChanged.")]
        [SerializeField] private IntEventChannelSO _phaseChannel;

        // 3. Private fields
        private readonly float[] _cooldowns = new float[MoveCount];
        private readonly List<KagemushaDecoy> _decoys = new();
        private readonly List<float> _slotBuffer = new();
        private readonly List<KagemushaWindSlash> _winds = new();
        private readonly KagemushaTempestLedger _tempest = new();
        private Rigidbody2D _rigidbody;
        private CapsuleCollider2D _collider;
        private Health _health;
        private Hitbox _hitbox;
        private KagemushaFxPool _fx;
        private SpriteRenderer _shadow;
        private StateMachine _stateMachine;
        private KagemushaDormantState _dormantState;
        private KagemushaNeutralState _neutralState;
        private KagemushaComboState _comboState;
        private KagemushaLungeState _lungeState;
        private KagemushaStompState _stompState;
        private KagemushaSmokeBombState _smokeBombState;
        private KagemushaArmorBreakState _armorBreakState;
        private KagemushaTempestState _tempestState;
        private KagemushaTeleportState _teleportState;
        private KagemushaDeathState _deathState;
        private Vector2 _homePosition;
        private int _homeFacing;
        private float _baseGravityScale;
        private PlayerController _targetPlayer;
        private Collider2D _targetCollider;
        private Hurtbox _targetHurtbox;
        private AttackData _tempestMelee;
        private int _tempestMeleeStrike;
        private bool _hasUsedSmokeBomb;
        private bool _isShadowVisible = true;

        // 4. Properties
        public KagemushaDataSO Data => _data;

        public KagemushaAnimator Animator => _animator;

        public KagemushaArena Arena => _arena;

        public Health Health => _health;

        /// <summary>Phase đang đánh (1–3).</summary>
        public int Phase { get; private set; } = KagemushaPhaseRules.FirstPhase;

        /// <summary>Phase theo máu — Neutral áp dụng khi xong đòn đang cam kết.</summary>
        public int TargetPhase { get; private set; } = KagemushaPhaseRules.FirstPhase;

        public bool IsArmored { get; private set; } = true;

        public bool IsEngaged { get; private set; }

        public bool IsDead { get; private set; }

        public bool IsDefeated { get; private set; }

        /// <summary>Bất tử tạm (đang ẩn trong khói dịch chuyển, đang vỡ giáp).</summary>
        public bool IsInvulnerable { get; set; }

        /// <summary>Đòn đang mở đã trúng (Health nhận) — đâm lướt trúng thì hồi nhanh, hụt thì thở dốc.</summary>
        public bool AttackLanded { get; private set; }

        /// <summary>Được quay mặt tự do (đang đứng / đi) — bóng thế thân cũng chỉ quay khi này.</summary>
        public bool CanTurn => _stateMachine != null && _stateMachine.CurrentState == _neutralState;

        public Vector2 Position => _rigidbody != null ? _rigidbody.position : (Vector2)transform.position;

        public int FacingDirection => _animator.FacingDirection;

        public Vector2 Velocity => _rigidbody.linearVelocity;

        public bool HasTarget => _targetCollider != null && _targetPlayer != null && !_targetPlayer.IsDead;

        /// <summary>Chân Ninja (đáy giữa collider).</summary>
        public Vector2 TargetPosition
        {
            get
            {
                if (_targetCollider == null)
                {
                    return Position;
                }
                Bounds bounds = _targetCollider.bounds;
                return new Vector2(bounds.center.x, bounds.min.y);
            }
        }

        public float TargetDistanceX => Mathf.Abs(TargetPosition.x - Position.x);

        public int TargetDirection => TargetPosition.x >= Position.x ? 1 : -1;

        /// <summary>Ninja cao hơn chân boss bao nhiêu (đang trú trên ván / thềm thì lớn).</summary>
        public float TargetHeight => TargetPosition.y - Position.y;

        /// <summary>Độ cao mặt sân đấu (chân boss khi đứng trên sân).</summary>
        public float FloorY => _arena != null ? _arena.FloorY : _homePosition.y;

        public bool IsGrounded
        {
            get
            {
                Bounds bounds = _collider.bounds;
                var origin = new Vector2(bounds.center.x, bounds.min.y + GroundProbeLift);
                var size = new Vector2(bounds.size.x * 0.8f, 0.05f);
                return Physics2D.BoxCast(origin, size, 0f, Vector2.down, GroundProbeDepth + GroundProbeLift,
                    GameLayers.SolidGroundMask);
            }
        }

        public bool HasDecoys
        {
            get
            {
                foreach (KagemushaDecoy decoy in _decoys)
                {
                    if (decoy.IsActive)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        // 5. Events
        public event Action<IBoss> Defeated;

        /// <summary>Phase mới (2 hoặc 3) bắt đầu.</summary>
        public event Action<int> PhaseChanged;

        // 6. Unity lifecycle
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CapsuleCollider2D>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<KagemushaAnimator>();
            }
            if (_data == null || _animator == null || _collider == null)
            {
                GameLog.Error("[KagemushaBoss] Thiếu KagemushaDataSO / KagemushaAnimator / CapsuleCollider2D — tắt boss.", this);
                enabled = false;
                return;
            }
            if (_arena == null)
            {
                _arena = FindAnyObjectByType<KagemushaArena>();
            }

            // Boss không bao giờ đứng trên ván một chiều (ván giữa sân là chỗ trú Tempest của người chơi).
            _collider.excludeLayers = 1 << GameLayers.OneWayPlatform;
            _baseGravityScale = _rigidbody.gravityScale;
            _homePosition = transform.position;
            _homeFacing = _animator.FacingDirection;

            _health = GetOrAddComponent<Health>();
            GetOrAddComponent<Hurtbox>();
            _hitbox = GetOrAddComponent<Hitbox>();
            _hitbox.SetTargetMask(GameLayers.PlayerMask);
            GetOrAddComponent<HitFlash>();
            _health.Configure(_data.Combat, () => IsInvulnerable, refill: true);

            _stateMachine = new StateMachine();
            _dormantState = new KagemushaDormantState(this);
            _neutralState = new KagemushaNeutralState(this);
            _comboState = new KagemushaComboState(this);
            _lungeState = new KagemushaLungeState(this);
            _stompState = new KagemushaStompState(this);
            _smokeBombState = new KagemushaSmokeBombState(this);
            _armorBreakState = new KagemushaArmorBreakState(this);
            _tempestState = new KagemushaTempestState(this);
            _teleportState = new KagemushaTeleportState(this);
            _deathState = new KagemushaDeathState(this);

            string sortingLayer = _animator.Renderer.sortingLayerName;
            int sortingOrder = _animator.Renderer.sortingOrder;
            _fx = new KagemushaFxPool(_fxController, sortingLayer, sortingOrder + FxSortingOffset);
            _shadow = _fx.CreatePersistent(KagemushaFxAnimation.FloorShadow, "Kagemusha_FloorShadow", ShadowSortingOffset - FxSortingOffset);

            // Bóng thế thân tạo sẵn (trước mọi flash trắng — bản sao không dính material flash).
            int decoyCount = Mathf.Max(_data.FirstDecoyCount, _data.DecoyCount);
            for (int i = 0; i < decoyCount; i++)
            {
                _decoys.Add(KagemushaDecoy.Create(this, _animator, _collider.size, _collider.offset));
            }
        }

        private void OnEnable()
        {
            if (_health == null)
            {
                return;
            }
            _health.Damaged += OnDamaged;
            _health.HealthChanged += OnHealthChanged;
            _hitbox.Hit += OnHitboxHit;
            _animator.Events.HitboxOpened += OnHitboxOpened;
            _animator.Events.HitboxClosed += OnHitboxClosed;
            _animator.Events.CueRaised += OnCueRaised;
        }

        private void Start()
        {
            FindTarget();
            _stateMachine.ChangeState(_dormantState);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _fx.Tick(deltaTime);
            if (IsDead)
            {
                _stateMachine.Tick(deltaTime);
                return;
            }
            // Cập nhật trần máu mỗi frame để designer chỉnh SO trong Play Mode (không hồi máu).
            _health.Configure(_data.Combat);
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                if (_cooldowns[i] > 0f)
                {
                    _cooldowns[i] -= deltaTime;
                }
            }
            if (_targetCollider == null)
            {
                FindTarget();
            }
            _stateMachine.Tick(deltaTime);
        }

        private void FixedUpdate()
        {
            if (_stateMachine != null)
            {
                _stateMachine.FixedTick(Time.fixedDeltaTime);
            }
            if (_tempestMelee != null)
            {
                SweepTempestMelee();
            }
        }

        private void LateUpdate() => UpdateShadow();

        private void OnDisable()
        {
            if (_health == null)
            {
                return;
            }
            _health.Damaged -= OnDamaged;
            _health.HealthChanged -= OnHealthChanged;
            _hitbox.Hit -= OnHitboxHit;
            _animator.Events.HitboxOpened -= OnHitboxOpened;
            _animator.Events.HitboxClosed -= OnHitboxClosed;
            _animator.Events.CueRaised -= OnCueRaised;
            _hitbox.Close();
            _tempestMelee = null;
            DespawnWinds();
        }

        private void OnDestroy()
        {
            _fx?.Dispose();
            foreach (KagemushaDecoy decoy in _decoys)
            {
                if (decoy != null)
                {
                    Destroy(decoy.gameObject);
                }
            }
            _decoys.Clear();
            foreach (KagemushaWindSlash wind in _winds)
            {
                if (wind != null)
                {
                    Destroy(wind.gameObject);
                }
            }
            _winds.Clear();
        }

        // 7. Public methods
        /// <summary>Vào trận (đấu trường gọi khi Ninja bước qua cổng chắn). Gọi lại khi đang đánh thì bỏ qua.</summary>
        public void Engage()
        {
            if (IsEngaged || IsDead || !enabled)
            {
                return;
            }
            FindTarget();
            IsEngaged = true;
            if (_encounterChannel != null)
            {
                _encounterChannel.Raise(_data.DisplayName);
            }
            OnHealthChanged(_health.CurrentHealth, _health.MaxHealth);
            RaisePhase();
            ChangeToNeutral(_data.EngageDelay);
        }

        /// <summary>
        /// Ninja tử trận (hoặc thua): boss đứng yên tại chỗ, không chém xác. Trận vẫn tính là đang diễn ra tới khi
        /// <see cref="ResetToStart"/>.
        /// </summary>
        public void StandDown()
        {
            if (IsDead || !IsEngaged)
            {
                return;
            }
            _stateMachine.ChangeState(_dormantState);
        }

        /// <summary>Về như lúc vào màn: đầy máu, phase 1, khoác giáp, đứng chỗ cũ, chờ <see cref="Engage"/>.</summary>
        public void ResetToStart()
        {
            if (IsDead || !enabled)
            {
                return;
            }
            _stateMachine.ChangeState(_dormantState);
            IsEngaged = false;
            IsInvulnerable = false;
            Phase = KagemushaPhaseRules.FirstPhase;
            TargetPhase = KagemushaPhaseRules.FirstPhase;
            IsArmored = true;
            _hasUsedSmokeBomb = false;
            Array.Clear(_cooldowns, 0, _cooldowns.Length);
            ClearDecoys();
            RestoreGravity();
            Warp(_homePosition);
            _animator.Face(_homeFacing);
            _animator.Play(KagemushaAnimation.ArmoredIdle);
            SetShadowVisible(true);
            _health.Configure(_data.Combat, refill: true);
            if (_encounterChannel != null)
            {
                _encounterChannel.Raise(string.Empty);
            }
        }

        // ── Di chuyển (gọi trong FixedTick của state) ──
        public void Move(int direction, float maxSpeed, float deltaTime)
        {
            if (direction != 0 && IsWallAhead(direction))
            {
                direction = 0;
            }
            var motion = new HorizontalMotion(maxSpeed, _data.Acceleration, _data.Deceleration, _data.Deceleration);
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = motion.Step(velocity.x, direction, deltaTime);
            _rigidbody.linearVelocity = velocity;
        }

        public void StopHorizontal()
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = 0f;
            _rigidbody.linearVelocity = velocity;
        }

        public void SetVelocity(Vector2 velocity) => _rigidbody.linearVelocity = velocity;

        /// <summary>Trọng lực riêng cho cú nhảy dậm (unit/s²) — quy ra gravityScale.</summary>
        public void SetGravity(float gravity)
        {
            float worldGravity = Mathf.Abs(Physics2D.gravity.y);
            _rigidbody.gravityScale = worldGravity > 0f ? gravity / worldGravity : _baseGravityScale;
        }

        public void RestoreGravity() => _rigidbody.gravityScale = _baseGravityScale;

        /// <summary>Có tường địa hình rắn ngay trước mặt theo hướng <paramref name="direction"/>.</summary>
        public bool IsWallAhead(int direction)
        {
            Bounds bounds = _collider.bounds;
            var origin = new Vector2(bounds.center.x, bounds.min.y + WallProbeHeight);
            float distance = bounds.extents.x + _data.WallProbeDistance;
            if (Physics2D.Raycast(origin, new Vector2(direction, 0f), distance, GameLayers.SolidGroundMask))
            {
                return true;
            }
            float x = bounds.center.x + direction * distance;
            return Mathf.Abs(ClampToFloor(x) - x) > Mathf.Epsilon;
        }

        /// <summary>Dời tức thì (dịch chuyển khói, lộ diện sau bom khói, reset).</summary>
        public void Warp(Vector2 position)
        {
            _rigidbody.position = position;
            transform.position = position;
            _rigidbody.linearVelocity = Vector2.zero;
        }

        /// <summary>Kẹp x vào mặt sân đấu (trừ lề nửa thân). Không có đấu trường thì giữ nguyên.</summary>
        public float ClampToFloor(float x)
        {
            if (_arena == null)
            {
                return x;
            }
            float margin = _collider != null ? _collider.size.x * 0.5f : 0.5f;
            return Mathf.Clamp(x, _arena.FloorMinX + margin, _arena.FloorMaxX - margin);
        }

        public void FaceTarget()
        {
            if (HasTarget)
            {
                _animator.Face(TargetDirection);
            }
        }

        // ── Hồi chiêu ──
        public bool IsReady(KagemushaMove move) => _cooldowns[(int)move] <= 0f;

        public void StartCooldown(KagemushaMove move, float seconds) => _cooldowns[(int)move] = seconds;

        // ── Phase ──
        /// <summary>
        /// Gọi ở Neutral (đã xong đòn cam kết): máu đã qua ngưỡng thì vào cảnh chuyển phase. Vượt cả hai ngưỡng → thẳng
        /// ArmorBreak. Trả true nếu đã chuyển state.
        /// </summary>
        public bool TryApplyPhaseTransition()
        {
            if (TargetPhase <= Phase)
            {
                return false;
            }
            Phase = TargetPhase;
            RaisePhase();
            PhaseChanged?.Invoke(Phase);
            if (Phase >= KagemushaPhaseRules.UnarmoredPhase)
            {
                _stateMachine.ChangeState(_armorBreakState);
            }
            else
            {
                StartCooldown(KagemushaMove.SmokeBomb, 0f);
                _stateMachine.ChangeState(_smokeBombState);
            }
            return true;
        }

        /// <summary>Gỡ giáp (cue ArmorRemoved): từ giờ dùng bộ clip không giáp.</summary>
        public void RemoveArmor() => IsArmored = false;

        // ── Bóng thế thân ──
        /// <summary>Số bóng cho lần bom khói kế (lần đầu ít hơn).</summary>
        public int NextDecoyCount => _hasUsedSmokeBomb ? _data.DecoyCount : _data.FirstDecoyCount;

        /// <summary>
        /// Cue RevealDecoys: chọn các chỗ trên mặt sân cách Ninja ≥ <c>DecoyMinPlayerDistance</c>, cách nhau
        /// ≥ <c>DecoySeparation</c>; boss thật đứng một chỗ ngẫu nhiên, bóng ở các chỗ còn lại. Thiếu chỗ thì ít bóng hơn.
        /// </summary>
        public void RevealDecoys(int count)
        {
            _hasUsedSmokeBomb = true;
            ClearDecoys();
            float min = ClampToFloor(float.NegativeInfinity);
            float max = ClampToFloor(float.PositiveInfinity);
            if (_arena == null)
            {
                min = Position.x - 6f;
                max = Position.x + 6f;
            }
            min += DecoyFloorMargin;
            max -= DecoyFloorMargin;

            _slotBuffer.Clear();
            float step = Mathf.Max(0.5f, _data.DecoySeparation);
            float playerX = HasTarget ? TargetPosition.x : float.PositiveInfinity;
            for (float x = min; x <= max; x += step)
            {
                if (Mathf.Abs(x - playerX) >= _data.DecoyMinPlayerDistance)
                {
                    _slotBuffer.Add(x);
                }
            }
            if (_slotBuffer.Count == 0)
            {
                return;
            }
            Shuffle(_slotBuffer);

            float floorY = Position.y;
            var bossPosition = new Vector2(_slotBuffer[0], floorY);
            Warp(bossPosition);
            SpawnFx(KagemushaFxAnimation.SmokePuff, bossPosition);
            int shown = Mathf.Min(count, Mathf.Min(_decoys.Count, _slotBuffer.Count - 1));
            for (int i = 0; i < shown; i++)
            {
                var position = new Vector2(_slotBuffer[i + 1], floorY);
                _decoys[i].Activate(position, bossPosition, _data.DecoyLifetime);
                SpawnFx(KagemushaFxAnimation.SmokePuff, position);
            }
            FaceTarget();
        }

        public void ClearDecoys()
        {
            foreach (KagemushaDecoy decoy in _decoys)
            {
                decoy.Dismiss();
            }
        }

        // ── Hiệu ứng ──
        public void SpawnFx(KagemushaFxAnimation fx, Vector2 feetPosition) =>
            SpawnFx(fx, feetPosition, _animator.FacingDirection < 0);

        public void SpawnFx(KagemushaFxAnimation fx, Vector2 feetPosition, bool flipX) =>
            _fx?.Spawn(fx, feetPosition, flipX);

        public void SetShadowVisible(bool isVisible) => _isShadowVisible = isVisible;

        /// <summary>Đóng mọi cửa sổ sát thương (đổi state, tử trận).</summary>
        public void CloseAttack()
        {
            _animator.Events.CancelAttack();
            _hitbox.Close();
            _tempestMelee = null;
        }

        // ── Bão kiếm gió (Tempest) ──
        /// <summary>Bắt đầu một lần ra chiêu: khóa trúng đòn mới; kiếm gió của lần trước (nếu còn) không gây sát thương nữa.</summary>
        public void BeginTempest() => _tempest.Begin();

        /// <summary>Hết / hủy chiêu: đóng nhát chém, gió còn bay biến mất, tắt vùng cảnh báo.</summary>
        public void EndTempest()
        {
            CloseAttack();
            DespawnWinds();
            HideTempestWarning();
        }

        /// <summary>
        /// Vùng cảnh báo đỏ lúc tụ lực: phủ mọi chỗ 3 nhát chém (hộp 301–303) và kiếm gió (từ chỗ sinh tới hết tầm bay)
        /// có thể với tới, theo hướng đã khóa. Đấu trường kẹp vào biên sân và khoét chỗ trú.
        /// </summary>
        public void ShowTempestWarning()
        {
            if (_arena == null)
            {
                return;
            }
            float facing = FacingDirection;
            float rootX = Position.x;
            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float height = 0f;
            for (int strike = 1; strike <= KagemushaTempestLedger.StrikeCount; strike++)
            {
                AttackData cut = _data.GetAttack(KagemushaTempestLedger.FirstAttackId + strike - 1);
                if (cut == null)
                {
                    continue;
                }
                float centerX = rootX + cut.HitboxOffset.x * facing;
                minX = Mathf.Min(minX, centerX - cut.HitboxSize.x * 0.5f);
                maxX = Mathf.Max(maxX, centerX + cut.HitboxSize.x * 0.5f);
                height = Mathf.Max(height, cut.HitboxOffset.y + cut.HitboxSize.y * 0.5f);
            }
            AttackData wind = _data.WindSlash;
            float spawnX = rootX + _data.WindSpawnOffset.x * facing + wind.HitboxOffset.x * facing;
            float reach = Mathf.Min(_data.WindMaxDistance, _data.WindSpeed * _data.WindLifetime);
            float laneStart = spawnX - wind.HitboxSize.x * 0.5f * facing;
            float laneEnd = spawnX + (reach + wind.HitboxSize.x * 0.5f) * facing;
            minX = Mathf.Min(minX, Mathf.Min(laneStart, laneEnd));
            maxX = Mathf.Max(maxX, Mathf.Max(laneStart, laneEnd));
            height = Mathf.Max(height, _data.WindSpawnOffset.y + wind.HitboxOffset.y + wind.HitboxSize.y * 0.5f);
            _arena.ShowDangerZone(minX, maxX, height);
        }

        public void HideTempestWarning()
        {
            if (_arena != null)
            {
                _arena.HideDangerZone();
            }
        }

        /// <summary>Phóng kiếm gió của nhát <paramref name="strike"/> (cue ReleaseWindSlashOne/Two/Three).</summary>
        public void LaunchWindSlash(int strike)
        {
            KagemushaWindSlash wind = RentWind();
            if (wind == null)
            {
                return;
            }
            int facing = FacingDirection;
            var root = new Vector2(Position.x + _data.WindSpawnOffset.x * facing, Position.y + _data.WindSpawnOffset.y);
            wind.Launch(this, root, facing, _tempest.CastId, strike);
        }

        /// <summary>
        /// Một lần trúng của Tempest (nhát chém gần hoặc kiếm gió) lên Ninja trong hộp <paramref name="center"/> ×
        /// <paramref name="size"/>: bỏ qua nếu nhát này đã trừ máu, Ninja đang ở chỗ trú hoặc i-frames từ chối. Trả true
        /// khi Health nhận sát thương.
        /// </summary>
        public bool TryTempestHit(AttackData attack, Vector2 center, Vector2 size, int castId, int strike, int direction)
        {
            if (attack == null || !HasTarget || _targetHurtbox == null || !_tempest.CanHit(castId, strike))
            {
                return false;
            }
            Bounds target = _targetCollider.bounds;
            var box = new Bounds(center, size);
            if (!box.Intersects(target) || (_arena != null && _arena.IsInRefuge(target.center)))
            {
                return false;
            }
            var info = DamageInfo.FromAttack(attack, direction >= 0 ? 1 : -1, gameObject);
            if (_targetHurtbox.ReceiveHit(info) == HitReaction.Ignored)
            {
                return false;
            }
            _tempest.MarkLanded(castId, strike);
            AttackLanded = true;
            return true;
        }

        // ── Chuyển state ──
        public void ChangeToNeutral(float decisionDelay)
        {
            _neutralState.Prepare(decisionDelay);
            if (_stateMachine.CurrentState == _neutralState)
            {
                _neutralState.Enter();
                return;
            }
            _stateMachine.ChangeState(_neutralState);
        }

        /// <summary>Nghỉ giữa hai đòn theo phase hiện tại.</summary>
        public void ChangeToNeutral() =>
            ChangeToNeutral(IsArmored ? _data.ArmoredDecisionDelay : _data.UnarmoredDecisionDelay);

        public void ChangeToCombo() => _stateMachine.ChangeState(_comboState);

        public void ChangeToLunge() => _stateMachine.ChangeState(_lungeState);

        public void ChangeToStomp() => _stateMachine.ChangeState(_stompState);

        public void ChangeToSmokeBomb() => _stateMachine.ChangeState(_smokeBombState);

        public void ChangeToTempest() => _stateMachine.ChangeState(_tempestState);

        /// <summary>Độn khói tới <paramref name="destinationX"/> (đã kiểm tra bằng <see cref="TryFindTeleportDestination"/>).</summary>
        public void ChangeToTeleport(float destinationX)
        {
            _teleportState.Prepare(destinationX);
            _stateMachine.ChangeState(_teleportState);
        }

        /// <summary>
        /// Điểm đến độn khói: trên mặt sân, cách Ninja ≥ <c>TeleportMinPlayerDistance</c>, cách chỗ đứng hiện tại
        /// ≤ <c>TeleportMaxDistance</c>. Ưu tiên sau lưng Ninja, rồi trước mặt, cuối cùng là áp sát hết tầm dịch chuyển.
        /// </summary>
        public bool TryFindTeleportDestination(out float destinationX)
        {
            destinationX = Position.x;
            if (!HasTarget)
            {
                return false;
            }
            float targetX = TargetPosition.x;
            int direction = TargetDirection;
            float gap = _data.TeleportMinPlayerDistance + TeleportGapPadding;
            float behind = targetX + direction * gap;
            float front = targetX - direction * gap;
            float closest = Position.x + direction * _data.TeleportMaxDistance;
            return TryAcceptDestination(behind, targetX, out destinationX)
                || TryAcceptDestination(front, targetX, out destinationX)
                || TryAcceptDestination(closest, targetX, out destinationX);
        }

        /// <summary>Death state diễn xong (mờ dần + khói).</summary>
        public void MarkDefeated()
        {
            if (IsDefeated)
            {
                return;
            }
            IsDefeated = true;
            if (_encounterChannel != null)
            {
                _encounterChannel.Raise(string.Empty);
            }
            GameLog.Info("[Kagemusha] Kẻ thế thân đã gục — bùa niêm phong cháy.", this);
            Defeated?.Invoke(this);
        }

        /// <summary>Tắt va chạm thân (xác boss không chặn đường).</summary>
        public void DisableBody()
        {
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.simulated = false;
            _isShadowVisible = false;
        }

        // 8. Private methods
        private T GetOrAddComponent<T>() where T : Component =>
            TryGetComponent(out T component) ? component : gameObject.AddComponent<T>();

        private bool TryAcceptDestination(float x, float targetX, out float destinationX)
        {
            destinationX = x;
            bool isOnFloor = Mathf.Abs(ClampToFloor(x) - x) <= Mathf.Epsilon;
            return isOnFloor
                && Mathf.Abs(x - Position.x) <= _data.TeleportMaxDistance
                && Mathf.Abs(x - targetX) >= _data.TeleportMinPlayerDistance
                && (_arena == null || !_arena.IsBurningAt(x));
        }

        private void FindTarget()
        {
            if (_targetPlayer == null)
            {
                _targetPlayer = FindAnyObjectByType<PlayerController>();
            }
            if (_targetPlayer != null && _targetCollider == null)
            {
                _targetCollider = _targetPlayer.GetComponent<Collider2D>();
                _targetHurtbox = _targetPlayer.GetComponent<Hurtbox>();
            }
        }

        private void OnDamaged(DamageInfo info, HitReaction reaction)
        {
            if (reaction == HitReaction.Killed)
            {
                IsDead = true;
                _stateMachine.ChangeState(_deathState);
                return;
            }
            if (!IsEngaged && _arena != null)
            {
                _arena.StartEncounter();
            }
            TargetPhase = KagemushaPhaseRules.Evaluate(TargetPhase, _health.CurrentHealth, _health.MaxHealth,
                _data.Phase2Threshold, _data.Phase3Threshold);
        }

        private void OnHealthChanged(int current, int max)
        {
            if (_healthChannel != null)
            {
                _healthChannel.Raise(current, max);
            }
        }

        private void RaisePhase()
        {
            if (_phaseChannel != null)
            {
                _phaseChannel.Raise(Phase);
            }
        }

        private void OnHitboxOpened(int attackId)
        {
            AttackLanded = false;
            AttackData attack = _data.GetAttack(attackId);
            if (attack == null)
            {
                return;
            }
            int strike = KagemushaTempestLedger.StrikeFromAttackId(attackId);
            if (strike > 0)
            {
                // Nhát chém Tempest: quét riêng để chung khóa trúng với kiếm gió và trừ chỗ trú.
                _tempestMelee = attack;
                _tempestMeleeStrike = strike;
                SweepTempestMelee();
                return;
            }
            _hitbox.Open(attack, FacingDirection);
        }

        private void OnHitboxClosed()
        {
            _hitbox.Close();
            _tempestMelee = null;
        }

        private void OnHitboxHit(Hurtbox target, HitReaction reaction) => AttackLanded = true;

        private void OnCueRaised(KagemushaCue cue)
        {
            if (_stateMachine.CurrentState is KagemushaState state)
            {
                state.OnCue(cue);
            }
        }

        private void SweepTempestMelee()
        {
            int facing = FacingDirection;
            Vector2 center = Position + new Vector2(_tempestMelee.HitboxOffset.x * facing, _tempestMelee.HitboxOffset.y);
            TryTempestHit(_tempestMelee, center, _tempestMelee.HitboxSize, _tempest.CastId, _tempestMeleeStrike, facing);
        }

        private KagemushaWindSlash RentWind()
        {
            int active = 0;
            KagemushaWindSlash free = null;
            foreach (KagemushaWindSlash wind in _winds)
            {
                if (wind.IsFlying)
                {
                    active++;
                }
                else if (free == null)
                {
                    free = wind;
                }
            }
            if (active >= _data.WindMaxActive)
            {
                return null;
            }
            return free != null ? free : CreateWind();
        }

        private KagemushaWindSlash CreateWind()
        {
            if (_fxController == null)
            {
                return null;
            }
            // Ở gốc scene (không đi theo boss) — như mọi FX của Kagemusha.
            var go = new GameObject(WindSlashName);
            go.SetActive(false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingLayerName = _animator.Renderer.sortingLayerName;
            renderer.sortingOrder = _animator.Renderer.sortingOrder + FxSortingOffset;
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = _fxController;
            KagemushaWindSlash wind = go.AddComponent<KagemushaWindSlash>();
            _winds.Add(wind);
            return wind;
        }

        private void DespawnWinds()
        {
            foreach (KagemushaWindSlash wind in _winds)
            {
                if (wind != null && wind.IsFlying)
                {
                    wind.Despawn();
                }
            }
        }

        private void UpdateShadow()
        {
            if (_shadow == null)
            {
                return;
            }
            bool isVisible = _isShadowVisible && isActiveAndEnabled;
            _shadow.enabled = isVisible;
            if (!isVisible)
            {
                return;
            }
            // Chiếu xuống nền ngay dưới chân — không bay lên theo thân lúc nhảy.
            Vector2 position = Position;
            float floorY = position.y;
            RaycastHit2D hit = Physics2D.Raycast(position + Vector2.up * GroundProbeLift, Vector2.down, FloorProbeDepth,
                GameLayers.SolidGroundMask);
            if (hit.collider != null)
            {
                floorY = hit.point.y;
            }
            _shadow.transform.position = new Vector3(position.x, floorY + _data.ShadowOffsetY, 0f);
        }

        private static void Shuffle(List<float> values)
        {
            for (int i = values.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (values[i], values[j]) = (values[j], values[i]);
            }
        }
    }
}

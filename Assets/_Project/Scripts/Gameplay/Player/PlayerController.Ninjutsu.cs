using System;
using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Level;
using SecretMission.Gameplay.Vfx;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Kết ấn + nhẫn thuật + thanh Ki của Ninja (art redesign: <c>HandSeal_State.json</c>, <c>Ninjutsu.json</c>).
    /// <list type="bullet">
    /// <item>Bấm <b>Ninjutsu</b> (I / LB) khi đứng trên đất → vào thế kết ấn (HandSealEnter → HandSealHold, khóa di chuyển)
    /// và <b>giữ thế</b> cho tới khi bấm lại phím Ninjutsu (HandSealExit) hoặc nhập đúng chuỗi ấn của một thuật.
    /// Kiếm đang trên tay thì tra kiếm xong mới vào thế.</item>
    /// <item>Trong thế: mỗi lần bấm một hướng (WASD / mũi tên / cần / D-pad) là một ấn (HandSealInput); bấm dồn thì xếp hàng.
    /// Xong mỗi ấn thì so với chuỗi ấn của Gama / Kuji (<see cref="SealResolver"/>, số liệu ở <see cref="PlayerStatsSO"/>).
    /// Khớp trọn + đủ Ki → thi triển; sai ấn hoặc thiếu Ki → chuỗi xóa về đầu (<see cref="SealsBroken"/>), vẫn giữ thế.</item>
    /// <item><b>Gama no Jutsu</b> (1/2 thanh Ki): GamaCast áp tay xuống đất (event NinjutsuRelease) → trừ Ki, triệu hồi
    /// <c>Jutsu_Gama</c> trước mặt; cóc chạm đất (cue của <see cref="SpriteSequence"/>) → sóng chấn động <see cref="Hitbox.Strike"/>.</item>
    /// <item><b>Kuji-kiri</b> (2/3 thanh Ki): KujiDraw → KujiSlash nhảy lùi theo motion track của art; event NinjutsuRelease → trừ
    /// Ki, phóng <c>Jutsu_Kuji</c> (<see cref="KujiCutWave"/>, phá thế thủ). Xong thì tra kiếm như sau combo.</item>
    /// <item><b>Ki</b> (<see cref="KiGauge"/>): đầy khi bắt đầu màn; +1/10 trần mỗi nhát Katana trúng địch; hồi liên tục khi
    /// đứng gần đền checkpoint (<see cref="Checkpoint.AnyWithin"/>). HUD nghe <c>OnPlayerKiChanged</c>.
    /// Bị đánh trước lúc phóng thì thuật hủy, không mất Ki.</item>
    /// </list>
    /// </summary>
    public sealed partial class PlayerController
    {
        // 3. Private fields
        private readonly KiGauge _ki = new();
        private readonly HandSealTracker _sealTracker = new();

        /// <summary>Đã bấm Ninjutsu khi kiếm còn trên tay — vào thế kết ấn ngay khi tra kiếm xong.</summary>
        private bool _pendingSealEntry;

        /// <summary>Hướng đang giữ ở frame trước — chỉ tính ấn ở cạnh lên (không tính phím lặp / giữ).</summary>
        private SealDirection _lastSealDirection;

        private NinjutsuKind _castingJutsu;
        private bool _isJutsuReleased;
        private bool _isKujiSlashing;

        /// <summary>Thời gian đã chạy của đoạn nhảy lùi Kuji (s); âm = không nhảy.</summary>
        private float _kujiRecoilTime = -1f;
        private bool _hasPendingKujiRecoil;

        private int _lastRaisedKi = -1;
        private SpriteSequence _gamaEffect;
        private KujiCutWave _kujiEffect;
        private PlayerCombatFeedback _combatFeedback;
        private bool _hasWarnedMissingJutsuPrefab;

        // 4. Properties
        public float CurrentKi => _ki.Current;

        public float MaxKi => _ki.Max;

        /// <summary>Đang ở thế kết ấn (kể cả vào / ra thế).</summary>
        public bool IsSealing => _sealTracker.IsActive;

        /// <summary>Nhẫn thuật đang thi triển (None nếu không).</summary>
        public NinjutsuKind CastingNinjutsu => _castingJutsu;

        /// <summary>Đang kết ấn hoặc thi triển — khóa di chuyển, chém, nhảy, Dash.</summary>
        private bool IsUsingNinjutsu => _sealTracker.IsActive || _castingJutsu != NinjutsuKind.None;

        // 5. Events
        /// <summary>(current, max) mỗi khi Ki đổi.</summary>
        public event Action<float, float> KiChanged;

        /// <summary>Một ấn vừa kết xong (SFX tiếng vải / tay).</summary>
        public event Action<SealDirection> SealFormed;

        /// <summary>Ấn sai hoặc thiếu Ki — chuỗi ấn xóa về đầu (vẫn giữ thế).</summary>
        public event Action SealsBroken;

        /// <summary>Bắt đầu thi triển (đủ ấn, đủ Ki).</summary>
        public event Action<NinjutsuKind> NinjutsuStarted;

        /// <summary>Thuật được phóng ra (cóc được triệu hồi / lưới chín nhát bay đi) — đã trừ Ki.</summary>
        public event Action<NinjutsuKind> NinjutsuFired;

        // 6. Unity lifecycle
        private void OnDestroy()
        {
            // Hiệu ứng nằm ở gốc scene (không theo Player) — dọn khi Player bị hủy.
            if (_gamaEffect != null)
            {
                Destroy(_gamaEffect.gameObject);
            }
            if (_kujiEffect != null)
            {
                Destroy(_kujiEffect.gameObject);
            }
        }

        // 8. Private methods
        private void OnNinjutsuPressed()
        {
            if (IsControlLocked || IsOnLedge || _castingJutsu != NinjutsuKind.None)
            {
                return;
            }
            if (_sealTracker.IsActive)
            {
                ExitSeals();
                return;
            }
            if (_pendingSealEntry)
            {
                _pendingSealEntry = false;
                return;
            }
            if (!IsGrounded || IsDashing || IsAttacking)
            {
                return;
            }
            _pendingSealEntry = true;
            // Đang giữ thế chém chờ đòn kế: bỏ combo window để tra kiếm ngay.
            if (ComboStep > 0)
            {
                _comboTracker.Reset();
            }
        }

        /// <summary>
        /// Vào thế kết ấn khi đã bấm Ninjutsu và kiếm đã về vỏ (art: weaponRequirement = sheathed). Kiếm đang trên tay thì
        /// chỉ chờ Sheathe — bỏ qua ReturnIdle để vào thế ngay. Trả true khi vừa vào thế (đã phát HandSealEnter).
        /// </summary>
        private bool TryBeginPendingSeals()
        {
            if (!_pendingSealEntry)
            {
                return false;
            }
            if (!IsGrounded || IsDashing || IsAttacking || IsOnLedge)
            {
                _pendingSealEntry = false;
                return false;
            }
            if (_isSwordDrawn || ComboStep > 0)
            {
                // PlayStandingAnimation đang tra kiếm (Sheathe).
                return false;
            }
            _pendingSealEntry = false;
            _isReturningToIdle = false;
            _sealTracker.Begin();
            _lastSealDirection = SealResolver.FromAxis(_input.Move);
            _hasPendingLand = false;
            _hasPendingDashBrake = false;
            _idleTimer = 0f;
            if (_animator != null)
            {
                _animator.Face(_facingDirection);
                _animator.Play(PlayerAnimation.HandSealEnter, restart: true);
            }
            RaiseSealsChanged(SealResolver.StanceMarker);
            return true;
        }

        /// <summary>Update khi đang kết ấn / thi triển.</summary>
        private void UpdateNinjutsu()
        {
            _moveDirection = 0;
            if (_castingJutsu != NinjutsuKind.None)
            {
                UpdateCast();
                return;
            }

            SealDirection direction = SealResolver.FromAxis(_input.Move);
            if (direction != SealDirection.None && direction != _lastSealDirection)
            {
                _sealTracker.QueueSeal(direction);
            }
            _lastSealDirection = direction;
            _verticalDirection = 0;

            bool isClipFinished = _animator == null || _animator.IsCurrentFinished;
            HandSealStep step = _sealTracker.Tick(isClipFinished);
            switch (step)
            {
                case HandSealStep.PlayHold:
                    Play(PlayerAnimation.HandSealHold, restart: true);
                    break;
                case HandSealStep.PlayGesture:
                    Play(PlayerAnimation.HandSealInput, restart: true);
                    break;
                case HandSealStep.SealCompleted:
                    OnSealCompleted();
                    break;
                case HandSealStep.Exited:
                    RaiseSealsChanged(string.Empty);
                    Play(PlayerAnimation.Idle, restart: true);
                    break;
            }
        }

        private void OnSealCompleted()
        {
            IReadOnlyList<SealDirection> entered = _sealTracker.Entered;
            SealFormed?.Invoke(entered[entered.Count - 1]);
            RaiseSealsChanged(SealResolver.FormatStance(entered));

            SealMatch match = SealResolver.Resolve(entered, _stats.Gama, _stats.Kuji, out NinjutsuKind kind);
            if (match == SealMatch.Failed)
            {
                ResetSeals();
                return;
            }
            if (match == SealMatch.Matched)
            {
                NinjutsuData data = _stats.GetNinjutsu(kind);
                if (data == null || !_ki.CanSpendRatio(data.KiCostRatio))
                {
                    // Thiếu Ki: không thi triển, giữ thế để người chơi chờ hồi Ki hoặc bấm lại phím để buông ấn.
                    ResetSeals();
                    return;
                }
                StartCast(kind);
                return;
            }

            // Còn dang dở: ấn kế đã xếp hàng thì làm luôn (không chen một frame Hold).
            if (_sealTracker.Tick(isClipFinished: false) == HandSealStep.PlayGesture)
            {
                Play(PlayerAnimation.HandSealInput, restart: true);
            }
            else
            {
                Play(PlayerAnimation.HandSealHold, restart: true);
            }
        }

        /// <summary>Buông ấn (bấm lại phím Ninjutsu): bỏ hàng đợi, phát HandSealExit.</summary>
        private void ExitSeals()
        {
            _sealTracker.Cancel();
            RaiseSealsChanged(string.Empty);
            Play(PlayerAnimation.HandSealExit, restart: true);
        }

        /// <summary>Chuỗi ấn sai / thiếu Ki: xóa chuỗi đã nhập nhưng vẫn giữ thế kết ấn (HandSealHold).</summary>
        private void ResetSeals()
        {
            _sealTracker.ResetSequence();
            SealsBroken?.Invoke();
            RaiseSealsChanged(SealResolver.StanceMarker);
            Play(PlayerAnimation.HandSealHold, restart: true);
        }

        private void StartCast(NinjutsuKind kind)
        {
            _sealTracker.Clear();
            RaiseSealsChanged(string.Empty);
            _castingJutsu = kind;
            _isJutsuReleased = false;
            _isKujiSlashing = false;
            Play(kind == NinjutsuKind.Gama ? PlayerAnimation.GamaCast : PlayerAnimation.KujiDraw, restart: true);
            NinjutsuStarted?.Invoke(kind);
        }

        private void UpdateCast()
        {
            bool isClipFinished = _animator == null || _animator.IsCurrentFinished;
            if (!isClipFinished)
            {
                return;
            }
            if (_castingJutsu == NinjutsuKind.Kuji && !_isKujiSlashing)
            {
                _isKujiSlashing = true;
                _isSwordDrawn = true;
                _hasPendingKujiRecoil = true;
                Play(PlayerAnimation.KujiSlash, restart: true);
                return;
            }
            if (_animator == null && !_isJutsuReleased)
            {
                // Không có Animator thì không có Animation Event — phóng thuật ngay để không mất tác dụng.
                OnNinjutsuReleased();
            }
            // Xong: Gama về Idle; Kuji giữ kiếm trên tay → PlayStandingAnimation tra kiếm.
            EndCast();
        }

        private void EndCast()
        {
            _castingJutsu = NinjutsuKind.None;
            _isKujiSlashing = false;
            _hasPendingKujiRecoil = false;
            _kujiRecoilTime = -1f;
        }

        /// <summary>Animation Event NinjutsuRelease: GamaCast chạm đất / KujiSlash tung lưới chém.</summary>
        private void OnNinjutsuReleased()
        {
            if (_castingJutsu == NinjutsuKind.None || _isJutsuReleased)
            {
                return;
            }
            NinjutsuData data = _stats.GetNinjutsu(_castingJutsu);
            if (data == null || !_ki.TrySpendRatio(data.KiCostRatio))
            {
                return;
            }
            _isJutsuReleased = true;
            RaiseKiChanged();
            Vector2 feet = _rigidbody.position;
            if (_castingJutsu == NinjutsuKind.Gama)
            {
                SpriteSequence gama = GetGamaEffect();
                if (gama != null)
                {
                    gama.Play(new Vector2(feet.x + data.Hit.HitboxOffset.x * _facingDirection, feet.y), _facingDirection);
                }
            }
            else
            {
                KujiCutWave kuji = GetKujiEffect();
                if (kuji != null)
                {
                    kuji.Launch(feet, _facingDirection, data.Hit, _hitbox, GameLayers.EnemyMask);
                }
            }
            NinjutsuFired?.Invoke(_castingJutsu);
        }

        /// <summary>Cóc chạm đất: sóng chấn động quanh điểm đáp (đòn nặng → địch ngã khuỵu) + rung camera.</summary>
        private void OnGamaImpact(SpriteSequence effect)
        {
            AttackData hit = _stats.Gama.Hit;
            int facing = effect.transform.localScale.x < 0f ? -1 : 1;
            Vector2 center = (Vector2)effect.transform.position + new Vector2(0f, hit.HitboxOffset.y);
            _hitbox.Strike(hit, center, facing);
            if (_combatFeedback != null)
            {
                _combatFeedback.Rumble(_stats.ShakeKill);
            }
        }

        private SpriteSequence GetGamaEffect()
        {
            if (_gamaEffect == null && _gamaEffectPrefab != null)
            {
                // parent = null: hiệu ứng đứng yên ở điểm triệu hồi, không đi theo Ninja.
                _gamaEffect = Instantiate(_gamaEffectPrefab);
                _gamaEffect.name = _gamaEffectPrefab.name;
                _gamaEffect.Cued += OnGamaImpact;
            }
            WarnIfMissing(_gamaEffect);
            return _gamaEffect;
        }

        private KujiCutWave GetKujiEffect()
        {
            if (_kujiEffect == null && _kujiEffectPrefab != null)
            {
                _kujiEffect = Instantiate(_kujiEffectPrefab);
                _kujiEffect.name = _kujiEffectPrefab.name;
            }
            WarnIfMissing(_kujiEffect);
            return _kujiEffect;
        }

        private void WarnIfMissing(UnityEngine.Object effect)
        {
            if (effect != null || _hasWarnedMissingJutsuPrefab)
            {
                return;
            }
            _hasWarnedMissingJutsuPrefab = true;
            GameLog.Warning("[PlayerController] Player chưa gán prefab Jutsu_Gama / Jutsu_Kuji — nhẫn thuật không có hiệu ứng " +
                "/ sát thương. Chạy SecretMission ▸ Setup ▸ Build Player Animations (5.1).", this);
        }

        /// <summary>FixedUpdate khi đang kết ấn / thi triển: đứng yên (giảm tốc về 0), Kuji nhảy lùi theo motion track.</summary>
        private void UpdateNinjutsuPhysics(float deltaTime)
        {
            if (_hasPendingKujiRecoil)
            {
                _hasPendingKujiRecoil = false;
                _kujiRecoilTime = 0f;
            }
            if (_kujiRecoilTime >= 0f && ApplyKujiRecoil(deltaTime))
            {
                return;
            }

            ApplyGravity();
            var motion = new HorizontalMotion(_stats.MaxRunSpeed, 0f, _stats.GroundDeceleration, 0f);
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = motion.Step(velocity.x, 0, deltaTime);
            _rigidbody.linearVelocity = velocity;
        }

        /// <summary>
        /// Vận tốc = độ dốc đoạn key hiện tại của <see cref="PlayerStatsSO.KujiRecoilKeys"/> (x lật theo hướng nhìn), tắt
        /// trọng lực trong lúc nhảy — Rigidbody vẫn va chạm tường. Trả false khi đã hết đoạn nhảy.
        /// </summary>
        private bool ApplyKujiRecoil(float deltaTime)
        {
            Vector3[] keys = _stats.KujiRecoilKeys;
            if (keys == null || keys.Length < 2 || _kujiRecoilTime >= keys[^1].x)
            {
                _kujiRecoilTime = -1f;
                Vector2 stop = _rigidbody.linearVelocity;
                stop.x = 0f;
                stop.y = Mathf.Min(stop.y, 0f);
                _rigidbody.linearVelocity = stop;
                return false;
            }
            int segment = 1;
            while (segment < keys.Length - 1 && _kujiRecoilTime >= keys[segment].x)
            {
                segment++;
            }
            Vector3 a = keys[segment - 1];
            Vector3 b = keys[segment];
            float span = Mathf.Max(0.0001f, b.x - a.x);
            _rigidbody.gravityScale = 0f;
            _rigidbody.linearVelocity = new Vector2((b.y - a.y) / span * _facingDirection, (b.z - a.z) / span);
            _kujiRecoilTime += deltaTime;
            return true;
        }

        /// <summary>Hủy kết ấn / thi triển (bị đánh, chết, tắt component). Thuật đã phóng thì hiệu ứng vẫn chạy tiếp.</summary>
        private void CancelNinjutsu()
        {
            _pendingSealEntry = false;
            if (_sealTracker.IsActive)
            {
                _sealTracker.Clear();
                RaiseSealsChanged(string.Empty);
            }
            if (_castingJutsu != NinjutsuKind.None)
            {
                EndCast();
            }
        }

        /// <summary>Đứng gần đền checkpoint (hokora): Ki hồi liên tục theo <see cref="PlayerStatsSO.ShrineKiRegenRatio"/>.</summary>
        private void UpdateShrineKi(float deltaTime)
        {
            if (IsDead || _ki.Current >= _ki.Max || _stats.ShrineKiRegenRatio <= 0f)
            {
                return;
            }
            if (Checkpoint.AnyWithin(_rigidbody.position, _stats.ShrineKiRegenRadius))
            {
                GainKi(_stats.ShrineKiRegenRatio * _ki.Max * deltaTime);
            }
        }

        private void GainKi(float amount)
        {
            if (!IsDead && _ki.Add(amount) > 0f)
            {
                RaiseKiChanged();
            }
        }

        private void RaiseKiChanged(bool force = false)
        {
            KiChanged?.Invoke(_ki.Current, _ki.Max);
            int current = Mathf.FloorToInt(_ki.Current);
            if (_kiChangedChannel == null || (!force && current == _lastRaisedKi))
            {
                return;
            }
            _lastRaisedKi = current;
            _kiChangedChannel.Raise(current, Mathf.RoundToInt(_ki.Max));
        }

        private void RaiseSealsChanged(string seals)
        {
            if (_sealsChangedChannel != null)
            {
                _sealsChangedChannel.Raise(seals);
            }
        }

        private void Play(PlayerAnimation animation, bool restart)
        {
            if (_animator != null)
            {
                _animator.Face(_facingDirection);
                _animator.Play(animation, restart);
            }
        }
    }
}

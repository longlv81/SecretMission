using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Level;
using SecretMission.Gameplay.Player;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Đấu trường sân chùa của Kagemusha (Stage 03): biên sân, cổng chắn kekkai, chỗ trú Tempest, đèn lồng rơi lửa.
    /// <list type="bullet">
    /// <item><b>Vào trận</b>: Ninja bước qua <see cref="_encounterStartX"/> → bật cổng chắn (không lùi về thềm trái được)
    /// + <see cref="KagemushaBoss.Engage"/>.</item>
    /// <item><b>Ninja tử trận</b>: boss đứng yên; hồi sinh ở hokora (<see cref="StageRespawner.Respawned"/>) → tắt cổng
    /// chắn, tắt lửa, boss về đầy máu phase 1. Bước vào lại là đánh lại từ đầu.</item>
    /// <item><b>Bão kiếm gió</b> (Tempest, phase 3): lúc boss tụ lực, sân hiện <b>vùng cảnh báo đỏ</b> nhấp nháy đúng tầm
    /// với của 3 nhát chém + đường bay kiếm gió (<see cref="ShowDangerZone"/>), khoét chỗ trú. Chém / gió không trúng
    /// người có tâm thân nằm trong chỗ trú (layout <c>@refuge</c>: mép thềm hai bên — bám mép tường —, ván giữa sân).</item>
    /// <item><b>Đèn lồng</b> (phase 3): mỗi <c>LanternCycle</c> giây thả đèn đang treo gần Ninja nhất; chỉ một đèn báo hiệu
    /// cùng lúc, tối đa <c>MaxFires</c> đám lửa; tạm ngưng trong lúc Tempest.</item>
    /// <item><b>Boss chết</b>: tắt lửa, tắt cổng chắn (cổng ra do <c>DefeatBossCondition</c> mở).</item>
    /// </list>
    /// Builder (StageLayoutBuilder ▸ Build Stage 03) đặt component này dưới <c>--- ENTITIES ---</c> và gán biên từ layout.
    /// </summary>
    public sealed class KagemushaArena : MonoBehaviour
    {
        // 1. Constants
        private const float MarkerLift = 0.02f;

        /// <summary>Chu kỳ nhấp nháy vùng cảnh báo (s) — đủ nhanh để thấy là nguy hiểm, không gây chói.</summary>
        private const float DangerPulsePeriod = 0.35f;

        /// <summary>Alpha thấp nhất khi nhấp nháy (tỉ lệ alpha của <c>_dangerColor</c>).</summary>
        private const float DangerPulseMin = 0.45f;

        // 2. Serialized fields
        [Header("References")]
        [SerializeField] private KagemushaBoss _boss;

        [Tooltip("Rào kekkai (collider rắn) bật lúc vào trận, chặn đường lui về thềm trái.")]
        [SerializeField] private GameObject _barrier;

        [SerializeField] private KagemushaLanternHazard[] _lanterns = new KagemushaLanternHazard[0];

        [Tooltip("Để trống sẽ tự tìm trong scene.")]
        [SerializeField] private StageRespawner _respawner;

        [Header("Bounds (world units)")]
        [Tooltip("Chân Ninja vượt quá x này thì vào trận.")]
        [SerializeField] private float _encounterStartX = 13f;

        [SerializeField] private float _floorMinX = 17f;
        [SerializeField] private float _floorMaxX = 46f;
        [SerializeField] private float _floorY;

        [Tooltip("Chỗ trú Bão kiếm gió (world rect) — tâm collider Ninja nằm trong là an toàn.")]
        [SerializeField] private Rect[] _refuges = new Rect[0];

        [Header("Visuals")]
        [Tooltip("VFX_Kagemusha_DangerZone.png (Tiled) — vùng cảnh báo lúc tụ lực Tempest, tô màu _dangerColor.")]
        [SerializeField] private Sprite _dangerSprite;

        [SerializeField] private Color _dangerColor = new Color(0.95f, 0.1f, 0.08f, 0.55f);

        [Tooltip("VFX_Kagemusha_Marker.png — dấu chỗ đáp / chỗ hiện ra.")]
        [SerializeField] private Sprite _markerSprite;

        [SerializeField] private Color _markerColor = new Color(0.85f, 0.12f, 0.1f, 0.75f);

        // 3. Private fields
        private KagemushaDataSO _data;
        private PlayerController _player;
        private readonly List<SpriteRenderer> _dangerSegments = new();
        private readonly List<float> _dangerCuts = new();
        private SpriteRenderer _marker;
        private Transform _dangerRoot;
        private bool _isDangerVisible;
        private float _dangerTimer;
        private bool _isLanternPhase;
        private float _lanternTimer;

        // 4. Properties
        public float FloorMinX => _floorMinX;
        public float FloorMaxX => _floorMaxX;
        public float FloorY => _floorY;
        public IReadOnlyList<Rect> Refuges => _refuges;
        public bool IsEncounterActive { get; private set; }
        public bool IsFinished { get; private set; }

        /// <summary>Đang trong Bão kiếm gió — chỗ trú được giữ, không thả đèn.</summary>
        public bool IsTempestActive { get; private set; }

        // 6. Unity lifecycle
        private void Awake()
        {
            if (_boss == null)
            {
                _boss = FindAnyObjectByType<KagemushaBoss>();
            }
            if (_respawner == null)
            {
                _respawner = FindAnyObjectByType<StageRespawner>();
            }
            _data = _boss != null ? _boss.Data : null;
            if (_data != null)
            {
                foreach (KagemushaLanternHazard lantern in _lanterns)
                {
                    if (lantern != null)
                    {
                        lantern.Initialize(_data, _floorY);
                    }
                }
            }
            if (_barrier != null)
            {
                _barrier.SetActive(false);
            }
            BuildMarker();
        }

        private void OnEnable()
        {
            if (_respawner != null)
            {
                _respawner.Respawned += OnPlayerRespawned;
            }
        }

        private void Start() => FindPlayer();

        private void Update()
        {
            if (_player == null)
            {
                FindPlayer();
            }
            if (!IsEncounterActive && !IsFinished && _player != null && !_player.IsDead
                && _player.transform.position.x >= _encounterStartX)
            {
                StartEncounter();
            }
            UpdateDangerPulse(Time.deltaTime);
            UpdateLanterns(Time.deltaTime);
        }

        private void OnDisable()
        {
            if (_respawner != null)
            {
                _respawner.Respawned -= OnPlayerRespawned;
            }
            if (_player != null)
            {
                _player.Died -= OnPlayerDied;
            }
        }

        // 7. Public methods
        public void StartEncounter()
        {
            if (IsEncounterActive || IsFinished || _boss == null)
            {
                return;
            }
            IsEncounterActive = true;
            if (_barrier != null)
            {
                _barrier.SetActive(true);
            }
            GameLog.Info("[KagemushaArena] Kagemusha rút kiếm — cổng kết giới đóng.", this);
            _boss.Engage();
        }

        /// <summary>Boss bị hạ: tắt lửa, mở cổng chắn, không vào trận lại nữa.</summary>
        public void EndEncounter()
        {
            IsFinished = true;
            IsEncounterActive = false;
            StopHazards();
            if (_barrier != null)
            {
                _barrier.SetActive(false);
            }
        }

        /// <summary>Phase 3 bắt đầu: thả đèn sau <c>LanternStartDelay</c>.</summary>
        public void BeginLanternPhase()
        {
            if (_data == null)
            {
                return;
            }
            _isLanternPhase = true;
            _lanternTimer = _data.LanternStartDelay;
        }

        public void SetTempestActive(bool isActive) => IsTempestActive = isActive;

        /// <summary>
        /// Hiện vùng cảnh báo đỏ trên mặt sân từ <paramref name="minX"/> tới <paramref name="maxX"/>, cao
        /// <paramref name="height"/> (unit, tính từ mặt sân) — kẹp vào biên sân; phần nằm dưới chỗ trú chỉ cao tới đáy chỗ
        /// trú, nên người chơi thấy rõ chỗ nào an toàn. Gọi lại thì vẽ lại theo vùng mới.
        /// </summary>
        public void ShowDangerZone(float minX, float maxX, float height)
        {
            if (_dangerSprite == null)
            {
                return;
            }
            EnsureDangerRoot();
            minX = Mathf.Max(minX, _floorMinX);
            maxX = Mathf.Min(maxX, _floorMaxX);
            _dangerCuts.Clear();
            _dangerCuts.Add(minX);
            _dangerCuts.Add(maxX);
            foreach (Rect refuge in _refuges)
            {
                if (refuge.xMin > minX && refuge.xMin < maxX)
                {
                    _dangerCuts.Add(refuge.xMin);
                }
                if (refuge.xMax > minX && refuge.xMax < maxX)
                {
                    _dangerCuts.Add(refuge.xMax);
                }
            }
            _dangerCuts.Sort();

            int used = 0;
            for (int i = 0; i < _dangerCuts.Count - 1; i++)
            {
                float x0 = _dangerCuts[i];
                float x1 = _dangerCuts[i + 1];
                if (x1 - x0 <= Mathf.Epsilon)
                {
                    continue;
                }
                float midX = (x0 + x1) * 0.5f;
                float segmentHeight = height;
                foreach (Rect refuge in _refuges)
                {
                    if (midX >= refuge.xMin && midX <= refuge.xMax)
                    {
                        segmentHeight = Mathf.Min(segmentHeight, Mathf.Max(0f, refuge.yMin - _floorY));
                    }
                }
                if (segmentHeight <= 0f)
                {
                    continue;
                }
                SpriteRenderer segment = GetDangerSegment(used++);
                segment.transform.position = new Vector3(midX, _floorY, 0f);
                segment.size = new Vector2(x1 - x0, segmentHeight);
                segment.gameObject.SetActive(true);
            }
            for (int i = used; i < _dangerSegments.Count; i++)
            {
                _dangerSegments[i].gameObject.SetActive(false);
            }
            _isDangerVisible = used > 0;
            _dangerTimer = 0f;
            _dangerRoot.gameObject.SetActive(_isDangerVisible);
            ApplyDangerAlpha(1f);
        }

        public void HideDangerZone()
        {
            _isDangerVisible = false;
            if (_dangerRoot != null)
            {
                _dangerRoot.gameObject.SetActive(false);
            }
        }

        public void ShowMarker(float x)
        {
            if (_marker == null)
            {
                return;
            }
            _marker.transform.position = new Vector3(x, _floorY + MarkerLift, 0f);
            _marker.enabled = true;
        }

        public void HideMarker()
        {
            if (_marker != null)
            {
                _marker.enabled = false;
            }
        }

        /// <summary>Điểm <paramref name="point"/> (tâm thân) có nằm trong chỗ trú Tempest nào không.</summary>
        public bool IsInRefuge(Vector2 point)
        {
            foreach (Rect refuge in _refuges)
            {
                if (refuge.Contains(point))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Có đám lửa đèn lồng (đang rơi / cháy) quanh x — boss không dịch chuyển vào lửa.</summary>
        public bool IsBurningAt(float x)
        {
            if (_data == null)
            {
                return false;
            }
            float halfWidth = _data.FireSize.x * 0.5f + 0.5f;
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern != null && lantern.IsBusy && !lantern.IsWarning && Mathf.Abs(lantern.X - x) <= halfWidth)
                {
                    return true;
                }
            }
            return false;
        }

        // 8. Private methods
        private void FindPlayer()
        {
            if (_player != null)
            {
                return;
            }
            _player = FindAnyObjectByType<PlayerController>();
            if (_player == null)
            {
                return;
            }
            _player.Died += OnPlayerDied;
        }

        private void OnPlayerDied()
        {
            if (!IsEncounterActive)
            {
                return;
            }
            _isLanternPhase = false;
            HideDangerZone();
            HideMarker();
            if (_boss != null)
            {
                _boss.StandDown();
            }
        }

        private void OnPlayerRespawned()
        {
            if (IsFinished || !IsEncounterActive)
            {
                return;
            }
            IsEncounterActive = false;
            IsTempestActive = false;
            StopHazards();
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern != null)
                {
                    lantern.ResetToHanging();
                }
            }
            if (_barrier != null)
            {
                _barrier.SetActive(false);
            }
            if (_boss != null)
            {
                _boss.ResetToStart();
            }
        }

        private void StopHazards()
        {
            _isLanternPhase = false;
            HideDangerZone();
            HideMarker();
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern != null)
                {
                    lantern.Extinguish();
                }
            }
        }

        private void UpdateLanterns(float deltaTime)
        {
            if (!_isLanternPhase || IsTempestActive || _data == null || _lanterns.Length == 0)
            {
                return;
            }
            _lanternTimer -= deltaTime;
            if (_lanternTimer > 0f)
            {
                return;
            }
            _lanternTimer = _data.LanternCycle;
            TryDropLantern();
        }

        private void TryDropLantern()
        {
            int busy = 0;
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern == null)
                {
                    continue;
                }
                if (lantern.IsWarning)
                {
                    return; // chỉ một đèn báo hiệu cùng lúc
                }
                if (lantern.IsBusy)
                {
                    busy++;
                }
            }
            if (busy >= _data.MaxFires)
            {
                return;
            }

            // Thả đèn đang treo gần Ninja nhất — ép di chuyển, không chặn chỗ trú (layout đã chừa 2 ô quanh chỗ trú).
            float playerX = _player != null ? _player.transform.position.x : (_floorMinX + _floorMaxX) * 0.5f;
            KagemushaLanternHazard best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (KagemushaLanternHazard lantern in _lanterns)
            {
                if (lantern == null || !lantern.IsHanging)
                {
                    continue;
                }
                float distance = Mathf.Abs(lantern.X - playerX);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = lantern;
                }
            }
            if (best != null)
            {
                best.TryTrigger();
            }
        }

        private void UpdateDangerPulse(float deltaTime)
        {
            if (!_isDangerVisible)
            {
                return;
            }
            _dangerTimer += deltaTime;
            float wave = Mathf.PingPong(_dangerTimer / DangerPulsePeriod, 1f);
            ApplyDangerAlpha(Mathf.Lerp(DangerPulseMin, 1f, wave));
        }

        private void ApplyDangerAlpha(float scale)
        {
            Color color = _dangerColor;
            color.a *= scale;
            foreach (SpriteRenderer segment in _dangerSegments)
            {
                segment.color = color;
            }
        }

        private void EnsureDangerRoot()
        {
            if (_dangerRoot != null)
            {
                return;
            }
            _dangerRoot = new GameObject("TempestDangerZone").transform;
            _dangerRoot.SetParent(transform, false);
        }

        private SpriteRenderer GetDangerSegment(int index)
        {
            while (_dangerSegments.Count <= index)
            {
                var segment = new GameObject("DangerZone_Segment");
                segment.transform.SetParent(_dangerRoot, false);
                var renderer = segment.AddComponent<SpriteRenderer>();
                renderer.sprite = _dangerSprite;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.color = _dangerColor;
                // Dưới nhân vật (Props) — vùng cảnh báo là vạch trên sân, không che boss / Ninja.
                renderer.sortingLayerName = GameLayers.Sorting.Props;
                _dangerSegments.Add(renderer);
            }
            return _dangerSegments[index];
        }

        private void BuildMarker()
        {
            if (_markerSprite == null)
            {
                return;
            }
            var marker = new GameObject("Kagemusha_Marker");
            marker.transform.SetParent(transform, false);
            _marker = marker.AddComponent<SpriteRenderer>();
            _marker.sprite = _markerSprite;
            _marker.color = _markerColor;
            _marker.sortingLayerName = GameLayers.Sorting.Props;
            _marker.enabled = false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.9f);
            foreach (Rect refuge in _refuges)
            {
                Gizmos.DrawWireCube(refuge.center, refuge.size);
            }
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.9f);
            Gizmos.DrawLine(new Vector3(_floorMinX, _floorY, 0f), new Vector3(_floorMaxX, _floorY, 0f));
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
            Gizmos.DrawLine(new Vector3(_encounterStartX, _floorY - 2f, 0f), new Vector3(_encounterStartX, _floorY + 12f, 0f));
        }
#endif
    }
}

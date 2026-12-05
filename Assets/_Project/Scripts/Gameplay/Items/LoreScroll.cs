using System;
using SecretMission.Core;
using SecretMission.Core.Codex;
using SecretMission.Core.Events;
using SecretMission.Core.Save;
using UnityEngine;

namespace SecretMission.Gameplay.Items
{
    /// <summary>
    /// Cuộn makimono kiến thức (Codex — mục đích giáo dục): trigger layer Interactable. Ninja chạm vào → ghi
    /// <c>codex.&lt;id&gt;</c> vào save ngay, raise kênh <c>OnScrollFound</c> (HUD hiện "SCROLL FOUND" vài giây, game
    /// KHÔNG dừng) rồi biến mất. Đọc nội dung ở Main Menu ▸ Codex. Cuộn đã nhặt ở lần chơi trước vẫn hiện nhưng mờ đi
    /// và không nhặt lại được (người chơi biết mình đã có). Builder đặt từ header <c>@scroll x y id</c> của layout.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class LoreScroll : MonoBehaviour
    {
        // 1. Constants
        private const float PixelsPerUnit = 16f;

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private CodexLibrarySO _library;

        [Tooltip("Id mục trong Codex Library (builder gán từ '@scroll x y id').")]
        [SerializeField] private string _entryId = string.Empty;

        [Header("Event Channels")]
        [Tooltip("OnScrollFound — tiêu đề mục vừa mở (HUD hiện thông báo).")]
        [SerializeField] private StringEventChannelSO _scrollFoundChannel;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer _visual;

        [Tooltip("Độ đậm của cuộn đã nhặt ở lần chơi trước.")]
        [SerializeField, Range(0f, 1f)] private float _collectedAlpha = 0.35f;

        [Tooltip("Biên độ nhấp nhô (pixel).")]
        [SerializeField, Min(0f)] private float _bobPixels = 1f;

        [Tooltip("Chu kỳ nhấp nhô (s).")]
        [SerializeField, Min(0.1f)] private float _bobPeriod = 1.8f;

        // 3. Private fields
        private SaveManager _save;
        private Vector3 _visualRestPosition;
        private bool _isCollected;

        // 4. Properties
        public string EntryId => _entryId;

        // 5. Events
        public event Action<LoreScroll> Collected;

        // 6. Unity lifecycle
        private void Awake()
        {
            if (_visual != null)
            {
                _visualRestPosition = _visual.transform.localPosition;
            }
        }

        private void Start()
        {
            if (_library != null && _library.Find(_entryId) == null)
            {
                GameLog.Warning($"LoreScroll: Codex không có mục '{_entryId}'.", this);
            }
            _save = SaveManager.GetOrCreate();
            if (CodexProgress.IsCollected(_save.Data, _entryId))
            {
                _isCollected = true;
                SetAlpha(_collectedAlpha);
            }
        }

        private void Update()
        {
            if (_visual == null || _bobPixels <= 0f || _isCollected)
            {
                return;
            }
            float wave = Mathf.Sin(Time.time / _bobPeriod * Mathf.PI * 2f);
            _visual.transform.localPosition = _visualRestPosition + new Vector3(0f, Mathf.Round(wave * _bobPixels) / PixelsPerUnit, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (_isCollected || string.IsNullOrEmpty(_entryId) || body == null || body.gameObject.layer != GameLayers.Player)
            {
                return;
            }
            _isCollected = true;
            if (_save == null)
            {
                _save = SaveManager.GetOrCreate();
            }
            _save.RecordUnlock(CodexProgress.UnlockId(_entryId));

            CodexEntry entry = _library != null ? _library.Find(_entryId) : null;
            if (_scrollFoundChannel != null)
            {
                _scrollFoundChannel.Raise(entry != null ? entry.Title : _entryId);
            }
            GameLog.Info($"Codex: nhặt cuộn '{_entryId}'.", this);
            Collected?.Invoke(this);
            gameObject.SetActive(false);
        }

        // 8. Private methods
        private void SetAlpha(float alpha)
        {
            if (_visual == null)
            {
                return;
            }
            Color color = _visual.color;
            color.a = alpha;
            _visual.color = color;
        }
    }
}

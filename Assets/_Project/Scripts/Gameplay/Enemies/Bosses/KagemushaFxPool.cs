using System;
using System.Collections.Generic;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Hiệu ứng riêng của Kagemusha (khói, bụi dậm, khói dịch chuyển, bóng sàn) phát bằng <c>KagemushaFX_AC</c>.
    /// Mỗi hiệu ứng là một GameObject ở gốc scene (không gắn vào root boss đang di chuyển — moveset), tái dùng qua
    /// danh sách (Object Pool đơn giản). Chủ thể gọi <see cref="Tick"/> mỗi frame để thu hồi hiệu ứng đã phát xong.
    /// </summary>
    public sealed class KagemushaFxPool
    {
        // 1. Constants
        private const string ClipPrefix = "KagemushaFX_";

        // 3. Private fields
        private readonly List<Entry> _entries = new();
        private readonly Dictionary<KagemushaFxAnimation, float> _lengths = new();
        private readonly RuntimeAnimatorController _controller;
        private readonly string _sortingLayer;
        private readonly int _sortingOrder;

        public KagemushaFxPool(RuntimeAnimatorController controller, string sortingLayer, int sortingOrder)
        {
            _controller = controller;
            _sortingLayer = sortingLayer;
            _sortingOrder = sortingOrder;
            if (controller == null)
            {
                return;
            }
            foreach (AnimationClip clip in controller.animationClips)
            {
                string name = clip.name.StartsWith(ClipPrefix, StringComparison.Ordinal)
                    ? clip.name.Substring(ClipPrefix.Length)
                    : clip.name;
                if (Enum.TryParse(name, out KagemushaFxAnimation fx))
                {
                    _lengths[fx] = clip.length;
                }
            }
        }

        // 7. Public methods
        /// <summary>Phát một lần tại <paramref name="feetPosition"/> rồi tự thu hồi.</summary>
        public void Spawn(KagemushaFxAnimation fx, Vector2 feetPosition, bool flipX = false)
        {
            Entry entry = Rent();
            if (entry == null)
            {
                return;
            }
            entry.Transform.position = feetPosition;
            entry.Renderer.flipX = flipX;
            entry.Remaining = _lengths.TryGetValue(fx, out float length) ? length : 0.5f;
            entry.Animator.Play(fx.ToString(), 0, 0f);
        }

        /// <summary>Hiệu ứng lặp do chủ thể tự điều khiển (bóng sàn): không bao giờ tự thu hồi.</summary>
        public SpriteRenderer CreatePersistent(KagemushaFxAnimation fx, string name, int sortingOrderOffset)
        {
            if (_controller == null)
            {
                return null;
            }
            Entry entry = CreateEntry(name);
            entry.IsPersistent = true;
            entry.Renderer.sortingOrder = _sortingOrder + sortingOrderOffset;
            entry.Animator.Play(fx.ToString(), 0, 0f);
            return entry.Renderer;
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.IsPersistent || !entry.IsBusy)
                {
                    continue;
                }
                entry.Remaining -= deltaTime;
                if (entry.Remaining <= 0f)
                {
                    entry.Transform.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Hủy mọi GameObject hiệu ứng (khi boss bị hủy).</summary>
        public void Dispose()
        {
            foreach (Entry entry in _entries)
            {
                if (entry.Transform != null)
                {
                    UnityEngine.Object.Destroy(entry.Transform.gameObject);
                }
            }
            _entries.Clear();
        }

        // 8. Private methods
        private Entry Rent()
        {
            if (_controller == null)
            {
                return null;
            }
            foreach (Entry entry in _entries)
            {
                if (!entry.IsPersistent && !entry.IsBusy)
                {
                    entry.Transform.gameObject.SetActive(true);
                    return entry;
                }
            }
            return CreateEntry("KagemushaFX");
        }

        private Entry CreateEntry(string name)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingLayerName = _sortingLayer;
            renderer.sortingOrder = _sortingOrder;
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = _controller;
            var entry = new Entry(go.transform, renderer, animator);
            _entries.Add(entry);
            return entry;
        }

        private sealed class Entry
        {
            public Entry(Transform transform, SpriteRenderer renderer, Animator animator)
            {
                Transform = transform;
                Renderer = renderer;
                Animator = animator;
            }

            public Transform Transform { get; }
            public SpriteRenderer Renderer { get; }
            public Animator Animator { get; }
            public bool IsPersistent { get; set; }
            public float Remaining { get; set; }
            public bool IsBusy => Transform != null && Transform.gameObject.activeSelf;
        }
    }
}

using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>Cosmetic slash and power aura, driven by the body's authored clip curves.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class KagemushaTraceVisual : MonoBehaviour
    {
        private SpriteRenderer _body;
        private SpriteRenderer _trace;
        private SpriteRenderer _aura;

        private void Awake() => PrepareTrace();

        [ContextMenu("Prepare Slash Trace")]
        private void PrepareTrace()
        {
            _body = GetComponent<SpriteRenderer>();
            _trace = PrepareChild("SlashTrace");
            _aura = PrepareChild("PowerAura");
            SyncAppearance();
            if (Application.isPlaying) GetComponent<Animator>().Rebind();
            Clear();
        }

        private SpriteRenderer PrepareChild(string childName)
        {
            Transform child = transform.Find(childName);
            if (child == null)
            {
                var childObject = new GameObject(childName);
                childObject.transform.SetParent(transform, false);
                child = childObject.transform;
            }
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = _body.sharedMaterial;
            return renderer;
        }

        private void LateUpdate() => SyncAppearance();

        private void SyncAppearance()
        {
            if (_body == null) return;
            SyncLayer(_trace, 1);
            SyncLayer(_aura, -1);
        }

        private void SyncLayer(SpriteRenderer layer, int sortingOffset)
        {
            if (layer == null) return;
            layer.flipX = _body.flipX;
            layer.flipY = _body.flipY;
            layer.color = _body.color;
            layer.enabled = _body.enabled;
            layer.sortingLayerID = _body.sortingLayerID;
            layer.sortingOrder = _body.sortingOrder + sortingOffset;
        }

        public void Clear()
        {
            if (_trace != null) _trace.sprite = null;
            if (_aura != null) _aura.sprite = null;
        }

        private void OnDisable() => Clear();
    }
}

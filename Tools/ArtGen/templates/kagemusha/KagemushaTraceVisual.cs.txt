using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>Cosmetic child renderer driven by the body's authored clip curves.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class KagemushaTraceVisual : MonoBehaviour
    {
        private SpriteRenderer _body;
        private SpriteRenderer _trace;

        private void Awake() => PrepareTrace();

        [ContextMenu("Prepare Slash Trace")]
        private void PrepareTrace()
        {
            _body = GetComponent<SpriteRenderer>();
            Transform child = transform.Find("SlashTrace");
            if (child == null)
            {
                var childObject = new GameObject("SlashTrace");
                childObject.transform.SetParent(transform, false);
                child = childObject.transform;
            }

            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            _trace = child.GetComponent<SpriteRenderer>();
            if (_trace == null) _trace = child.gameObject.AddComponent<SpriteRenderer>();
            _trace.sharedMaterial = _body.sharedMaterial;
            SyncAppearance();
            // Child now exists before binding the authored SlashTrace sprite curve.
            if (Application.isPlaying) GetComponent<Animator>().Rebind();
            Clear();
        }

        private void LateUpdate() => SyncAppearance();

        private void SyncAppearance()
        {
            if (_body == null || _trace == null) return;
            _trace.flipX = _body.flipX;
            _trace.flipY = _body.flipY;
            _trace.color = _body.color;
            _trace.enabled = _body.enabled;
            _trace.sortingLayerID = _body.sortingLayerID;
            _trace.sortingOrder = _body.sortingOrder + 1;
        }

        public void Clear()
        {
            if (_trace != null) _trace.sprite = null;
        }

        private void OnDisable() => Clear();
    }
}

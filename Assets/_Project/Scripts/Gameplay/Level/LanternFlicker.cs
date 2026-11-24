using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Ánh lửa đèn lồng chōchin / đèn đá tōrō (Phase 5.3): làm <see cref="Light2D"/> chập chờn nhẹ quanh cường độ
    /// và bán kính gốc bằng Perlin noise. Mỗi đèn lệch pha theo vị trí nên cả dãy đèn không nháy đồng loạt.
    /// Gắn cùng GameObject với Light2D (StageLayoutBuilder tự gắn cho mọi đèn trong layout).
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class LanternFlicker : MonoBehaviour
    {
        // 2. Serialized fields
        [Tooltip("Biên độ dao động cường độ, tính theo tỉ lệ cường độ gốc (0.15 = ±15%).")]
        [SerializeField, Range(0f, 1f)] private float _intensityVariation = 0.15f;

        [Tooltip("Biên độ dao động bán kính ngoài, tỉ lệ bán kính gốc.")]
        [SerializeField, Range(0f, 0.5f)] private float _radiusVariation = 0.05f;

        [Tooltip("Tốc độ chập chờn (chu kỳ noise / giây).")]
        [SerializeField, Min(0f)] private float _speed = 2.5f;

        // 3. Private fields
        private Light2D _light;
        private float _baseIntensity;
        private float _baseOuterRadius;
        private float _seed;

        // 6. Unity lifecycle
        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _baseIntensity = _light.intensity;
            _baseOuterRadius = _light.pointLightOuterRadius;
            Vector3 position = transform.position;
            _seed = position.x * 0.37f + position.y * 0.11f;
        }

        private void OnDisable()
        {
            if (_light != null)
            {
                _light.intensity = _baseIntensity;
                _light.pointLightOuterRadius = _baseOuterRadius;
            }
        }

        private void Update()
        {
            // Noise [0, 1] → [-1, 1]; lửa ngọn nến không tắt hẳn nên chỉ dao động quanh giá trị gốc.
            float noise = Mathf.PerlinNoise(_seed, Time.time * _speed) * 2f - 1f;
            _light.intensity = _baseIntensity * (1f + noise * _intensityVariation);
            if (_light.lightType == Light2D.LightType.Point)
            {
                _light.pointLightOuterRadius = _baseOuterRadius * (1f + noise * _radiusVariation);
            }
        }
    }
}

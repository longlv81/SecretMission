using System.Collections.Generic;
using UnityEngine;

namespace SecretMission.Core.Audio
{
    /// <summary>
    /// Bảng "scene → nhạc nền + ambience" cho <see cref="AmbiencePlayer"/>.
    /// Asset duy nhất nằm ở <c>Data/Audio/Resources/SceneAmbienceCatalog.asset</c> để player tự nạp
    /// (kể cả khi bấm Play thẳng từ một Stage). Thêm màn mới = thêm một dòng ở đây, không sửa scene.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Audio/Scene Ambience Catalog", fileName = "SceneAmbienceCatalog")]
    public sealed class SceneAmbienceCatalogSO : ScriptableObject
    {
        // 2. Serialized fields
        [SerializeField] private List<SceneAmbience> _scenes = new List<SceneAmbience>();

        [Tooltip("Thời gian (giây, thời gian thật) chuyển dần sang track của scene mới.")]
        [SerializeField, Min(0f)] private float _crossfadeTime = 1.5f;

        // 4. Properties
        public IReadOnlyList<SceneAmbience> Scenes => _scenes;

        public float CrossfadeTime => _crossfadeTime;

        // 7. Public methods

        /// <summary>Tìm track của scene; scene không có trong bảng → false (player tắt dần âm nền).</summary>
        public bool TryGet(string sceneName, out SceneAmbience ambience)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                for (int i = 0; i < _scenes.Count; i++)
                {
                    if (_scenes[i].SceneName == sceneName)
                    {
                        ambience = _scenes[i];
                        return true;
                    }
                }
            }
            ambience = default;
            return false;
        }
    }
}

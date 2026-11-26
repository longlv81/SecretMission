using NUnit.Framework;
using SecretMission.Core.Audio;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// Bảng âm nền viết tay phải load được (đúng GUID script) và mỗi scene chơi được đều có nhạc + ambience
    /// (đúng GUID clip .ogg do <c>Tools/AudioGen/edo_ambience.py</c> sinh).
    /// </summary>
    public sealed class SceneAmbienceCatalogTests
    {
        private const string CatalogPath = "Assets/_Project/Data/Audio/Resources/SceneAmbienceCatalog.asset";

        [Test]
        public void Catalog_LoadsFromResources()
        {
            Assert.IsNotNull(Resources.Load<SceneAmbienceCatalogSO>(AmbiencePlayer.CatalogResourcePath),
                "AmbiencePlayer không tìm thấy bảng âm nền trong Resources.");
        }

        [TestCase("MainMenu")]
        [TestCase("Stage_01_CastleGate")]
        [TestCase("Stage_02_BambooForest")]
        [TestCase("Stage_03_KagemushaCourtyard")]
        public void Scene_HasMusicAndAmbience(string sceneName)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SceneAmbienceCatalogSO>(CatalogPath);
            Assert.IsNotNull(catalog, $"{CatalogPath} không load được — kiểm tra m_Script GUID.");

            Assert.IsTrue(catalog.TryGet(sceneName, out SceneAmbience entry), $"Thiếu dòng cho scene {sceneName}.");
            Assert.IsNotNull(entry.Music, $"{sceneName}: clip nhạc null — kiểm tra GUID .ogg.meta.");
            Assert.IsNotNull(entry.Ambience, $"{sceneName}: clip ambience null — kiểm tra GUID .ogg.meta.");
            Assert.Greater(entry.MusicVolume, 0f);
            Assert.Greater(entry.AmbienceVolume, 0f);
        }

        [Test]
        public void UnknownScene_IsNotFound()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SceneAmbienceCatalogSO>(CatalogPath);

            Assert.IsFalse(catalog.TryGet("Bootstrap", out _));
            Assert.IsFalse(catalog.TryGet(null, out _));
        }
    }
}

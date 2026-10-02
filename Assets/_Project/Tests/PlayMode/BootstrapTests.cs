using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SecretMission.Tests.PlayMode
{
    /// <summary>Definition of Done Phase 0: Bootstrap → load scene trống thành công.</summary>
    public sealed class BootstrapTests
    {
        private const string BootstrapScene = "Bootstrap";
        private const string FirstScene = "MainMenu";
        private const float TimeoutSeconds = 10f;

        [Test]
        public void Bootstrap_IsBuildIndexZero()
        {
            Assert.AreEqual(BootstrapScene, System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(0)));
        }

        [UnityTest]
        public IEnumerator Bootstrap_LoadsFirstScene()
        {
            yield return SceneManager.LoadSceneAsync(BootstrapScene, LoadSceneMode.Single);

            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (SceneManager.GetActiveScene().name != FirstScene && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.AreEqual(FirstScene, SceneManager.GetActiveScene().name);
        }
    }
}

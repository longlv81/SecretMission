using System.Collections;
using NUnit.Framework;
using SecretMission.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecretMission.Tests.PlayMode
{
    public sealed class SingletonTests
    {
        private sealed class TestManager : Singleton<TestManager>
        {
        }

        [TearDown]
        public void TearDown()
        {
            foreach (TestManager manager in Object.FindObjectsByType<TestManager>())
            {
                Object.Destroy(manager.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator FirstInstance_BecomesInstance_AndSurvivesSceneChange()
        {
            var first = new GameObject("Manager").AddComponent<TestManager>();
            yield return null;

            Assert.AreSame(first, TestManager.Instance);
            Assert.AreEqual("DontDestroyOnLoad", first.gameObject.scene.name);
        }

        [UnityTest]
        public IEnumerator Duplicate_IsDestroyed_OriginalKept()
        {
            var first = new GameObject("Manager_A").AddComponent<TestManager>();
            var duplicate = new GameObject("Manager_B").AddComponent<TestManager>();
            yield return null;

            Assert.AreSame(first, TestManager.Instance);
            Assert.IsTrue(duplicate == null, "Bản trùng phải bị Destroy.");
        }

        [UnityTest]
        public IEnumerator DestroyingInstance_ClearsInstance()
        {
            var manager = new GameObject("Manager").AddComponent<TestManager>();
            yield return null;

            Object.Destroy(manager.gameObject);
            yield return null;

            Assert.IsFalse(TestManager.HasInstance);
        }
    }
}

using NUnit.Framework;
using UnityEngine;

namespace GroveGames.Networking.Unity.Editor.Tests
{
    public sealed class UnityNetworkingSettingsTests
    {
        [Test]
        public void CreateInstance_Defaults_AreUsable()
        {
            var settings = ScriptableObject.CreateInstance<UnityNetworkingSettings>();

            Assert.AreEqual("", settings.HttpBaseAddress);
            Assert.AreEqual(10f, settings.HttpTimeoutSeconds);
            Assert.AreEqual(3, settings.HttpMaxAttempts);
            Assert.AreEqual(1f, settings.HttpRetryDelaySeconds);

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void GetOrCreate_CalledTwice_ReturnsTheSameInstance()
        {
            Assert.AreSame(UnityNetworkingSettings.GetOrCreate(), UnityNetworkingSettings.GetOrCreate());
        }
    }
}

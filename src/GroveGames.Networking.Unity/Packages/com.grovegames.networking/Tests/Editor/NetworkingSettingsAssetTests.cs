using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace GroveGames.Networking.Unity.Editor.Tests
{
    public sealed class NetworkingSettingsAssetTests
    {
        private BuildProfile _profile = null!;

        [SetUp]
        public void SetUp()
        {
            _profile = BuildProfile.CreateBuildProfile(BuildProfile.GetInstalledPlatformModules()[0].platformGuid, "NetworkingSettingsAssetTests", null);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(_profile));
            NetworkingSettingsAsset.GetOrCreate();
        }

        [Test]
        public void GetOverride_NewProfile_ReturnsNull()
        {
            Assert.IsTrue(NetworkingSettingsAsset.GetOverride(_profile) == null);
        }

        [Test]
        public void AddOverride_Profile_StoresACopyOfTheSettingsInTheProfile()
        {
            var settings = NetworkingSettingsAsset.GetOrCreate();

            var profileSettings = NetworkingSettingsAsset.AddOverride(_profile);

            Assert.AreNotSame(settings, profileSettings);
            Assert.AreSame(profileSettings, NetworkingSettingsAsset.GetOverride(_profile));
            Assert.AreEqual(settings.HttpBaseAddress, profileSettings.HttpBaseAddress);
            Assert.AreEqual(settings.HttpTimeoutSeconds, profileSettings.HttpTimeoutSeconds);
            Assert.AreEqual(AssetDatabase.GetAssetPath(_profile), AssetDatabase.GetAssetPath(profileSettings));
        }

        [Test]
        public void RemoveOverride_ProfileWithOverride_LeavesNone()
        {
            NetworkingSettingsAsset.AddOverride(_profile);

            NetworkingSettingsAsset.RemoveOverride(_profile);

            Assert.IsTrue(NetworkingSettingsAsset.GetOverride(_profile) == null);
        }

        [Test]
        public void Preload_Override_ReplacesTheSettingsUntilGetOrCreate()
        {
            var settings = NetworkingSettingsAsset.GetOrCreate();
            var profileSettings = NetworkingSettingsAsset.AddOverride(_profile);

            NetworkingSettingsAsset.Preload(profileSettings);
            var duringBuild = FindPreloaded();
            NetworkingSettingsAsset.GetOrCreate();
            var afterBuild = FindPreloaded();

            Assert.AreSame(profileSettings, duringBuild);
            Assert.AreSame(settings, afterBuild);
        }

        private static UnityNetworkingSettings? FindPreloaded()
        {
            UnityNetworkingSettings? found = null;
            var count = 0;

            foreach (var asset in PlayerSettings.GetPreloadedAssets())
            {
                if (asset is UnityNetworkingSettings settings)
                {
                    found = settings;
                    count++;
                }
            }

            Assert.AreEqual(1, count);
            return found;
        }
    }
}

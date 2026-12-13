using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace GroveGames.Networking.Unity.Editor.Tests
{
    public sealed class NetworkingSettingsProviderTests
    {
        private const string ProfileName = "NetworkingSettingsProviderTests";

        private BuildProfile _profile = null!;

        [SetUp]
        public void SetUp()
        {
            _profile = BuildProfile.CreateBuildProfile(BuildProfile.GetInstalledPlatformModules()[0].platformGuid, ProfileName, null);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(_profile));
        }

        [Test]
        public void Activate_ProfileWithoutOverride_OffersToAddOne()
        {
            var root = Activate();

            var foldout = FindProfile(root);

            Assert.AreEqual("Add Override", foldout.Q<Button>().text);
            Assert.AreEqual(0, foldout.Query<PropertyField>().ToList().Count);
        }

        [Test]
        public void Activate_ProfileWithOverride_ShowsItsFieldsAndOffersToRemoveIt()
        {
            NetworkingSettingsAsset.AddOverride(_profile);

            var root = Activate();

            var foldout = FindProfile(root);
            Assert.AreEqual("Remove Override", foldout.Q<Button>().text);
            Assert.AreEqual(4, foldout.Query<PropertyField>().ToList().Count);
        }

        private static VisualElement Activate()
        {
            var root = new VisualElement();
            NetworkingSettingsProvider.CreateProvider().activateHandler("", root);
            return root;
        }

        private static Foldout FindProfile(VisualElement root)
        {
            foreach (var foldout in root.Query<Foldout>().ToList())
            {
                if (foldout.text.StartsWith(ProfileName, System.StringComparison.Ordinal))
                {
                    return foldout;
                }
            }

            Assert.Fail("The profile has no row.");
            return null!;
        }
    }
}

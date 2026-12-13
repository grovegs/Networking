using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;

namespace GroveGames.Networking.Unity.Editor
{
    internal sealed class NetworkingSettingsBuildProcessor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            NetworkingSettingsAsset.GetOrCreate();
            var profileSettings = BuildProfile.GetActiveComponent<UnityNetworkingSettings>();

            if (profileSettings != null)
            {
                NetworkingSettingsAsset.Preload(profileSettings);
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            NetworkingSettingsAsset.GetOrCreate();
        }
    }
}

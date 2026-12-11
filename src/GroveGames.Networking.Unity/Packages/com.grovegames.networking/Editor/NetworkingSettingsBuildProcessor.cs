using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace GroveGames.Networking.Unity.Editor
{
    internal sealed class NetworkingSettingsBuildProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            NetworkingSettingsAsset.GetOrCreate();
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace GroveGames.Networking.Unity.Editor
{
    internal static class NetworkingSettingsAsset
    {
        public const string AssetPath = "Assets/Settings/GroveGames/NetworkingSettings.asset";

        public static UnityNetworkingSettings GetOrCreate()
        {
            if (!EditorBuildSettings.TryGetConfigObject(UnityNetworkingSettings.ConfigName, out UnityNetworkingSettings settings) || settings == null)
            {
                settings = LoadOrCreate();
                EditorBuildSettings.AddConfigObject(UnityNetworkingSettings.ConfigName, settings, true);
            }

            Preload(settings);
            return settings;
        }

        private static UnityNetworkingSettings LoadOrCreate()
        {
            CreateFolder();

            var settings = AssetDatabase.LoadAssetAtPath<UnityNetworkingSettings>(AssetPath);

            if (settings != null)
            {
                return settings;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UnityNetworkingSettings>(), AssetPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<UnityNetworkingSettings>(AssetPath);
        }

        public static UnityNetworkingSettings? GetOverride(BuildProfile profile)
        {
            return profile.GetComponent<UnityNetworkingSettings>();
        }

        public static UnityNetworkingSettings AddOverride(BuildProfile profile)
        {
            var settings = profile.CreateComponent<UnityNetworkingSettings>();
            EditorUtility.CopySerialized(GetOrCreate(), settings);
            settings.name = nameof(UnityNetworkingSettings);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return settings;
        }

        public static void RemoveOverride(BuildProfile profile)
        {
            profile.RemoveComponent<UnityNetworkingSettings>();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        public static void Preload(UnityNetworkingSettings settings)
        {
            var preloaded = PlayerSettings.GetPreloadedAssets();
            var assets = new List<Object>(preloaded.Length + 1);
            var isPreloaded = false;

            for (var i = 0; i < preloaded.Length; i++)
            {
                var asset = preloaded[i];

                if (asset is UnityNetworkingSettings && asset != settings)
                {
                    continue;
                }

                isPreloaded |= asset == settings;
                assets.Add(asset);
            }

            if (!isPreloaded)
            {
                assets.Add(settings);
            }

            if (isPreloaded && assets.Count == preloaded.Length)
            {
                return;
            }

            PlayerSettings.SetPreloadedAssets(assets.ToArray());
        }

        private static void CreateFolder()
        {
            var current = "Assets";

            foreach (var part in AssetPath.Substring("Assets/".Length).Split('/'))
            {
                if (part.EndsWith(".asset", System.StringComparison.Ordinal))
                {
                    return;
                }

                var next = current + "/" + part;

                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, part);
                }

                current = next;
            }
        }
    }
}

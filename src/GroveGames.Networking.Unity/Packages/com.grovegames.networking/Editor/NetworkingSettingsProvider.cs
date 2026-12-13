using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace GroveGames.Networking.Unity.Editor
{
    internal static class NetworkingSettingsProvider
    {
        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new SettingsProvider("Project/GroveGames/Networking", SettingsScope.Project)
            {
                label = "Networking",
                activateHandler = (searchContext, rootElement) =>
                {
                    var settings = NetworkingSettingsAsset.GetOrCreate();

                    var container = new VisualElement
                    {
                        style =
                        {
                            paddingLeft = 10,
                            paddingRight = 10,
                            paddingTop = 10,
                            paddingBottom = 10
                        }
                    };

                    container.Add(CreateHeading("Networking Settings", 19));

                    var assetField = new ObjectField("Settings Asset")
                    {
                        objectType = typeof(UnityNetworkingSettings),
                        value = settings,
                        style = { marginBottom = 10 }
                    };
                    assetField.SetEnabled(false);
                    container.Add(assetField);

                    container.Add(CreateFields(settings));
                    container.Add(new HelpBox("A path is added to HTTP Base Address as it is, so the address has no trailing slash and a path starts with one.", HelpBoxMessageType.Info));
                    container.Add(new HelpBox("GET and PUT are sent again after a network failure or a 502, 503 or 504 answer, up to HTTP Max Attempts in total. POST is sent once.", HelpBoxMessageType.Info));

                    var heading = CreateHeading("Build Profile Overrides", 14);
                    heading.style.marginTop = 16;
                    container.Add(heading);
                    container.Add(new HelpBox("A build made with a profile uses that profile's override in place of the settings above. The editor uses the active profile's override.", HelpBoxMessageType.Info));

                    var overrides = new VisualElement();
                    container.Add(overrides);
                    RefreshOverrides(overrides);

                    rootElement.Add(container);
                },
                keywords = new HashSet<string>(new[] { "Networking", "HTTP", "Address", "Timeout", "Retry", "Build Profile", "Override", "Grove Games" })
            };
        }

        private static Label CreateHeading(string text, int fontSize)
        {
            return new Label(text)
            {
                style =
                {
                    fontSize = fontSize,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    marginBottom = 10
                }
            };
        }

        private static VisualElement CreateFields(UnityNetworkingSettings settings)
        {
            var serializedObject = new SerializedObject(settings);
            var fields = new VisualElement();
            fields.Add(new PropertyField(serializedObject.FindProperty("_httpBaseAddress"), "HTTP Base Address"));
            fields.Add(new PropertyField(serializedObject.FindProperty("_httpTimeoutSeconds"), "HTTP Timeout Seconds"));
            fields.Add(new PropertyField(serializedObject.FindProperty("_httpMaxAttempts"), "HTTP Max Attempts"));
            fields.Add(new PropertyField(serializedObject.FindProperty("_httpRetryDelaySeconds"), "HTTP Retry Delay Seconds"));
            fields.Bind(serializedObject);
            return fields;
        }

        private static void RefreshOverrides(VisualElement overrides)
        {
            overrides.Clear();
            var guids = AssetDatabase.FindAssets("t:" + nameof(BuildProfile));

            if (guids.Length == 0)
            {
                overrides.Add(new HelpBox("This project has no build profiles.", HelpBoxMessageType.None));
                return;
            }

            var active = BuildProfile.GetActiveBuildProfile();

            foreach (var guid in guids)
            {
                var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(AssetDatabase.GUIDToAssetPath(guid));

                if (profile == null)
                {
                    continue;
                }

                var foldout = new Foldout
                {
                    text = profile == active ? profile.name + " (active)" : profile.name,
                    value = true,
                    style = { marginBottom = 6 }
                };
                var profileSettings = NetworkingSettingsAsset.GetOverride(profile);

                if (profileSettings == null)
                {
                    foldout.Add(new Button(() =>
                    {
                        NetworkingSettingsAsset.AddOverride(profile);
                        RefreshOverrides(overrides);
                    })
                    {
                        text = "Add Override",
                        style = { alignSelf = Align.FlexStart }
                    });
                }
                else
                {
                    foldout.Add(CreateFields(profileSettings));
                    foldout.Add(new Button(() =>
                    {
                        NetworkingSettingsAsset.RemoveOverride(profile);
                        RefreshOverrides(overrides);
                    })
                    {
                        text = "Remove Override",
                        style = { alignSelf = Align.FlexStart }
                    });
                }

                overrides.Add(foldout);
            }
        }
    }
}

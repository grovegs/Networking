using System.Collections.Generic;
using UnityEditor;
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
                    var serializedObject = new SerializedObject(settings);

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

                    container.Add(new Label("Networking Settings")
                    {
                        style =
                        {
                            fontSize = 19,
                            unityFontStyleAndWeight = FontStyle.Bold,
                            marginBottom = 10
                        }
                    });

                    var assetField = new ObjectField("Settings Asset")
                    {
                        objectType = typeof(UnityNetworkingSettings),
                        value = settings,
                        style = { marginBottom = 10 }
                    };
                    assetField.SetEnabled(false);
                    container.Add(assetField);

                    container.Add(new PropertyField(serializedObject.FindProperty("_httpBaseAddress"), "HTTP Base Address"));
                    container.Add(new PropertyField(serializedObject.FindProperty("_httpTimeoutSeconds"), "HTTP Timeout Seconds"));
                    container.Add(new PropertyField(serializedObject.FindProperty("_httpMaxAttempts"), "HTTP Max Attempts"));
                    container.Add(new PropertyField(serializedObject.FindProperty("_httpRetryDelaySeconds"), "HTTP Retry Delay Seconds"));
                    container.Add(new HelpBox("A path is added to HTTP Base Address as it is, so the address has no trailing slash and a path starts with one.", HelpBoxMessageType.Info));
                    container.Add(new HelpBox("GET and PUT are sent again after a network failure or a 502, 503 or 504 answer, up to HTTP Max Attempts in total. POST is sent once.", HelpBoxMessageType.Info));

                    rootElement.Add(container);
                    rootElement.Bind(serializedObject);
                },
                keywords = new HashSet<string>(new[] { "Networking", "HTTP", "Address", "Timeout", "Retry", "Grove Games" })
            };
        }
    }
}

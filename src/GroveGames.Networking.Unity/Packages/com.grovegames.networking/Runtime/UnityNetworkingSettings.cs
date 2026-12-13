using UnityEngine;

namespace GroveGames.Networking.Unity
{
    public sealed class UnityNetworkingSettings : ScriptableObject, INetworkingSettings
    {
        public const string ConfigName = "com.grovegames.networking.settings";

        private static UnityNetworkingSettings? s_instance;

        [SerializeField] private string _httpBaseAddress = "";
        [SerializeField, Min(1f)] private float _httpTimeoutSeconds = 10f;
        [SerializeField, Min(1)] private int _httpMaxAttempts = 3;
        [SerializeField, Min(0f)] private float _httpRetryDelaySeconds = 1f;

        public string HttpBaseAddress => _httpBaseAddress;
        public float HttpTimeoutSeconds => _httpTimeoutSeconds;
        public int HttpMaxAttempts => _httpMaxAttempts;
        public float HttpRetryDelaySeconds => _httpRetryDelaySeconds;

        public static UnityNetworkingSettings GetOrCreate()
        {
#if UNITY_EDITOR
            var profileSettings = UnityEditor.Build.Profile.BuildProfile.GetActiveComponent<UnityNetworkingSettings>();

            if (profileSettings != null)
            {
                return profileSettings;
            }

            if (UnityEditor.EditorBuildSettings.TryGetConfigObject(ConfigName, out UnityNetworkingSettings settings) && settings != null)
            {
                return settings;
            }
#else
            if (s_instance == null)
            {
                var preloaded = Resources.FindObjectsOfTypeAll<UnityNetworkingSettings>();
                s_instance = preloaded.Length > 0 ? preloaded[0] : null;
            }
#endif
            if (s_instance == null)
            {
                s_instance = CreateInstance<UnityNetworkingSettings>();
                s_instance.hideFlags = HideFlags.DontSave;
            }

            return s_instance;
        }

        private void OnValidate()
        {
            _httpBaseAddress = _httpBaseAddress.Trim().TrimEnd('/');
            _httpTimeoutSeconds = Mathf.Max(1f, _httpTimeoutSeconds);
            _httpMaxAttempts = Mathf.Max(1, _httpMaxAttempts);
            _httpRetryDelaySeconds = Mathf.Max(0f, _httpRetryDelaySeconds);
        }
    }
}

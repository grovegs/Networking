namespace GroveGames.Networking;

public sealed class NetworkingSettings : INetworkingSettings
{
    private readonly string _httpBaseAddress;
    private readonly float _httpTimeoutSeconds;
    private readonly int _httpMaxAttempts;
    private readonly float _httpRetryDelaySeconds;

    public string HttpBaseAddress => _httpBaseAddress;
    public float HttpTimeoutSeconds => _httpTimeoutSeconds;
    public int HttpMaxAttempts => _httpMaxAttempts;
    public float HttpRetryDelaySeconds => _httpRetryDelaySeconds;

    public NetworkingSettings(string httpBaseAddress, float httpTimeoutSeconds, int httpMaxAttempts, float httpRetryDelaySeconds)
    {
        ArgumentException.ThrowIfNullOrEmpty(httpBaseAddress);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(httpTimeoutSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(httpMaxAttempts);
        ArgumentOutOfRangeException.ThrowIfNegative(httpRetryDelaySeconds);

        _httpBaseAddress = httpBaseAddress;
        _httpTimeoutSeconds = httpTimeoutSeconds;
        _httpMaxAttempts = httpMaxAttempts;
        _httpRetryDelaySeconds = httpRetryDelaySeconds;
    }
}

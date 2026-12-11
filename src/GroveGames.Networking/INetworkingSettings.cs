namespace GroveGames.Networking;

public interface INetworkingSettings
{
    public string HttpBaseAddress { get; }
    public float HttpTimeoutSeconds { get; }
    public int HttpMaxAttempts { get; }
    public float HttpRetryDelaySeconds { get; }
}

namespace GroveGames.Networking;

public readonly struct HttpTransportRequest
{
    private readonly HttpVerb _verb;
    private readonly string _url;
    private readonly ReadOnlyMemory<byte> _body;
    private readonly string _mediaType;
    private readonly string? _accessToken;
    private readonly float _timeoutSeconds;

    public HttpVerb Verb => _verb;
    public string Url => _url;
    public ReadOnlyMemory<byte> Body => _body;
    public string MediaType => _mediaType;
    public string? AccessToken => _accessToken;
    public float TimeoutSeconds => _timeoutSeconds;

    public HttpTransportRequest(HttpVerb verb, string url, ReadOnlyMemory<byte> body, string mediaType, string? accessToken, float timeoutSeconds)
    {
        _verb = verb;
        _url = url;
        _body = body;
        _mediaType = mediaType;
        _accessToken = accessToken;
        _timeoutSeconds = timeoutSeconds;
    }
}

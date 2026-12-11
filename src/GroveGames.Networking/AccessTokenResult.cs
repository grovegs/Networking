namespace GroveGames.Networking;

public readonly struct AccessTokenResult
{
    private readonly string? _token;
    private readonly HttpError _error;

    public string? Token => _token;
    public HttpError Error => _error;

    public AccessTokenResult(string? token, HttpError error)
    {
        _token = token;
        _error = error;
    }
}

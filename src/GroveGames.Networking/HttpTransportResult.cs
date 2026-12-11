namespace GroveGames.Networking;

public readonly struct HttpTransportResult
{
    private readonly HttpError _error;
    private readonly int _status;

    public HttpError Error => _error;
    public int Status => _status;

    public HttpTransportResult(HttpError error, int status)
    {
        _error = error;
        _status = status;
    }
}

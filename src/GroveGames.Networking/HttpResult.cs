namespace GroveGames.Networking;

public readonly struct HttpResult<T>
{
    private readonly T? _value;
    private readonly HttpError _error;
    private readonly int _status;

    public T? Value => _value;
    public HttpError Error => _error;
    public int Status => _status;

    public HttpResult(T? value, HttpError error, int status)
    {
        _value = value;
        _error = error;
        _status = status;
    }
}

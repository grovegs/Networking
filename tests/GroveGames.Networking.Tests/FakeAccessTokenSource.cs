namespace GroveGames.Networking.Tests;

internal sealed class FakeAccessTokenSource : IAccessTokenSource
{
    private readonly List<string> _refusedTokens;
    private readonly HttpError _tokenError;
    private readonly HttpError _renewalError;
    private string? _token;
    private string? _renewedToken;
    private int _tokenCalls;

    public IReadOnlyList<string> RefusedTokens => _refusedTokens;
    public int TokenCalls => _tokenCalls;

    public FakeAccessTokenSource(string? token, string? renewedToken) : this(token, renewedToken, HttpError.None, HttpError.None)
    {
    }

    public FakeAccessTokenSource(string? token, string? renewedToken, HttpError tokenError, HttpError renewalError)
    {
        _refusedTokens = new List<string>();
        _tokenError = tokenError;
        _renewalError = renewalError;
        _token = token;
        _renewedToken = renewedToken;
        _tokenCalls = 0;
    }

    public ValueTask<AccessTokenResult> GetTokenAsync(CancellationToken cancellationToken)
    {
        _tokenCalls++;
        return new ValueTask<AccessTokenResult>(new AccessTokenResult(_tokenError == HttpError.None ? _token : null, _tokenError));
    }

    public ValueTask<AccessTokenResult> RenewAsync(string refusedToken, CancellationToken cancellationToken)
    {
        _refusedTokens.Add(refusedToken);

        if (_renewalError != HttpError.None || _renewedToken == null)
        {
            return new ValueTask<AccessTokenResult>(new AccessTokenResult(null, _renewalError));
        }

        _token = _renewedToken;
        _renewedToken = null;
        return new ValueTask<AccessTokenResult>(new AccessTokenResult(_token, HttpError.None));
    }
}

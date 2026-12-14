namespace GroveGames.Networking.Tests;

internal sealed class FakeAccessTokenSource : IAccessTokenSource
{
    private readonly List<string> _refusedTokens;
    private readonly HttpError _tokenError;
    private readonly HttpError _refreshError;
    private string? _token;
    private string? _refreshedToken;
    private int _tokenCalls;

    public IReadOnlyList<string> RefusedTokens => _refusedTokens;
    public int TokenCalls => _tokenCalls;

    public FakeAccessTokenSource(string? token, string? refreshedToken) : this(token, refreshedToken, HttpError.None, HttpError.None)
    {
    }

    public FakeAccessTokenSource(string? token, string? refreshedToken, HttpError tokenError, HttpError refreshError)
    {
        _refusedTokens = new List<string>();
        _tokenError = tokenError;
        _refreshError = refreshError;
        _token = token;
        _refreshedToken = refreshedToken;
        _tokenCalls = 0;
    }

    public ValueTask<AccessTokenResult> GetTokenAsync(CancellationToken cancellationToken)
    {
        _tokenCalls++;
        return new ValueTask<AccessTokenResult>(new AccessTokenResult(_tokenError == HttpError.None ? _token : null, _tokenError));
    }

    public ValueTask<AccessTokenResult> ReplaceTokenAsync(string refusedToken, CancellationToken cancellationToken)
    {
        _refusedTokens.Add(refusedToken);

        if (_refreshError != HttpError.None || _refreshedToken == null)
        {
            return new ValueTask<AccessTokenResult>(new AccessTokenResult(null, _refreshError));
        }

        _token = _refreshedToken;
        _refreshedToken = null;
        return new ValueTask<AccessTokenResult>(new AccessTokenResult(_token, HttpError.None));
    }
}

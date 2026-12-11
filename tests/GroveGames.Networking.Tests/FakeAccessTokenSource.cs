namespace GroveGames.Networking.Tests;

internal sealed class FakeAccessTokenSource : IAccessTokenSource
{
    private readonly List<string> _refusedTokens;
    private string? _token;
    private string? _renewedToken;

    public IReadOnlyList<string> RefusedTokens => _refusedTokens;

    public FakeAccessTokenSource(string? token, string? renewedToken)
    {
        _refusedTokens = new List<string>();
        _token = token;
        _renewedToken = renewedToken;
    }

    public ValueTask<string?> GetTokenAsync(CancellationToken cancellationToken)
    {
        return new ValueTask<string?>(_token);
    }

    public ValueTask<bool> RenewAsync(string refusedToken, CancellationToken cancellationToken)
    {
        _refusedTokens.Add(refusedToken);

        if (_renewedToken == null)
        {
            return new ValueTask<bool>(false);
        }

        _token = _renewedToken;
        _renewedToken = null;
        return new ValueTask<bool>(true);
    }
}

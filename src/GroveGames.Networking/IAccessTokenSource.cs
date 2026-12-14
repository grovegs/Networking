namespace GroveGames.Networking;

public interface IAccessTokenSource
{
    public ValueTask<AccessTokenResult> GetTokenAsync(CancellationToken cancellationToken);
    public ValueTask<AccessTokenResult> ReplaceTokenAsync(string refusedToken, CancellationToken cancellationToken);
}

namespace GroveGames.Networking;

public interface IAccessTokenSource
{
    public ValueTask<AccessTokenResult> GetTokenAsync(CancellationToken cancellationToken);
    public ValueTask<AccessTokenResult> RefreshAsync(string refusedToken, CancellationToken cancellationToken);
}

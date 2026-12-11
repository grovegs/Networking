namespace GroveGames.Networking;

public interface IAccessTokenSource
{
    public ValueTask<AccessTokenResult> GetTokenAsync(CancellationToken cancellationToken);
    public ValueTask<AccessTokenResult> RenewAsync(string refusedToken, CancellationToken cancellationToken);
}

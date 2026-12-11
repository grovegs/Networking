namespace GroveGames.Networking;

public interface IAccessTokenSource
{
    public ValueTask<string?> GetTokenAsync(CancellationToken cancellationToken);
    public ValueTask<bool> RenewAsync(string refusedToken, CancellationToken cancellationToken);
}

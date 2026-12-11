namespace GroveGames.Networking;

public interface IHttpClient
{
    public ValueTask<HttpResult<TResponse>> GetAsync<TResponse>(string path, CancellationToken cancellationToken);
    public ValueTask<HttpResult<TResponse>> PostAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken);
    public ValueTask<HttpResult<TResponse>> PutAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken);
}

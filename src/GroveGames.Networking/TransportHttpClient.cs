using GroveGames.Serialization;

namespace GroveGames.Networking;

public sealed class HttpClient : IHttpClient
{
    private const int Unauthorized = 401;
    private const int BadGateway = 502;
    private const int GatewayTimeout = 504;

    private readonly IHttpTransport _transport;
    private readonly ISerializer _serializer;
    private readonly string _mediaType;
    private readonly INetworkingSettings _settings;
    private readonly IAccessTokenSource? _accessTokenSource;

    public HttpClient(IHttpTransport transport, ISerializer serializer, string mediaType, INetworkingSettings settings, IAccessTokenSource? accessTokenSource)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentException.ThrowIfNullOrEmpty(mediaType);
        ArgumentNullException.ThrowIfNull(settings);

        _transport = transport;
        _serializer = serializer;
        _mediaType = mediaType;
        _settings = settings;
        _accessTokenSource = accessTokenSource;
    }

    public ValueTask<HttpResult<TResponse>> GetAsync<TResponse>(string path, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);

        return SendAsync<TResponse>(HttpVerb.Get, path, null, cancellationToken);
    }

    public ValueTask<HttpResult<TResponse>> PostAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);

        var body = new PooledBufferWriter();
        _serializer.Serialize(request, body);
        return SendAsync<TResponse>(HttpVerb.Post, path, body, cancellationToken);
    }

    public ValueTask<HttpResult<TResponse>> PutAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);

        var body = new PooledBufferWriter();
        _serializer.Serialize(request, body);
        return SendAsync<TResponse>(HttpVerb.Put, path, body, cancellationToken);
    }

    private async ValueTask<HttpResult<TResponse>> SendAsync<TResponse>(HttpVerb verb, string path, PooledBufferWriter? body, CancellationToken cancellationToken)
    {
        var response = new PooledBufferWriter();
        var result = await SendAsync<TResponse>(verb, _settings.HttpBaseAddress + path, body, response, cancellationToken);
        response.Release();
        body?.Release();
        return result;
    }

    private async ValueTask<HttpResult<TResponse>> SendAsync<TResponse>(HttpVerb verb, string url, PooledBufferWriter? body, PooledBufferWriter response, CancellationToken cancellationToken)
    {
        var isRepeatable = verb != HttpVerb.Post;
        var attempt = 1;
        var isRenewed = false;

        while (true)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return new HttpResult<TResponse>(default, HttpError.Cancelled, 0);
            }

            var accessToken = _accessTokenSource == null ? null : await _accessTokenSource.GetTokenAsync(cancellationToken);
            var request = new HttpTransportRequest(verb, url, body == null ? ReadOnlyMemory<byte>.Empty : body.WrittenMemory, _mediaType, accessToken, _settings.HttpTimeoutSeconds);
            response.Clear();
            var sent = await _transport.SendAsync(request, response, cancellationToken);

            if (sent.Error == HttpError.Cancelled)
            {
                return new HttpResult<TResponse>(default, HttpError.Cancelled, 0);
            }

            if (sent.Error == HttpError.None && sent.Status == Unauthorized && accessToken != null && !isRenewed)
            {
                isRenewed = true;

                if (await _accessTokenSource!.RenewAsync(accessToken, cancellationToken))
                {
                    continue;
                }
            }

            var isTemporary = sent.Error != HttpError.None || (sent.Status >= BadGateway && sent.Status <= GatewayTimeout);

            if (isTemporary && isRepeatable && attempt < _settings.HttpMaxAttempts)
            {
                attempt++;
                await Task.Delay(TimeSpan.FromSeconds(_settings.HttpRetryDelaySeconds));
                continue;
            }

            if (sent.Error != HttpError.None)
            {
                return new HttpResult<TResponse>(default, sent.Error, 0);
            }

            if (sent.Status < 200 || sent.Status > 299)
            {
                return new HttpResult<TResponse>(default, HttpError.Refused, sent.Status);
            }

            return Read<TResponse>(response.WrittenMemory, sent.Status);
        }
    }

    private HttpResult<TResponse> Read<TResponse>(ReadOnlyMemory<byte> data, int status)
    {
        if (data.IsEmpty)
        {
            return new HttpResult<TResponse>(default, HttpError.InvalidResponse, status);
        }

        try
        {
            return new HttpResult<TResponse>(_serializer.Deserialize<TResponse>(data), HttpError.None, status);
        }
        catch (FormatException)
        {
            return new HttpResult<TResponse>(default, HttpError.InvalidResponse, status);
        }
    }
}

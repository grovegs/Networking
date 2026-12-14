using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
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
    private readonly ConcurrentQueue<PooledBufferWriter> _writers;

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
        _writers = new ConcurrentQueue<PooledBufferWriter>();
    }

    public ValueTask<HttpResult<TResponse>> GetAsync<TResponse>(string path, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);

        return SendAsync<TResponse>(HttpVerb.Get, path, null, cancellationToken);
    }

    public ValueTask<HttpResult<TResponse>> PostAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);

        var body = RentWriter();
        _serializer.Serialize(request, body);
        return SendAsync<TResponse>(HttpVerb.Post, path, body, cancellationToken);
    }

    public ValueTask<HttpResult<TResponse>> PutAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);

        var body = RentWriter();
        _serializer.Serialize(request, body);
        return SendAsync<TResponse>(HttpVerb.Put, path, body, cancellationToken);
    }

#if NET
    [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder<>))]
#endif
    private async ValueTask<HttpResult<TResponse>> SendAsync<TResponse>(HttpVerb verb, string path, PooledBufferWriter? body, CancellationToken cancellationToken)
    {
        var url = _settings.HttpBaseAddress + path;
        var response = RentWriter();
        var isRepeatable = verb != HttpVerb.Post;
        var attempt = 1;
        var isRefreshed = false;
        string? refreshedToken = null;
        HttpResult<TResponse> result;

        while (true)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                result = new HttpResult<TResponse>(default, HttpError.Cancelled, 0);
                break;
            }

            var accessToken = refreshedToken;
            refreshedToken = null;

            if (accessToken == null && _accessTokenSource != null)
            {
                var token = await _accessTokenSource.GetTokenAsync(cancellationToken);

                if (token.Error != HttpError.None)
                {
                    result = new HttpResult<TResponse>(default, token.Error, 0);
                    break;
                }

                accessToken = token.Token;
            }

            var request = new HttpTransportRequest(verb, url, body == null ? ReadOnlyMemory<byte>.Empty : body.WrittenMemory, _mediaType, accessToken, _settings.HttpTimeoutSeconds);
            response.Clear();
            var sent = await _transport.SendAsync(request, response, cancellationToken);

            if (sent.Error == HttpError.Cancelled)
            {
                result = new HttpResult<TResponse>(default, HttpError.Cancelled, 0);
                break;
            }

            if (sent.Error == HttpError.None && sent.Status == Unauthorized && accessToken != null && !isRefreshed)
            {
                isRefreshed = true;
                var refreshed = await _accessTokenSource!.ReplaceTokenAsync(accessToken, cancellationToken);

                if (refreshed.Error == HttpError.None && refreshed.Token != null)
                {
                    refreshedToken = refreshed.Token;
                    continue;
                }

                if (refreshed.Error != HttpError.None && refreshed.Error != HttpError.Refused)
                {
                    result = new HttpResult<TResponse>(default, refreshed.Error, 0);
                    break;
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
                result = new HttpResult<TResponse>(default, sent.Error, 0);
            }
            else if (sent.Status < 200 || sent.Status > 299)
            {
                result = new HttpResult<TResponse>(default, HttpError.Refused, sent.Status);
            }
            else
            {
                result = Read<TResponse>(response.WrittenMemory, sent.Status);
            }

            break;
        }

        ReturnWriter(response);

        if (body != null)
        {
            ReturnWriter(body);
        }

        return result;
    }

    private PooledBufferWriter RentWriter()
    {
        return _writers.TryDequeue(out var writer) ? writer : new PooledBufferWriter();
    }

    private void ReturnWriter(PooledBufferWriter writer)
    {
        writer.Release();
        _writers.Enqueue(writer);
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

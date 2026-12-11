using System.Threading;
using System.Threading.Tasks;
using GroveGames.Serialization;
using UnityEngine;

namespace GroveGames.Networking.Unity
{
    public sealed class UnityHttpClient : IHttpClient
    {
        private readonly HttpClient _client;

        public UnityHttpClient() : this(UnityNetworkingSettings.GetOrCreate(), null)
        {
        }

        public UnityHttpClient(INetworkingSettings settings) : this(settings, null)
        {
        }

        public UnityHttpClient(INetworkingSettings settings, IAccessTokenSource? accessTokenSource)
        {
            if (settings == null)
            {
                Debug.LogError("Settings cannot be null");
                settings = UnityNetworkingSettings.GetOrCreate();
            }

            _client = new HttpClient(new UnityHttpTransport(), new MessagePackSerializer(), HttpMediaType.MessagePack, settings, accessTokenSource);
        }

        public ValueTask<HttpResult<TResponse>> GetAsync<TResponse>(string path, CancellationToken cancellationToken)
        {
            return _client.GetAsync<TResponse>(path, cancellationToken);
        }

        public ValueTask<HttpResult<TResponse>> PostAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
        {
            return _client.PostAsync<TRequest, TResponse>(path, request, cancellationToken);
        }

        public ValueTask<HttpResult<TResponse>> PutAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
        {
            return _client.PutAsync<TRequest, TResponse>(path, request, cancellationToken);
        }
    }
}

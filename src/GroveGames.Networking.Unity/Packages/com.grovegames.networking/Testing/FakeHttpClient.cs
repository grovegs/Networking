using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GroveGames.Networking.Testing
{
    public sealed class FakeHttpClient : IHttpClient
    {
        private readonly Dictionary<string, object?> _values;
        private readonly Dictionary<string, HttpError> _errors;
        private readonly Dictionary<string, int> _statuses;
        private readonly List<string> _sentPaths;
        private readonly List<object?> _sentRequests;

        public IReadOnlyList<string> SentPaths => _sentPaths;
        public IReadOnlyList<object?> SentRequests => _sentRequests;

        public FakeHttpClient()
        {
            _values = new Dictionary<string, object?>();
            _errors = new Dictionary<string, HttpError>();
            _statuses = new Dictionary<string, int>();
            _sentPaths = new List<string>();
            _sentRequests = new List<object?>();
        }

        public void Answer<TResponse>(string path, TResponse value)
        {
            _values[path] = value;
            _errors[path] = HttpError.None;
            _statuses[path] = 200;
        }

        public void Fail(string path, HttpError error, int status)
        {
            _values.Remove(path);
            _errors[path] = error;
            _statuses[path] = status;
        }

        public ValueTask<HttpResult<TResponse>> GetAsync<TResponse>(string path, CancellationToken cancellationToken)
        {
            return Send<TResponse>(path, null, cancellationToken);
        }

        public ValueTask<HttpResult<TResponse>> PostAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
        {
            return Send<TResponse>(path, request, cancellationToken);
        }

        public ValueTask<HttpResult<TResponse>> PutAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken cancellationToken)
        {
            return Send<TResponse>(path, request, cancellationToken);
        }

        private ValueTask<HttpResult<TResponse>> Send<TResponse>(string path, object? request, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return new ValueTask<HttpResult<TResponse>>(new HttpResult<TResponse>(default, HttpError.Cancelled, 0));
            }

            _sentPaths.Add(path);
            _sentRequests.Add(request);

            if (!_errors.TryGetValue(path, out var error))
            {
                return new ValueTask<HttpResult<TResponse>>(new HttpResult<TResponse>(default, HttpError.NoConnection, 0));
            }

            if (error != HttpError.None || !(_values[path] is TResponse value))
            {
                return new ValueTask<HttpResult<TResponse>>(new HttpResult<TResponse>(default, error == HttpError.None ? HttpError.InvalidResponse : error, _statuses[path]));
            }

            return new ValueTask<HttpResult<TResponse>>(new HttpResult<TResponse>(value, HttpError.None, _statuses[path]));
        }
    }
}

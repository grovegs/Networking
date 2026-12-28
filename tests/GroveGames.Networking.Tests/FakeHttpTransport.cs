using System.Buffers;

namespace GroveGames.Networking.Tests;

internal sealed class FakeHttpTransport : IHttpTransport
{
    private readonly Queue<Scripted> _answers;
    private readonly List<Sent> _sent;

    public IReadOnlyList<Sent> SentRequests => _sent;

    public FakeHttpTransport()
    {
        _answers = new Queue<Scripted>();
        _sent = new List<Sent>();
    }

    public void Answer(int status, byte[] body)
    {
        _answers.Enqueue(new Scripted(HttpError.None, status, body));
    }

    public void Fail(HttpError error)
    {
        _answers.Enqueue(new Scripted(error, 0, Array.Empty<byte>()));
    }

    public ValueTask<HttpTransportResult> SendAsync(HttpTransportRequest request, IBufferWriter<byte> response, CancellationToken cancellationToken)
    {
        _sent.Add(new Sent(request.Verb, request.Url, request.Body.ToArray(), request.MediaType, request.AccessToken, request.TimeoutSeconds));
        var answer = _answers.Dequeue();
        response.Write(answer.Body);
        return new ValueTask<HttpTransportResult>(new HttpTransportResult(answer.Error, answer.Status));
    }

    internal readonly struct Sent
    {
        private readonly HttpVerb _verb;
        private readonly string _url;
        private readonly byte[] _body;
        private readonly string _mediaType;
        private readonly string? _accessToken;
        private readonly float _timeoutSeconds;

        public HttpVerb Verb => _verb;
        public string Url => _url;
        public byte[] Body => _body;
        public string MediaType => _mediaType;
        public string? AccessToken => _accessToken;
        public float TimeoutSeconds => _timeoutSeconds;

        public Sent(HttpVerb verb, string url, byte[] body, string mediaType, string? accessToken, float timeoutSeconds)
        {
            _verb = verb;
            _url = url;
            _body = body;
            _mediaType = mediaType;
            _accessToken = accessToken;
            _timeoutSeconds = timeoutSeconds;
        }
    }

    private readonly struct Scripted
    {
        private readonly HttpError _error;
        private readonly int _status;
        private readonly byte[] _body;

        public HttpError Error => _error;
        public int Status => _status;
        public byte[] Body => _body;

        public Scripted(HttpError error, int status, byte[] body)
        {
            _error = error;
            _status = status;
            _body = body;
        }
    }
}

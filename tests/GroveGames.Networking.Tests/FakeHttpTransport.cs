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

    internal readonly record struct Sent(HttpVerb Verb, string Url, byte[] Body, string MediaType, string? AccessToken, float TimeoutSeconds);

    private readonly record struct Scripted(HttpError Error, int Status, byte[] Body);
}

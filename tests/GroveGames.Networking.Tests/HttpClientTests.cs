using System.Buffers;
using GroveGames.Serialization;

namespace GroveGames.Networking.Tests;

public sealed class HttpClientTests
{
    private static readonly MessagePackSerializer s_serializer = new();

    private static byte[] Bytes(Message message)
    {
        var writer = new ArrayBufferWriter<byte>();
        s_serializer.Serialize(message, writer);
        return writer.WrittenSpan.ToArray();
    }

    private static HttpClient Client(FakeHttpTransport transport, IAccessTokenSource? accessTokenSource = null, int maxAttempts = 3)
    {
        return new HttpClient(transport, s_serializer, HttpMediaType.MessagePack, new NetworkingSettings("https://example.test", 10f, maxAttempts, 0f), accessTokenSource);
    }

    [Fact]
    public async Task GetAsync_SuccessAnswer_ReturnsValue()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(200, Bytes(new Message("hello", 7)));
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.None, result.Error);
        Assert.Equal(200, result.Status);
        Assert.Equal("hello", result.Value.Text);
        Assert.Equal(7, result.Value.Number);
    }

    [Fact]
    public async Task GetAsync_Request_HasAddressVerbMediaTypeAndTimeout()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(200, Bytes(new Message("a", 1)));
        var client = Client(transport);

        await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        var sent = Assert.Single(transport.SentRequests);
        Assert.Equal(HttpVerb.Get, sent.Verb);
        Assert.Equal("https://example.test/messages/1", sent.Url);
        Assert.Equal(HttpMediaType.MessagePack, sent.MediaType);
        Assert.Equal(10f, sent.TimeoutSeconds);
        Assert.Empty(sent.Body);
        Assert.Null(sent.AccessToken);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostAndPutAsync_Request_CarriesSerializedBody(bool isPost)
    {
        var transport = new FakeHttpTransport();
        transport.Answer(200, Bytes(new Message("answer", 2)));
        var client = Client(transport);
        var request = new Message("question", 1);

        var result = isPost
            ? await client.PostAsync<Message, Message>("/messages", request, TestContext.Current.CancellationToken)
            : await client.PutAsync<Message, Message>("/messages", request, TestContext.Current.CancellationToken);

        var sent = Assert.Single(transport.SentRequests);
        Assert.Equal(isPost ? HttpVerb.Post : HttpVerb.Put, sent.Verb);
        Assert.Equal(Bytes(request), sent.Body);
        Assert.Equal("answer", result.Value.Text);
    }

    [Fact]
    public async Task GetAsync_RefusedStatus_ReturnsRefusedWithStatus()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(404, Array.Empty<byte>());
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/missing", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.Refused, result.Error);
        Assert.Equal(404, result.Status);
        Assert.Single(transport.SentRequests);
    }

    [Theory]
    [InlineData(HttpError.NoConnection)]
    [InlineData(HttpError.Timeout)]
    public async Task GetAsync_NetworkFailureThenSuccess_Retries(HttpError error)
    {
        var transport = new FakeHttpTransport();
        transport.Fail(error);
        transport.Answer(200, Bytes(new Message("late", 3)));
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.None, result.Error);
        Assert.Equal("late", result.Value.Text);
        Assert.Equal(2, transport.SentRequests.Count);
    }

    [Fact]
    public async Task GetAsync_NetworkFailureOnEveryAttempt_StopsAtMaxAttempts()
    {
        var transport = new FakeHttpTransport();
        transport.Fail(HttpError.NoConnection);
        transport.Fail(HttpError.NoConnection);
        transport.Fail(HttpError.Timeout);
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.Timeout, result.Error);
        Assert.Equal(0, result.Status);
        Assert.Equal(3, transport.SentRequests.Count);
    }

    [Theory]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(504)]
    public async Task PutAsync_TemporaryStatusThenSuccess_Retries(int status)
    {
        var transport = new FakeHttpTransport();
        transport.Answer(status, Array.Empty<byte>());
        transport.Answer(200, Bytes(new Message("ok", 1)));
        var client = Client(transport);

        var result = await client.PutAsync<Message, Message>("/messages/1", new Message("x", 1), TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.None, result.Error);
        Assert.Equal(2, transport.SentRequests.Count);
        Assert.Equal(transport.SentRequests[0].Body, transport.SentRequests[1].Body);
    }

    [Fact]
    public async Task GetAsync_ServerError_IsNotRetried()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(500, Array.Empty<byte>());
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.Refused, result.Error);
        Assert.Equal(500, result.Status);
        Assert.Single(transport.SentRequests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostAsync_TemporaryFailure_IsNotRetried(bool isNetworkFailure)
    {
        var transport = new FakeHttpTransport();

        if (isNetworkFailure)
        {
            transport.Fail(HttpError.Timeout);
        }
        else
        {
            transport.Answer(503, Array.Empty<byte>());
        }

        var client = Client(transport);

        var result = await client.PostAsync<Message, Message>("/messages", new Message("x", 1), TestContext.Current.CancellationToken);

        Assert.Equal(isNetworkFailure ? HttpError.Timeout : HttpError.Refused, result.Error);
        Assert.Single(transport.SentRequests);
    }

    [Fact]
    public async Task GetAsync_AccessTokenSource_AttachesToken()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(200, Bytes(new Message("a", 1)));
        var client = Client(transport, new FakeAccessTokenSource("token-1", null));

        await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal("token-1", transport.SentRequests[0].AccessToken);
    }

    [Fact]
    public async Task PostAsync_UnauthorizedAndRefreshed_SendsOnceMoreWithNewToken()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(401, Array.Empty<byte>());
        transport.Answer(200, Bytes(new Message("ok", 1)));
        var source = new FakeAccessTokenSource("old", "new");
        var client = Client(transport, source);

        var result = await client.PostAsync<Message, Message>("/messages", new Message("x", 1), TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.None, result.Error);
        Assert.Equal(new[] { "old" }, source.RefusedTokens);
        Assert.Equal("old", transport.SentRequests[0].AccessToken);
        Assert.Equal("new", transport.SentRequests[1].AccessToken);
    }

    [Fact]
    public async Task GetAsync_UnauthorizedAndNotRefreshed_ReturnsRefused()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(401, Array.Empty<byte>());
        var source = new FakeAccessTokenSource("old", null);
        var client = Client(transport, source);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.Refused, result.Error);
        Assert.Equal(401, result.Status);
        Assert.Single(transport.SentRequests);
        Assert.Single(source.RefusedTokens);
    }

    [Fact]
    public async Task GetAsync_UnauthorizedAgainAfterRefresh_RefreshesOnlyOnce()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(401, Array.Empty<byte>());
        transport.Answer(401, Array.Empty<byte>());
        var source = new FakeAccessTokenSource("old", "new");
        var client = Client(transport, source);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.Refused, result.Error);
        Assert.Equal(401, result.Status);
        Assert.Equal(2, transport.SentRequests.Count);
        Assert.Single(source.RefusedTokens);
    }

    [Fact]
    public async Task GetAsync_UnauthorizedWithoutToken_DoesNotRefresh()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(401, Array.Empty<byte>());
        var source = new FakeAccessTokenSource(null, "new");
        var client = Client(transport, source);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(401, result.Status);
        Assert.Empty(source.RefusedTokens);
    }

    [Theory]
    [InlineData(HttpError.NoConnection)]
    [InlineData(HttpError.Timeout)]
    [InlineData(HttpError.NoAccessToken)]
    public async Task GetAsync_TokenSourceFails_ReturnsItsErrorWithoutSending(HttpError error)
    {
        var transport = new FakeHttpTransport();
        var source = new FakeAccessTokenSource(null, null, error, HttpError.None);
        var client = Client(transport, source);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(error, result.Error);
        Assert.Equal(0, result.Status);
        Assert.Empty(transport.SentRequests);
        Assert.Equal(1, source.TokenCalls);
    }

    [Fact]
    public async Task GetAsync_RefreshFailsWithoutConnection_ReturnsNoConnection()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(401, Array.Empty<byte>());
        var source = new FakeAccessTokenSource("old", "new", HttpError.None, HttpError.NoConnection);
        var client = Client(transport, source);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.NoConnection, result.Error);
        Assert.Equal(0, result.Status);
        Assert.Single(transport.SentRequests);
    }

    [Fact]
    public async Task GetAsync_RefreshRefused_ReturnsRefusedWithTheStatus()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(401, Array.Empty<byte>());
        var source = new FakeAccessTokenSource("old", "new", HttpError.None, HttpError.Refused);
        var client = Client(transport, source);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.Refused, result.Error);
        Assert.Equal(401, result.Status);
        Assert.Single(transport.SentRequests);
    }

    [Fact]
    public async Task GetAsync_Refreshed_SendsTheRefreshedTokenWithoutAskingAgain()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(401, Array.Empty<byte>());
        transport.Answer(200, Bytes(new Message("x", 1)));
        var source = new FakeAccessTokenSource("old", "new");
        var client = Client(transport, source);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.None, result.Error);
        Assert.Equal("new", transport.SentRequests[1].AccessToken);
        Assert.Equal(1, source.TokenCalls);
    }

    [Fact]
    public async Task GetAsync_AlreadyCancelled_SendsNothing()
    {
        var transport = new FakeHttpTransport();
        var client = Client(transport);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await client.GetAsync<Message>("/messages/1", cancellation.Token);

        Assert.Equal(HttpError.Cancelled, result.Error);
        Assert.Empty(transport.SentRequests);
    }

    [Fact]
    public async Task GetAsync_TransportCancelled_IsNotRetried()
    {
        var transport = new FakeHttpTransport();
        transport.Fail(HttpError.Cancelled);
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.Cancelled, result.Error);
        Assert.Single(transport.SentRequests);
    }

    [Fact]
    public async Task GetAsync_EmptySuccessBody_ReturnsInvalidResponse()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(200, Array.Empty<byte>());
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.InvalidResponse, result.Error);
        Assert.Equal(200, result.Status);
    }

    [Fact]
    public async Task GetAsync_BodyThatIsNotTheFormat_ReturnsInvalidResponse()
    {
        var transport = new FakeHttpTransport();
        transport.Answer(200, "<html>Sign in to the network</html>"u8.ToArray());
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpError.InvalidResponse, result.Error);
    }

    [Fact]
    public async Task GetAsync_LargeBody_ReturnsValue()
    {
        var text = new string('x', 100_000);
        var transport = new FakeHttpTransport();
        transport.Answer(200, Bytes(new Message(text, 1)));
        var client = Client(transport);

        var result = await client.GetAsync<Message>("/messages/1", TestContext.Current.CancellationToken);

        Assert.Equal(text, result.Value.Text);
    }
}

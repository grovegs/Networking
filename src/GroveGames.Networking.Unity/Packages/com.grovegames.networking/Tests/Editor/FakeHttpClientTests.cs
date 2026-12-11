using System.Threading;
using GroveGames.Networking.Testing;
using NUnit.Framework;

namespace GroveGames.Networking.Unity.Editor.Tests
{
    public sealed class FakeHttpClientTests
    {
        [Test]
        public void GetAsync_AnsweredPath_ReturnsValue()
        {
            var client = new FakeHttpClient();
            client.Answer("/numbers/1", 7);

            var result = client.GetAsync<int>("/numbers/1", CancellationToken.None).Result;

            Assert.AreEqual(HttpError.None, result.Error);
            Assert.AreEqual(200, result.Status);
            Assert.AreEqual(7, result.Value);
        }

        [Test]
        public void GetAsync_UnknownPath_ReturnsNoConnection()
        {
            var client = new FakeHttpClient();

            var result = client.GetAsync<int>("/numbers/1", CancellationToken.None).Result;

            Assert.AreEqual(HttpError.NoConnection, result.Error);
        }

        [Test]
        public void PostAsync_FailedPath_ReturnsErrorAndStatus()
        {
            var client = new FakeHttpClient();
            client.Fail("/numbers", HttpError.Refused, 409);

            var result = client.PostAsync<int, int>("/numbers", 1, CancellationToken.None).Result;

            Assert.AreEqual(HttpError.Refused, result.Error);
            Assert.AreEqual(409, result.Status);
        }

        [Test]
        public void PutAsync_Request_IsRecorded()
        {
            var client = new FakeHttpClient();
            client.Answer("/numbers/1", 2);

            _ = client.PutAsync<int, int>("/numbers/1", 5, CancellationToken.None).Result;

            Assert.AreEqual(new[] { "/numbers/1" }, client.SentPaths);
            Assert.AreEqual(5, client.SentRequests[0]);
        }

        [Test]
        public void GetAsync_AnswerOfAnotherType_ReturnsInvalidResponse()
        {
            var client = new FakeHttpClient();
            client.Answer("/numbers/1", "seven");

            var result = client.GetAsync<int>("/numbers/1", CancellationToken.None).Result;

            Assert.AreEqual(HttpError.InvalidResponse, result.Error);
        }

        [Test]
        public void GetAsync_CancelledToken_ReturnsCancelledAndRecordsNothing()
        {
            var client = new FakeHttpClient();
            client.Answer("/numbers/1", 7);

            var result = client.GetAsync<int>("/numbers/1", new CancellationToken(true)).Result;

            Assert.AreEqual(HttpError.Cancelled, result.Error);
            Assert.IsEmpty(client.SentPaths);
        }
    }
}

using System;
using System.Buffers;
using System.Collections;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace GroveGames.Networking.Unity.Editor.Tests
{
    public sealed class UnityHttpTransportTests
    {
        private const string MediaType = "application/msgpack";

        private HttpListener? _listener;
        private string _address = "";

        [SetUp]
        public void SetUp()
        {
            var port = FreePort();
            _address = "http://127.0.0.1:" + port;
            _listener = new HttpListener();
            _listener.Prefixes.Add(_address + "/");
            _listener.Start();
            _ = ServeAsync(_listener);
        }

        [TearDown]
        public void TearDown()
        {
            _listener?.Close();
        }

        [UnityTest]
        public IEnumerator SendAsync_Get_ReturnsStatusAndBody()
        {
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Get, "/echo", ReadOnlyMemory<byte>.Empty, null, 5f, response, CancellationToken.None);

            yield return Wait(task);

            Assert.AreEqual(HttpError.None, task.Result.Error);
            Assert.AreEqual(200, task.Result.Status);
            Assert.AreEqual("GET|" + MediaType + "|||", Encoding.UTF8.GetString(response.WrittenSpan));
        }

        [UnityTest]
        public IEnumerator SendAsync_PostWithBodyAndToken_SendsBodyAndHeaders()
        {
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Post, "/echo", Encoding.UTF8.GetBytes("payload"), "token-1", 5f, response, CancellationToken.None);

            yield return Wait(task);

            Assert.AreEqual(200, task.Result.Status);
            Assert.AreEqual("POST|" + MediaType + "|" + MediaType + "|Bearer token-1|payload", Encoding.UTF8.GetString(response.WrittenSpan));
        }

        [UnityTest]
        public IEnumerator SendAsync_Put_UsesPut()
        {
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Put, "/echo", Encoding.UTF8.GetBytes("x"), null, 5f, response, CancellationToken.None);

            yield return Wait(task);

            StringAssert.StartsWith("PUT|", Encoding.UTF8.GetString(response.WrittenSpan));
        }

        [UnityTest]
        public IEnumerator SendAsync_RefusedStatus_ReturnsStatusWithoutError()
        {
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Get, "/missing", ReadOnlyMemory<byte>.Empty, null, 5f, response, CancellationToken.None);

            yield return Wait(task);

            Assert.AreEqual(HttpError.None, task.Result.Error);
            Assert.AreEqual(404, task.Result.Status);
            Assert.AreEqual("missing", Encoding.UTF8.GetString(response.WrittenSpan));
        }

        [UnityTest]
        public IEnumerator SendAsync_NothingListening_ReturnsNoConnection()
        {
            _listener?.Close();
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Get, "/echo", ReadOnlyMemory<byte>.Empty, null, 5f, response, CancellationToken.None);

            yield return Wait(task);

            Assert.AreEqual(HttpError.NoConnection, task.Result.Error);
            Assert.AreEqual(0, task.Result.Status);
            Assert.AreEqual(0, response.WrittenCount);
        }

        [UnityTest]
        public IEnumerator SendAsync_AnswerSlowerThanTimeout_ReturnsTimeout()
        {
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Get, "/slow", ReadOnlyMemory<byte>.Empty, null, 1f, response, CancellationToken.None);

            yield return Wait(task);

            Assert.AreEqual(HttpError.Timeout, task.Result.Error);
        }

        [UnityTest]
        public IEnumerator SendAsync_CancelledWhileWaiting_ReturnsCancelled()
        {
            using var cancellation = new CancellationTokenSource();
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Get, "/slow", ReadOnlyMemory<byte>.Empty, null, 5f, response, cancellation.Token);

            yield return null;
            cancellation.Cancel();
            yield return Wait(task);

            Assert.AreEqual(HttpError.Cancelled, task.Result.Error);
        }

        [UnityTest]
        public IEnumerator SendAsync_AlreadyCancelled_ReturnsCancelled()
        {
            var response = new ArrayBufferWriter<byte>();
            var task = Send(HttpVerb.Get, "/echo", ReadOnlyMemory<byte>.Empty, null, 5f, response, new CancellationToken(true));

            yield return Wait(task);

            Assert.AreEqual(HttpError.Cancelled, task.Result.Error);
        }

        private Task<HttpTransportResult> Send(HttpVerb verb, string path, ReadOnlyMemory<byte> body, string? accessToken, float timeoutSeconds, IBufferWriter<byte> response, CancellationToken cancellationToken)
        {
            var transport = new UnityHttpTransport();
            return transport.SendAsync(new HttpTransportRequest(verb, _address + path, body, MediaType, accessToken, timeoutSeconds), response, cancellationToken).AsTask();
        }

        private static IEnumerator Wait(Task task)
        {
            var deadline = DateTime.UtcNow.AddSeconds(15);

            while (!task.IsCompleted && DateTime.UtcNow < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(task.IsCompleted, "The request did not finish in time.");
        }

        private static int FreePort()
        {
            var socket = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            socket.Start();
            var port = ((IPEndPoint)socket.LocalEndpoint).Port;
            socket.Stop();
            return port;
        }

        private static async Task ServeAsync(HttpListener listener)
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;

                try
                {
                    context = await listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (Exception exception) when (exception is HttpListenerException || exception is ObjectDisposedException || exception is InvalidOperationException)
                {
                    return;
                }

                _ = Task.Run(() => Answer(context));
            }
        }

        private static void Answer(HttpListenerContext context)
        {
            var request = context.Request;
            var path = request.Url.AbsolutePath;
            byte[] body;

            if (path == "/slow")
            {
                Thread.Sleep(3000);
            }

            if (path == "/missing")
            {
                context.Response.StatusCode = 404;
                body = Encoding.UTF8.GetBytes("missing");
            }
            else
            {
                using var reader = new System.IO.StreamReader(request.InputStream, Encoding.UTF8);
                body = Encoding.UTF8.GetBytes(request.HttpMethod + "|" + request.Headers["Accept"] + "|" + request.ContentType + "|" + request.Headers["Authorization"] + "|" + reader.ReadToEnd());
            }

            try
            {
                context.Response.ContentLength64 = body.Length;
                context.Response.OutputStream.Write(body, 0, body.Length);
                context.Response.Close();
            }
            catch (Exception exception) when (exception is HttpListenerException || exception is ObjectDisposedException || exception is System.IO.IOException)
            {
            }
        }
    }
}

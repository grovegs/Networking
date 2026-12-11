using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace GroveGames.Networking.Unity.Editor.Tests
{
    public sealed class UnityHttpClientTests
    {
        private HttpListener? _listener;
        private string _address = "";

        [SetUp]
        public void SetUp()
        {
            var socket = new TcpListener(IPAddress.Loopback, 0);
            socket.Start();
            var port = ((IPEndPoint)socket.LocalEndpoint).Port;
            socket.Stop();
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
        public IEnumerator PostAsync_ServerReturnsTheBody_ReturnsTheSentValue()
        {
            var client = new UnityHttpClient(new NetworkingSettings(_address, 5f, 1, 0f));
            var sent = Guid.NewGuid();

            var task = client.PostAsync<Guid, Guid>("/echo", sent, CancellationToken.None).AsTask();

            while (!task.IsCompleted)
            {
                yield return null;
            }

            Assert.AreEqual(HttpError.None, task.Result.Error);
            Assert.AreEqual(200, task.Result.Status);
            Assert.AreEqual(sent, task.Result.Value);
        }

        [UnityTest]
        public IEnumerator GetAsync_ServerRefuses_ReturnsRefusedWithStatus()
        {
            var client = new UnityHttpClient(new NetworkingSettings(_address, 5f, 1, 0f));

            var task = client.GetAsync<Guid>("/missing", CancellationToken.None).AsTask();

            while (!task.IsCompleted)
            {
                yield return null;
            }

            Assert.AreEqual(HttpError.Refused, task.Result.Error);
            Assert.AreEqual(404, task.Result.Status);
        }

        [UnityTest]
        public IEnumerator GetAsync_NothingListening_ReturnsNoConnection()
        {
            _listener?.Close();
            var client = new UnityHttpClient(new NetworkingSettings(_address, 5f, 1, 0f));

            var task = client.GetAsync<Guid>("/echo", CancellationToken.None).AsTask();

            while (!task.IsCompleted)
            {
                yield return null;
            }

            Assert.AreEqual(HttpError.NoConnection, task.Result.Error);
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
                catch (HttpListenerException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                if (context.Request.Url.AbsolutePath != "/echo")
                {
                    context.Response.StatusCode = 404;
                    context.Response.Close();
                    continue;
                }

                context.Response.ContentType = context.Request.ContentType;
                await context.Request.InputStream.CopyToAsync(context.Response.OutputStream).ConfigureAwait(false);
                context.Response.Close();
            }
        }
    }
}

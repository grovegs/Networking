using System;
using System.Buffers;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace GroveGames.Networking.Unity
{
    public sealed class UnityHttpTransport : IHttpTransport
    {
        private const string BearerPrefix = "Bearer ";

        private static readonly Action<object> s_abort = state => ((UnityWebRequest)state).Abort();

        public async ValueTask<HttpTransportResult> SendAsync(HttpTransportRequest request, IBufferWriter<byte> response, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return new HttpTransportResult(HttpError.Cancelled, 0);
            }

            using var webRequest = new UnityWebRequest(request.Url, GetMethod(request.Verb));
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.timeout = Mathf.CeilToInt(request.TimeoutSeconds);
            webRequest.SetRequestHeader("Accept", request.MediaType);

            if (!request.Body.IsEmpty)
            {
                var body = new NativeArray<byte>(request.Body.Length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                request.Body.Span.CopyTo(body.AsSpan());
                webRequest.uploadHandler = new UploadHandlerRaw(body, true)
                {
                    contentType = request.MediaType
                };
            }

            if (request.AccessToken != null)
            {
                webRequest.SetRequestHeader("Authorization", BearerPrefix + request.AccessToken);
            }

            var startedAt = Time.realtimeSinceStartupAsDouble;
            var completion = new TaskCompletionSource<bool>();
            webRequest.SendWebRequest().completed += _ => completion.TrySetResult(true);

            using (cancellationToken.Register(s_abort, webRequest))
            {
                await completion.Task;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return new HttpTransportResult(HttpError.Cancelled, 0);
            }

            switch (webRequest.result)
            {
                case UnityWebRequest.Result.Success:
                case UnityWebRequest.Result.ProtocolError:
                    var data = webRequest.downloadHandler.nativeData;

                    if (data.Length > 0)
                    {
                        data.AsReadOnlySpan().CopyTo(response.GetSpan(data.Length));
                        response.Advance(data.Length);
                    }

                    return new HttpTransportResult(HttpError.None, (int)webRequest.responseCode);
                case UnityWebRequest.Result.DataProcessingError:
                    return new HttpTransportResult(HttpError.InvalidResponse, (int)webRequest.responseCode);
                default:
                    var isTimeout = Time.realtimeSinceStartupAsDouble - startedAt >= webRequest.timeout;
                    return new HttpTransportResult(isTimeout ? HttpError.Timeout : HttpError.NoConnection, 0);
            }
        }

        private static string GetMethod(HttpVerb verb)
        {
            switch (verb)
            {
                case HttpVerb.Post:
                    return UnityWebRequest.kHttpVerbPOST;
                case HttpVerb.Put:
                    return UnityWebRequest.kHttpVerbPUT;
                default:
                    return UnityWebRequest.kHttpVerbGET;
            }
        }
    }
}

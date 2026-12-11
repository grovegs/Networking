using System.Buffers;

namespace GroveGames.Networking;

public interface IHttpTransport
{
    public ValueTask<HttpTransportResult> SendAsync(HttpTransportRequest request, IBufferWriter<byte> response, CancellationToken cancellationToken);
}

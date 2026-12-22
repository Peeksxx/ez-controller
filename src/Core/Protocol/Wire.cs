using System.Buffers.Binary;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text.Json;

namespace EzController.Core;

static class Wire
{
    const int HeaderSize = sizeof(int);
    const int MinimumBodySize = 128;
    const int MaximumBodySize = 12288;

    public static async Task Write(Stream stream, Envelope message, CancellationToken stop)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message, WireJson.Default.Envelope);
        if (body.Length > MaximumBodySize)
            throw new InvalidDataException("Message exceeds the size limit.");
        var size = Math.Max(MinimumBodySize, body.Length);
        var frame = new byte[HeaderSize + size];
        BinaryPrimitives.WriteInt32BigEndian(frame, size);
        body.CopyTo(frame.AsSpan(HeaderSize));
        frame.AsSpan(HeaderSize + body.Length).Fill((byte)' ');
        await stream.WriteAsync(frame, stop).ConfigureAwait(false);
    }

    public static async Task<Envelope> Read(Stream stream, CancellationToken stop)
    {
        var header = new byte[HeaderSize];
        await stream.ReadExactlyAsync(header, stop).ConfigureAwait(false);
        var size = BinaryPrimitives.ReadInt32BigEndian(header);
        if (size is <= 0 or > MaximumBodySize)
            throw new InvalidDataException("Invalid message size.");
        var body = new byte[size];
        await stream.ReadExactlyAsync(body, stop).ConfigureAwait(false);
        return JsonSerializer.Deserialize(body, WireJson.Default.Envelope)
            ?? throw new InvalidDataException("Empty message.");
    }

    public static bool IsConnectionFailure(Exception error) => error is IOException or SocketException
        or OperationCanceledException or ObjectDisposedException or AuthenticationException
        or InvalidDataException or JsonException;
}

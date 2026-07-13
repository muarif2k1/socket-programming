using System.Net.Sockets;
using System.Text;

namespace SocketShared;

/// <summary>
/// Length-prefixed message framing over a NetworkStream: a 4-byte length
/// header followed by that many bytes of UTF-8 payload. This is what makes
/// message boundaries reliable over TCP, which only guarantees an ordered
/// byte stream, not that one Send() lines up with one Read().
/// </summary>
public static class MessageHelper
{
    // Guards against a corrupted or malicious length prefix asking us to
    // allocate an enormous buffer (e.g. a flipped bit turning "5" into
    // ~2GB). 10 MB comfortably covers any message this protocol sends.
    private const int MaxMessageSize = 10 * 1024 * 1024;

    public static async Task SendAsync(NetworkStream stream, string message, CancellationToken ct = default)
    {
        byte[] data = Encoding.UTF8.GetBytes(message);
        byte[] length = BitConverter.GetBytes(data.Length);

        await stream.WriteAsync(length, ct);
        await stream.WriteAsync(data, ct);
    }

    public static async Task<string> ReceiveAsync(NetworkStream stream, CancellationToken ct = default)
    {
        byte[] lengthBuffer = new byte[4];
        await ReadExactAsync(stream, lengthBuffer, ct);

        int length = BitConverter.ToInt32(lengthBuffer, 0);
        if (length < 0 || length > MaxMessageSize)
            throw new InvalidDataException(
                $"Declared message length {length} is outside the allowed range (0-{MaxMessageSize} bytes).");

        byte[] dataBuffer = new byte[length];
        await ReadExactAsync(stream, dataBuffer, ct);

        return Encoding.UTF8.GetString(dataBuffer);
    }

    private static async Task ReadExactAsync(NetworkStream stream, byte[] buffer, CancellationToken ct)
    {
        int totalRead = 0;
        while (totalRead < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(totalRead), ct);
            if (read == 0)
                throw new IOException("Remote endpoint closed the connection.");
            totalRead += read;
        }
    }
}

using System.Net;
using System.Net.Sockets;
using SocketShared;

namespace ServerApp;

public class Server
{
    private readonly TcpListener _listener;
    private readonly Config _config;

    private static readonly Dictionary<string, Dictionary<string, int>> Data = new()
    {
        { "SetA", new() { { "One", 1 }, { "Two", 2 } } },
        { "SetB", new() { { "Three", 3 }, { "Four", 4 } } },
        { "SetC", new() { { "Five", 5 }, { "Six", 6 } } },
        { "SetD", new() { { "Seven", 7 }, { "Eight", 8 } } },
        { "SetE", new() { { "Nine", 9 }, { "Ten", 10 } } },
    };

    public Server(Config config)
    {
        _config = config;
        _listener = new TcpListener(IPAddress.Parse(config.IP), config.Port);
    }

    public async Task StartAsync(CancellationToken ct)
    {
        _listener.Start();
        Logger.Log($"Server started on {_config.IP}:{_config.Port} (Ctrl+C to stop)");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync(ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                Logger.Log("Client connected");
                _ = HandleClientAsync(client, ct);
            }
        }
        finally
        {
            _listener.Stop();
            Logger.Log("Server stopped");
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using var _ = client;
        using var stream = client.GetStream();

        try
        {
            while (!ct.IsCancellationRequested)
            {
                string encrypted = await MessageHelper.ReceiveAsync(stream, ct);
                string message = CryptoHelper.Decrypt(encrypted, _config.Key);

                Logger.Log($"Received: {message}");

                await ProcessAsync(message, stream, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path - nothing to log as an error.
        }
        catch (Exception ex)
        {
            Logger.Log("Client session ended: " + ex.Message);
        }

        Logger.Log("Client disconnected");
    }

    private async Task ProcessAsync(string message, NetworkStream stream, CancellationToken ct)
    {
        var parts = message.Split('-');

        if (parts.Length != 2 ||
            !Data.TryGetValue(parts[0], out var set) ||
            !set.TryGetValue(parts[1], out int count))
        {
            await SendAsync(stream, "EMPTY", ct);
            await SendAsync(stream, "DONE", ct);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            string time = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
            await SendAsync(stream, time, ct);
            await Task.Delay(1000, ct);
        }

        await SendAsync(stream, "DONE", ct);
    }

    private async Task SendAsync(NetworkStream stream, string message, CancellationToken ct)
    {
        string encrypted = CryptoHelper.Encrypt(message, _config.Key);
        await MessageHelper.SendAsync(stream, encrypted, ct);

        Logger.Log($"Sent: {message}");
    }
}

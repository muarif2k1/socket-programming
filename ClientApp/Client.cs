using System.Net.Sockets;
using SocketShared;

namespace ClientApp;

public class Client
{
    private readonly Config _config;

    // Starts "available" (count 1). Send acquires it;
    // the receive loop releases it when "DONE" arrives.
    private readonly SemaphoreSlim _responseGate = new(1, 1);

    public Client(Config config)
    {
        _config = config;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        using TcpClient client = new();
        await client.ConnectAsync(_config.IP, _config.Port, ct);

        Logger.Log("Connected to server");

        using var stream = client.GetStream();

        // Either Ctrl+C or typing 'exit' below can end
        // the pending receive/read cleanly, instead of it blocking forever
        // on a socket read after StartAsync has already returned.
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var receiveTask = ReceiveAsync(stream, linkedCts.Token);

        try
        {
            while (!linkedCts.IsCancellationRequested)
            {
                // Wait for the previous exchange to fully finish (gate is
                // released by ReceiveAsync when "DONE" arrives) before
                // showing the next prompt. This keeps prompt/response
                // ordering clean instead of a new prompt popping up while
                // the server is still streaming back the previous answer.
                await _responseGate.WaitAsync(linkedCts.Token);

                Console.Write("\nEnter message (or 'exit' to quit): ");
                string? input = Console.ReadLine();

                if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    _responseGate.Release(); // no send follows, so return the permit
                    linkedCts.Cancel();
                    break;
                }

                if (string.IsNullOrWhiteSpace(input))
                {
                    _responseGate.Release(); // no message sent, nothing to wait on
                    continue;
                }

                string encrypted = CryptoHelper.Encrypt(input, _config.Key);
                await MessageHelper.SendAsync(stream, encrypted, linkedCts.Token);
                // Gate stays held (not released here) until ReceiveAsync
                // sees "DONE" for this message - that's what makes the
                // next loop iteration wait for the full response.
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path (Ctrl+C).
        }

        Logger.Log("Client shutting down");

        try
        {
            await receiveTask;
        }
        catch (OperationCanceledException)
        {
            // Expected once linkedCts is cancelled above.
        }
    }

    private async Task ReceiveAsync(NetworkStream stream, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                string encrypted = await MessageHelper.ReceiveAsync(stream, ct);
                string message = CryptoHelper.Decrypt(encrypted, _config.Key);

                if (message == "DONE")
                {
                    _responseGate.Release();
                    continue;
                }

                Console.WriteLine();
                Logger.Log($"Server: {message}");
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
        catch (Exception ex)
        {
            Logger.Log("Receive Error: " + ex.Message);
        }
    }
}

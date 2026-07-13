using System.Text.Json;
using SocketShared;

namespace ServerApp;

class Program
{
    static async Task Main()
    {
        var config = JsonSerializer.Deserialize<Config>(File.ReadAllText("appsettings.json"))
            ?? throw new InvalidOperationException("Failed to parse appsettings.json");
        config.Validate();

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true; // let StartAsync exit its loop cleanly instead of the process being killed mid-write
            Logger.Log("Shutdown requested (Ctrl+C)...");
            cts.Cancel();
        };

        var server = new Server(config);
        await server.StartAsync(cts.Token);
    }
}

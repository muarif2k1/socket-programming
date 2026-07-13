using System.Text.Json;
using SocketShared;

namespace ClientApp;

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
            e.Cancel = true;
            Logger.Log("Shutdown requested (Ctrl+C)...");
            cts.Cancel();
        };

        var client = new Client(config);
        await client.StartAsync(cts.Token);
    }
}

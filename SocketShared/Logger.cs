namespace SocketShared;

public static class Logger
{
    private const string LogFile = "log.txt";
    private static readonly object WriteLock = new();

    /// <summary>
    /// Writes to console and log.txt. Locked because the server handles
    /// multiple clients concurrently, and unsynchronized concurrent
    /// File.AppendAllText calls can throw or interleave/corrupt lines.
    /// </summary>
    public static void Log(string message)
    {
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}";
        Console.WriteLine(line);

        lock (WriteLock)
        {
            File.AppendAllText(LogFile, line + Environment.NewLine);
        }
    }
}

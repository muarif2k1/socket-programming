namespace SocketShared;

public class Config
{
    public string IP { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 5000;

    /// <summary>
    /// Shared secret used to derive both the AES encryption key and the HMAC
    /// integrity key. Any non-empty string works - it is normalized via SHA-256
    /// in CryptoHelper, so it no longer needs to be exactly 16 characters.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Fails fast with a clear message instead of letting a bad config surface
    /// as a confusing exception deep inside socket or crypto code.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(IP))
            throw new InvalidOperationException("Config error: 'IP' is missing in appsettings.json.");

        if (Port is <= 0 or > 65535)
            throw new InvalidOperationException($"Config error: 'Port' ({Port}) must be between 1 and 65535.");

        if (string.IsNullOrWhiteSpace(Key))
            throw new InvalidOperationException("Config error: 'Key' is missing in appsettings.json.");
    }
}

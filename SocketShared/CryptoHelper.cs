using System.Security.Cryptography;
using System.Text;

namespace SocketShared;

/// <summary>
/// AES-256-CBC encryption with a fresh random IV per message, plus an
/// HMAC-SHA256 tag over (IV + ciphertext) for integrity/tamper detection.
///
/// Wire format (all base64-encoded together):
///   [ 16-byte IV ][ ciphertext ][ 32-byte HMAC tag ]
///
/// Previously the IV was a fixed value loaded from config and reused for
/// every message. Reusing an IV across many CBC-encrypted messages leaks
/// patterns between messages and is a well-known weakness - generating a
/// new IV per message (and shipping it alongside the ciphertext, which is
/// safe to do) fixes that. The HMAC tag is new: it means a corrupted or
/// tampered message is rejected outright instead of silently decrypting
/// to garbage.
/// </summary>
public static class CryptoHelper
{
    private const int IvSize = 16;
    private const int MacSize = 32; // HMAC-SHA256 output size

    public static string Encrypt(string plainText, string key)
    {
        using var aes = Aes.Create();
        aes.Key = DeriveAesKey(key);
        aes.GenerateIV();

        byte[] cipherBytes;
        using (var ms = new MemoryStream())
        {
            using (var cryptoStream = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
            using (var writer = new StreamWriter(cryptoStream))
            {
                writer.Write(plainText);
            }
            cipherBytes = ms.ToArray();
        }

        byte[] payload = Concat(aes.IV, cipherBytes);
        byte[] tag = ComputeTag(payload, key);

        return Convert.ToBase64String(Concat(payload, tag));
    }

    public static string Decrypt(string cipherText, string key)
    {
        byte[] raw = Convert.FromBase64String(cipherText);

        if (raw.Length < IvSize + MacSize)
            throw new CryptographicException("Payload too short to be a valid encrypted message.");

        int payloadLength = raw.Length - MacSize;
        byte[] payload = raw[..payloadLength];
        byte[] tag = raw[payloadLength..];

        byte[] expectedTag = ComputeTag(payload, key);
        if (!CryptographicOperations.FixedTimeEquals(tag, expectedTag))
            throw new CryptographicException("Message failed integrity check (corrupted or tampered in transit).");

        byte[] iv = payload[..IvSize];
        byte[] cipherBytes = payload[IvSize..];

        using var aes = Aes.Create();
        aes.Key = DeriveAesKey(key);
        aes.IV = iv;

        using var ms = new MemoryStream(cipherBytes);
        using var cryptoStream = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
        using var reader = new StreamReader(cryptoStream);

        return reader.ReadToEnd();
    }

    private static byte[] ComputeTag(byte[] payload, string key)
    {
        using var hmac = new HMACSHA256(DeriveMacKey(key));
        return hmac.ComputeHash(payload);
    }

    // Normalizes an arbitrary-length passphrase into a proper 256-bit AES key.
    private static byte[] DeriveAesKey(string key) =>
        SHA256.HashData(Encoding.UTF8.GetBytes("aes:" + key));

    // Deliberately derived differently from the AES key so the two never collide.
    private static byte[] DeriveMacKey(string key) =>
        SHA256.HashData(Encoding.UTF8.GetBytes("mac:" + key));

    private static byte[] Concat(byte[] a, byte[] b)
    {
        byte[] result = new byte[a.Length + b.Length];
        Buffer.BlockCopy(a, 0, result, 0, a.Length);
        Buffer.BlockCopy(b, 0, result, a.Length, b.Length);
        return result;
    }
}

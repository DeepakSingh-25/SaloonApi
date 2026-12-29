using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Beauty.Api;

internal static class AdminTotp
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static byte[] NewSecret() => RandomNumberGenerator.GetBytes(20);

    public static string Base32(byte[] bytes)
    {
        var output = new StringBuilder((bytes.Length * 8 + 4) / 5);
        var buffer = 0;
        var bits = 0;
        foreach (var value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                output.Append(Alphabet[(buffer >> (bits -= 5)) & 31]);
            }
        }
        if (bits > 0) output.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return output.ToString();
    }

    public static string ProvisioningUri(string email, byte[] secret)
    {
        var label = Uri.EscapeDataString($"Roselle Studio:{email}");
        return $"otpauth://totp/{label}?secret={Base32(secret)}&issuer=Roselle%20Studio&algorithm=SHA1&digits=6&period=30";
    }

    public static long? MatchStep(byte[] secret, string? code, DateTimeOffset now)
    {
        if (code is null || code.Length != 6 || !code.All(char.IsAsciiDigit)) return null;
        var submitted = Encoding.ASCII.GetBytes(code);
        var current = now.ToUnixTimeSeconds() / 30;
        foreach (var step in new[] { current, current - 1, current + 1 })
        {
            var expected = Encoding.ASCII.GetBytes(Generate(secret, step));
            if (CryptographicOperations.FixedTimeEquals(submitted, expected)) return step;
        }
        return null;
    }

    private static string Generate(byte[] secret, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        var hash = HMACSHA1.HashData(secret, counter);
        var offset = hash[^1] & 15;
        var value = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset, 4)) & 0x7fffffff;
        return (value % 1_000_000).ToString("D6");
    }

    public static string[] NewRecoveryCodes() => Enumerable.Range(0, 8)
        .Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(12)))
        .ToArray();

    public static byte[] RecoveryHash(string code) => SHA256.HashData(Encoding.ASCII.GetBytes(code));

    public static string NormalizeRecoveryCode(string? code) =>
        (code ?? "").Replace("-", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant();
}

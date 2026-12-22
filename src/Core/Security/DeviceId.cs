using System.Security.Cryptography;

namespace EzController.Core;

static class DeviceId
{
    const int HexLength = 64;

    public static string Of(ReadOnlySpan<byte> certificate) => Convert.ToHexString(SHA256.HashData(certificate));

    public static byte[] Bytes(string value)
    {
        if (value is null || value.Length != HexLength || !value.All(char.IsAsciiHexDigitUpper))
            throw new InvalidDataException("Invalid device fingerprint.");
        return Convert.FromHexString(value);
    }
}

using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace EzController.Core;

public static class PairingCode
{
    const ulong Combinations = 1_000_000;

    public static byte[] Commit(string target, string controller, byte[] nonce, string targetName)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData("ez-controller/commit/2\0"u8);
        hash.AppendData(DeviceId.Bytes(target));
        hash.AppendData(DeviceId.Bytes(controller));
        hash.AppendData(nonce);
        AppendWithLength(hash, Encoding.UTF8.GetBytes(targetName));
        return hash.GetHashAndReset();
    }

    public static string Create(string controller, string target, byte[] controllerNonce, byte[] targetNonce,
        FidoCredential credential, string controllerName, string targetName)
    {
        if (!Nonce.IsValid(controllerNonce) || !Nonce.IsValid(targetNonce))
            throw new InvalidDataException("Invalid pairing nonce.");

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData("ez-controller/pair/1\0"u8);
        hash.AppendData(DeviceId.Bytes(controller));
        hash.AppendData(DeviceId.Bytes(target));
        hash.AppendData(controllerNonce);
        hash.AppendData(targetNonce);
        AppendWithLength(hash, credential.Id);
        AppendWithLength(hash, credential.X);
        AppendWithLength(hash, credential.Y);
        AppendWithLength(hash, Encoding.UTF8.GetBytes(controllerName));
        AppendWithLength(hash, Encoding.UTF8.GetBytes(targetName));

        var value = BinaryPrimitives.ReadUInt64BigEndian(hash.GetHashAndReset()) % Combinations;
        var digits = value.ToString("D6", CultureInfo.InvariantCulture);
        return digits[..3] + " " + digits[3..];
    }

    static void AppendWithLength(IncrementalHash hash, byte[] part)
    {
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(length, part.Length);
        hash.AppendData(length);
        hash.AppendData(part);
    }
}

using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace EzController.Core;

static class Nonce
{
    const int Size = 32;

    public static byte[] Create() => RandomNumberGenerator.GetBytes(Size);

    public static bool IsValid([NotNullWhen(true)] byte[]? nonce) => nonce?.Length == Size;
}

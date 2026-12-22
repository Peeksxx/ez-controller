using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace EzController.Core;

[SupportedOSPlatform("windows")]
static unsafe class DataProtection
{
    const uint ForbidPrompt = 1;

    public static byte[] Protect(byte[] data) => Convert(data, protect: true);

    public static byte[] Unprotect(byte[] data) => Convert(data, protect: false);

    static byte[] Convert(byte[] data, bool protect)
    {
        fixed (byte* bytes = data)
        {
            var input = new Blob { Length = data.Length, Bytes = bytes };
            var success = protect
                ? CryptProtectData(ref input, 0, 0, 0, 0, ForbidPrompt, out var output)
                : CryptUnprotectData(ref input, 0, 0, 0, 0, ForbidPrompt, out output);
            if (!success)
                throw new CryptographicException(Marshal.GetLastWin32Error());
            try
            {
                return new ReadOnlySpan<byte>(output.Bytes, output.Length).ToArray();
            }
            finally
            {
                CryptographicOperations.ZeroMemory(new Span<byte>(output.Bytes, output.Length));
                LocalFree((nint)output.Bytes);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Blob
    {
        public int Length;
        public byte* Bytes;
    }

    [DllImport("crypt32.dll", ExactSpelling = true, SetLastError = true)]
    static extern bool CryptProtectData(ref Blob input, nint description, nint entropy, nint reserved, nint prompt,
        uint flags, out Blob output);

    [DllImport("crypt32.dll", ExactSpelling = true, SetLastError = true)]
    static extern bool CryptUnprotectData(ref Blob input, nint description, nint entropy, nint reserved, nint prompt,
        uint flags, out Blob output);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern nint LocalFree(nint memory);
}

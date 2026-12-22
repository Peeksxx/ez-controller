using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EzController.Core;

public static class Certificates
{
    const int MaximumSize = 2048;
    const int KeyBits = 256;

    public static bool IsAcceptable([NotNullWhen(true)] byte[]? raw) => Matches(raw, IsCurrent);

    public static bool IsWellFormed([NotNullWhen(true)] byte[]? raw) => Matches(raw, _ => true);

    public static bool IsCurrent(X509Certificate2 certificate) =>
        certificate.NotBefore.ToUniversalTime() <= DateTime.UtcNow &&
        certificate.NotAfter.ToUniversalTime() > DateTime.UtcNow;

    static bool Matches([NotNullWhen(true)] byte[]? raw, Func<X509Certificate2, bool> isUsable)
    {
        if (raw?.Length is not (> 0 and <= MaximumSize))
            return false;
        try
        {
            using var certificate = X509CertificateLoader.LoadCertificate(raw);
            using var key = certificate.GetECDsaPublicKey();
            return !certificate.HasPrivateKey && certificate.RawData.AsSpan().SequenceEqual(raw) &&
                key?.KeySize == KeyBits && isUsable(certificate);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}

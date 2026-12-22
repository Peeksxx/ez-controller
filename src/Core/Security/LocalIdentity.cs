using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EzController.Core;

public sealed class LocalIdentity : IDisposable
{
    const string FileName = "identity.dpapi";
    const string ServerUsage = "1.3.6.1.5.5.7.3.1";
    const string ClientUsage = "1.3.6.1.5.5.7.3.2";
    const int ValidYears = 10;
    static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    public LocalIdentity(SettingsStore settings)
    {
        var path = Path.Combine(settings.Folder, FileName);
        if (!File.Exists(path))
            Create(settings, path);
        Certificate = Load(path);
        if (Certificate.HasPrivateKey && Certificates.IsCurrent(Certificate))
            return;
        Certificate.Dispose();
        throw new InvalidOperationException("The local device identity is unavailable or expired.");
    }

    public X509Certificate2 Certificate { get; }

    public string Id => DeviceId.Of(Certificate.RawData);

    public void Dispose() => Certificate.Dispose();

    static void Create(SettingsStore settings, string path)
    {
        using var certificate = SelfSigned(settings.Role);
        var plain = certificate.Export(X509ContentType.Pfx);
        try
        {
            settings.Save(FileName, DataProtection.Protect(plain), replace: false);
        }
        catch (IOException) when (File.Exists(path))
        {
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    static X509Certificate2 SelfSigned(string role)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=ez-controller " + role, key, HashAlgorithmName.SHA256);
        var usage = role == Role.Target ? ServerUsage : ClientUsage;
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new(usage) }, false));
        var now = DateTimeOffset.UtcNow;
        return request.CreateSelfSigned(now - ClockSkew, now.AddYears(ValidYears));
    }

    static X509Certificate2 Load(string path)
    {
        var plain = DataProtection.Unprotect(File.ReadAllBytes(path));
        try
        {
            return X509CertificateLoader.LoadPkcs12(plain, (string?)null, X509KeyStorageFlags.UserKeySet);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }
}

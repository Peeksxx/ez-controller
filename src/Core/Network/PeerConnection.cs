using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EzController.Core;

sealed class PeerConnection : IDisposable
{
    static readonly SslApplicationProtocol Protocol = new("ez-controller/2");

    readonly TcpClient socket;
    readonly SslStream stream;

    PeerConnection(TcpClient socket, byte[]? pin)
    {
        this.socket = socket;
        stream = new SslStream(socket.GetStream(), leaveInnerStreamOpen: false,
            (_, certificate, _, _) => IsTrusted(certificate, pin));
    }

    public byte[] PeerCertificate =>
        stream.RemoteCertificate?.GetRawCertData() ?? throw new AuthenticationException("Missing peer certificate.");

    public static async Task<PeerConnection> Dial(LocalIdentity identity, IPAddress address, byte[]? pin,
        TimeSpan limit, CancellationToken stop)
    {
        var route = LanAddress.ForPeer(address);
        var socket = new TcpClient(new IPEndPoint(route.Local, 0)) { NoDelay = true };
        PeerConnection? connection = null;
        try
        {
            using var deadline = stop.WithLimit(limit);
            await socket.ConnectAsync(address, Limits.Port, deadline.Token).ConfigureAwait(false);
            connection = new PeerConnection(socket, pin);
            await connection.stream.AuthenticateAsClientAsync(ClientOptions(identity), deadline.Token).ConfigureAwait(false);
            connection.RequireMutualTls();
            return connection;
        }
        catch
        {
            connection?.Dispose();
            socket.Dispose();
            throw;
        }
    }

    public static async Task<PeerConnection> Accept(TcpClient socket, SslServerAuthenticationOptions options,
        CancellationToken stop)
    {
        var connection = new PeerConnection(socket, pin: null);
        try
        {
            using var deadline = stop.WithLimit(Limits.TlsHandshake);
            await connection.stream.AuthenticateAsServerAsync(options, deadline.Token).ConfigureAwait(false);
            connection.RequireMutualTls();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public static SslServerAuthenticationOptions ServerOptions(LocalIdentity identity) => new()
    {
        EnabledSslProtocols = SslProtocols.Tls13,
        AllowTlsResume = false,
        ServerCertificateContext = SslStreamCertificateContext.Create(identity.Certificate, null, offline: true),
        ClientCertificateRequired = true,
        CertificateChainPolicy = OfflineChain(),
        ApplicationProtocols = [Protocol]
    };

    public Task Write(Envelope message, CancellationToken stop) => Wire.Write(stream, message, stop);

    public Task<Envelope> Read(CancellationToken stop) => Wire.Read(stream, stop);

    public async Task<Envelope> Read(TimeSpan limit, CancellationToken stop)
    {
        using var deadline = stop.WithLimit(limit);
        return await Read(deadline.Token).ConfigureAwait(false);
    }

    public async Task<bool> ReadDecision(CancellationToken stop)
    {
        try
        {
            var reply = await Read(stop).ConfigureAwait(false);
            return reply.Kind == MessageKind.Confirm;
        }
        catch (Exception error) when (Wire.IsConnectionFailure(error))
        {
            return false;
        }
    }

    public void Dispose()
    {
        socket.Dispose();
        stream.Dispose();
    }

    static SslClientAuthenticationOptions ClientOptions(LocalIdentity identity) => new()
    {
        TargetHost = HardwareApproval.RelyingParty,
        EnabledSslProtocols = SslProtocols.Tls13,
        AllowTlsResume = false,
        ClientCertificates = [identity.Certificate],
        LocalCertificateSelectionCallback = (_, _, _, _, _) => identity.Certificate,
        CertificateChainPolicy = OfflineChain(),
        ApplicationProtocols = [Protocol]
    };

    static X509ChainPolicy OfflineChain() =>
        new() { DisableCertificateDownloads = true, RevocationMode = X509RevocationMode.NoCheck };

    static bool IsTrusted(X509Certificate? certificate, byte[]? pin)
    {
        if (certificate is null)
            return false;
        var raw = certificate.GetRawCertData();
        return (pin is null || CryptographicOperations.FixedTimeEquals(raw, pin)) && Certificates.IsAcceptable(raw);
    }

    void RequireMutualTls()
    {
        if (!stream.IsMutuallyAuthenticated || stream.NegotiatedApplicationProtocol != Protocol ||
            stream.SslProtocol != SslProtocols.Tls13 || stream.RemoteCertificate is null)
            throw new AuthenticationException("Mutual TLS authentication failed.");
    }
}

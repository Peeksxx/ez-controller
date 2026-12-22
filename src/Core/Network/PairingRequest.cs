using System.Net;
using System.Security.Cryptography;

namespace EzController.Core;

public sealed class PairingRequest : IDisposable
{
    readonly PeerConnection connection;
    readonly CancellationTokenSource lifetime = new(Limits.Pairing);
    int decided;

    PairingRequest(PeerConnection connection, string code, TargetRecord target)
    {
        this.connection = connection;
        Code = code;
        Target = target;
        PeerDecision = connection.ReadDecision(lifetime.Token);
    }

    public string Code { get; }

    public TargetRecord Target { get; }

    public Task<bool> PeerDecision { get; }

    public static async Task<PairingRequest> Start(LocalIdentity identity, string name, FidoCredential credential,
        IPAddress address, CancellationToken stop)
    {
        var connection = await PeerConnection.Dial(identity, address, null, Limits.Handshake, stop).ConfigureAwait(false);
        try
        {
            var certificate = connection.PeerCertificate;
            var targetId = DeviceId.Of(certificate);
            var request = new Envelope(MessageKind.Pair, Label: name, Credential: credential);
            await connection.Write(request, stop).ConfigureAwait(false);
            var commitment = await ReadCommitment(connection, stop).ConfigureAwait(false);

            var nonce = Nonce.Create();
            await connection.Write(new Envelope(MessageKind.Nonce, Nonce: nonce), stop).ConfigureAwait(false);
            var reveal = await connection.Read(Limits.Handshake, stop).ConfigureAwait(false);
            if (reveal.Kind != MessageKind.Reveal || !Nonce.IsValid(reveal.Nonce) || !Names.IsValid(reveal.Label) ||
                !DisplayRect.IsValidSet(reveal.Displays))
                throw new InvalidDataException("The target sent an invalid pairing reply.");
            var promised = PairingCode.Commit(targetId, identity.Id, reveal.Nonce, reveal.Label);
            if (!CryptographicOperations.FixedTimeEquals(promised, commitment))
                throw new InvalidDataException(
                    "The security check failed. Install the same EZ-Controller version on both computers, then try again.");

            var code = PairingCode.Create(identity.Id, targetId, nonce, reveal.Nonce, credential, name, reveal.Label);
            var target = new TargetRecord(reveal.Label, address.ToString(), certificate, reveal.Displays);
            return new PairingRequest(connection, code, target);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public async Task<bool> Finish(bool accept)
    {
        if (Interlocked.Exchange(ref decided, 1) != 0)
            return false;
        try
        {
            var decision = new Envelope(accept ? MessageKind.Confirm : MessageKind.Deny);
            await connection.Write(decision, lifetime.Token).ConfigureAwait(false);
        }
        catch (Exception error) when (Wire.IsConnectionFailure(error))
        {
            return false;
        }
        return accept && await PeerDecision.ConfigureAwait(false);
    }

    public void Dispose()
    {
        lifetime.Cancel();
        connection.Dispose();
    }

    static async Task<byte[]> ReadCommitment(PeerConnection connection, CancellationToken stop)
    {
        var reply = await connection.Read(Limits.Handshake, stop).ConfigureAwait(false);
        if (reply.Kind == MessageKind.Busy)
            throw new InvalidOperationException("That computer is busy. Try again in a moment.");
        if (reply.Kind != MessageKind.Commit || !Nonce.IsValid(reply.Nonce))
            throw new InvalidDataException("The target did not start pairing.");
        return reply.Nonce;
    }
}

using System.Net;

namespace EzController.Core;

public sealed record FoundTarget(string Name, IPAddress Address, byte[] Certificate, DisplayRect[] Displays)
{
    public string Id => DeviceId.Of(Certificate);
}

public static class Discovery
{
    const int ParallelProbes = 48;

    public static async Task<FoundTarget?> Probe(LocalIdentity identity, IPAddress address, byte[]? pin,
        CancellationToken stop)
    {
        try
        {
            using var connection = await PeerConnection.Dial(identity, address, pin, Limits.Probe, stop).ConfigureAwait(false);
            using var deadline = stop.WithLimit(Limits.Probe);
            await connection.Write(new Envelope(MessageKind.Hello), deadline.Token).ConfigureAwait(false);
            var about = await connection.Read(deadline.Token).ConfigureAwait(false);
            return about.Kind == MessageKind.About && Names.IsValid(about.Label) && DisplayRect.IsValidSet(about.Displays)
                ? new FoundTarget(about.Label, address, connection.PeerCertificate, about.Displays)
                : null;
        }
        catch (Exception error) when (Wire.IsConnectionFailure(error) || error is InvalidOperationException)
        {
            return null;
        }
    }

    public static async Task<FoundTarget[]> Scan(LocalIdentity identity, CancellationToken stop)
    {
        using var gate = new SemaphoreSlim(ParallelProbes);
        var found = await Task.WhenAll(LanAddress.Candidates().Select(ProbeInTurn)).ConfigureAwait(false);
        return found.OfType<FoundTarget>().DistinctBy(target => target.Id).ToArray();

        async Task<FoundTarget?> ProbeInTurn(IPAddress address)
        {
            await gate.WaitAsync(stop).ConfigureAwait(false);
            try
            {
                return await Probe(identity, address, null, stop).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }
    }
}

using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace EzController.Core;

public sealed class TargetServer
{
    const int ConnectionLimit = 8;
    const int ConnectionsPerAddress = 2;
    static readonly TimeSpan ReleaseRetryInterval = TimeSpan.FromMilliseconds(100);
    static readonly TimeSpan FinalReleaseLimit = TimeSpan.FromMilliseconds(750);

    readonly LocalIdentity identity;
    readonly SettingsStore settings;
    readonly IDesktopSeat desktop;
    readonly Action<TargetStatus> status;
    readonly TimeProvider clock;
    readonly TargetPairing pairing;
    readonly PressedInput input;
    readonly SslServerAuthenticationOptions tls;
    readonly List<Client> clients = [];
    int occupied;

    public TargetServer(LocalIdentity identity, SettingsStore settings, IDesktopSeat desktop, Action<TargetStatus> status,
        Func<PairPrompt, CancellationToken, Task<bool>> confirm, TimeProvider? clock = null)
    {
        this.identity = identity;
        this.settings = settings;
        this.desktop = desktop;
        this.status = status;
        this.clock = clock ?? TimeProvider.System;
        pairing = new TargetPairing(identity, settings, desktop, Name, confirm, this.clock);
        input = new PressedInput(desktop);
        tls = PeerConnection.ServerOptions(identity);
    }

    public string Name { get; } = Names.Local;

    bool IsOccupied => Volatile.Read(ref occupied) != 0;

    public async Task Listen(CancellationToken stop)
    {
        using var listener = new TcpListener(IPAddress.Any, Limits.Port) { ExclusiveAddressUse = true };
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stop);
        listener.Start(ConnectionLimit);
        try
        {
            input.Release();
            ReportIdle();
            while (true)
                if (await Accept(listener, lifetime.Token).ConfigureAwait(false) is { } socket)
                    Admit(socket, lifetime);
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
        {
        }
        finally
        {
            lifetime.Cancel();
            listener.Stop();
            await Finish().ConfigureAwait(false);
        }
    }

    static async Task<TcpClient?> Accept(TcpListener listener, CancellationToken stop)
    {
        try
        {
            return await listener.AcceptTcpClientAsync(stop).ConfigureAwait(false);
        }
        catch (SocketException error) when (error.SocketErrorCode == SocketError.ConnectionReset)
        {
            return null;
        }
    }

    void Admit(TcpClient socket, CancellationTokenSource lifetime)
    {
        clients.RemoveAll(client => client.Work.IsCompleted);
        if (socket.Client.RemoteEndPoint is IPEndPoint { Address: var address } && LanAddress.IsNeighbor(address) &&
            clients.Count < ConnectionLimit &&
            clients.Count(client => client.Address.Equals(address)) < ConnectionsPerAddress)
            clients.Add(new Client(address, Serve(socket, lifetime)));
        else
            socket.Dispose();
    }

    async Task Serve(TcpClient socket, CancellationTokenSource lifetime)
    {
        var stop = lifetime.Token;
        var ownsSeat = false;
        try
        {
            using (socket)
            {
                socket.NoDelay = true;
                using var connection = await PeerConnection.Accept(socket, tls, stop).ConfigureAwait(false);
                var request = await connection.Read(Limits.Handshake, stop).ConfigureAwait(false);
                switch (request.Kind)
                {
                    case MessageKind.Hello:
                        var about = new Envelope(MessageKind.About, Label: Name, Displays: desktop.Displays());
                        await connection.Write(about, stop).ConfigureAwait(false);
                        break;
                    case MessageKind.Pair:
                        if (await pairing.TryPair(connection, request, () => IsOccupied, stop).ConfigureAwait(false))
                            ReportIdle();
                        break;
                    case MessageKind.Session when FindTrusted(connection) is null:
                        await connection.Write(new Envelope(MessageKind.Refused), stop).ConfigureAwait(false);
                        break;
                    case MessageKind.Session when Interlocked.CompareExchange(ref occupied, 1, 0) != 0:
                        await connection.Write(new Envelope(MessageKind.Busy), stop).ConfigureAwait(false);
                        break;
                    case MessageKind.Session:
                        ownsSeat = true;
                        pairing.YieldToSession();
                        await RunSession(connection, stop).ConfigureAwait(false);
                        break;
                }
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            if (ownsSeat)
                await FreeSeat(lifetime).ConfigureAwait(false);
        }
    }

    async Task RunSession(PeerConnection connection, CancellationToken stop)
    {
        var pairings = pairing.Completed;
        if (FindTrusted(connection) is not { } controller)
        {
            await connection.Write(new Envelope(MessageKind.Refused), stop).ConfigureAwait(false);
            return;
        }
        controller.Credential.Validate();
        var session = new TargetSession(connection, controller, identity.Id, desktop, input,
            () => pairing.Completed == pairings, status, clock);
        await session.Run(stop).ConfigureAwait(false);
    }

    async Task FreeSeat(CancellationTokenSource lifetime)
    {
        var stop = lifetime.Token;
        try
        {
            if (input.HasHeld)
            {
                status(new TargetStatus(TargetState.Ready, "The laptop disconnected"));
                await WaitForRelease(stop).ConfigureAwait(false);
            }
            if (!stop.IsCancellationRequested)
                ReportIdle();
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        catch
        {
            lifetime.Cancel();
            throw;
        }
        finally
        {
            Volatile.Write(ref occupied, 0);
        }
    }

    async Task Finish()
    {
        await Task.WhenAll(clients.Select(client => client.Work)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        clients.Clear();
        using var deadline = new CancellationTokenSource(FinalReleaseLimit);
        try
        {
            await WaitForRelease(deadline.Token).ConfigureAwait(false);
            status(new TargetStatus(TargetState.Stopped, "Stopped"));
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            status(new TargetStatus(TargetState.Failed, "Windows could not release all held keys or mouse buttons."));
        }
    }

    async Task WaitForRelease(CancellationToken stop)
    {
        while (!input.Release())
            await Task.Delay(ReleaseRetryInterval, stop).ConfigureAwait(false);
    }

    ControllerRecord? FindTrusted(PeerConnection connection)
    {
        var controller = settings.ReadTarget().Controller;
        return controller is not null &&
            CryptographicOperations.FixedTimeEquals(connection.PeerCertificate, controller.Certificate)
                ? controller
                : null;
    }

    void ReportIdle()
    {
        var controller = settings.ReadTarget().Controller;
        status(controller is null
            ? new TargetStatus(TargetState.Waiting, "Waiting for your laptop to pair")
            : new TargetStatus(TargetState.Ready, "Ready for " + controller.Name));
    }

    readonly record struct Client(IPAddress Address, Task Work);
}

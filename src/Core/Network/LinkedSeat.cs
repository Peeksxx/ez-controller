using System.Threading.Channels;

namespace EzController.Core;

public sealed class LinkedSeat : IDisposable
{
    readonly PeerConnection connection;
    readonly TimeProvider clock;
    readonly CancellationTokenSource lifetime = new();
    readonly Channel<Envelope> outgoing = Channel.CreateBounded<Envelope>(new BoundedChannelOptions(Limits.InputBurst)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.Wait
    });

    long approvedAt;
    long lastActivity;
    long? lastNotice;
    double latency;
    bool shared;
    int disposed;

    LinkedSeat(PeerConnection connection, TargetRecord target, byte[] nonce, TimeProvider clock)
    {
        this.connection = connection;
        this.clock = clock;
        Target = target;
        Challenge = new SeatChallenge(target.Id, nonce);
    }

    public TargetRecord Target { get; }

    public SeatChallenge Challenge { get; }

    public DisplayRect[] Displays { get; private set; } = [];

    public double LatencyMs => Volatile.Read(ref latency);

    public bool Closed => lifetime.IsCancellationRequested;

    public bool TimedOut { get; private set; }

    public static async Task<LinkedSeat> Open(LocalIdentity identity, TargetRecord target, CancellationToken stop,
        TimeProvider? clock = null)
    {
        if (!LanAddress.TryParse(target.Address, out var address))
            throw new InvalidDataException("Invalid target address.");
        var connection = await PeerConnection.Dial(identity, address, target.Certificate, Limits.Handshake, stop)
            .ConfigureAwait(false);
        try
        {
            await connection.Write(new Envelope(MessageKind.Session), stop).ConfigureAwait(false);
            var offer = await connection.Read(Limits.Handshake, stop).ConfigureAwait(false);
            if (offer.Kind == MessageKind.Busy)
                throw new InvalidDataException(target.Name + " is already being controlled right now.");
            if (offer.Kind != MessageKind.Challenge || !Nonce.IsValid(offer.Nonce))
                throw new InvalidDataException(target.Name + " no longer trusts this laptop. Forget it and add it again.");
            return new LinkedSeat(connection, target, offer.Nonce, clock ?? TimeProvider.System);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public async Task Approve(SeatChallenge[] seats, FidoProof proof, CancellationToken stop, Func<bool>? canKeepControl)
    {
        shared = seats.Length > 1;
        approvedAt = lastActivity = clock.GetTimestamp();
        using var both = CancellationTokenSource.CreateLinkedTokenSource(stop, lifetime.Token);
        using var deadline = both.Token.WithLimit(Limits.Handshake);
        var approval = new Envelope(MessageKind.Approve, Seats: seats, Proof: proof);
        await connection.Write(approval, deadline.Token).ConfigureAwait(false);
        var reply = await connection.Read(deadline.Token).ConfigureAwait(false);
        if (reply.Kind != MessageKind.Ready || !DisplayRect.IsValidSet(reply.Displays))
            throw new InvalidDataException("The target is locked, unavailable, or sent an invalid display layout.");
        Displays = reply.Displays;
        _ = Run(canKeepControl);
    }

    public bool SendInput(InputEvent input, IReadOnlyList<LinkedSeat> group)
    {
        if (!Send(new Envelope(MessageKind.Input, Input: input)))
            return false;
        if (lastNotice is { } sent && clock.GetElapsedTime(sent) < Limits.ActivityInterval)
            return true;

        lastNotice = clock.GetTimestamp();
        foreach (var peer in group)
            if (peer != this && peer.shared)
                peer.Send(new Envelope(MessageKind.Activity));
        return true;
    }

    public bool Send(Envelope message)
    {
        if (Closed)
            return false;
        if (!outgoing.Writer.TryWrite(message))
        {
            Dispose();
            return false;
        }
        if (message.Kind is not (MessageKind.Ping or MessageKind.Leave))
            Interlocked.Exchange(ref lastActivity, clock.GetTimestamp());
        return true;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
            return;
        lifetime.Cancel();
        outgoing.Writer.TryComplete();
        connection.Dispose();
    }

    async Task Run(Func<bool>? canKeepControl)
    {
        var stop = lifetime.Token;
        try
        {
            var work = new[] { WriteMessages(stop), ReadReplies(stop), KeepAlive(canKeepControl, stop) };
            await Task.WhenAny(work).ConfigureAwait(false);
            Dispose();
            await Task.WhenAll(work).ConfigureAwait(false);
        }
        catch (Exception error) when (Wire.IsConnectionFailure(error))
        {
            Dispose();
        }
    }

    async Task WriteMessages(CancellationToken stop)
    {
        await foreach (var message in outgoing.Reader.ReadAllAsync(stop).ConfigureAwait(false))
            await connection.Write(message, stop).ConfigureAwait(false);
    }

    async Task ReadReplies(CancellationToken stop)
    {
        while (true)
        {
            var reply = await connection.Read(Limits.Heartbeat, stop).ConfigureAwait(false);
            var now = clock.GetTimestamp();
            if (reply.Kind != MessageKind.Pong || reply.Tick <= 0 || reply.Tick > now)
                throw new InvalidDataException("Invalid target heartbeat.");
            Volatile.Write(ref latency, clock.GetElapsedTime(reply.Tick, now).TotalMilliseconds);
        }
    }

    async Task KeepAlive(Func<bool>? canKeepControl, CancellationToken stop)
    {
        using var ticks = new PeriodicTimer(Limits.HeartbeatInterval);
        while (await ticks.WaitForNextTickAsync(stop).ConfigureAwait(false))
        {
            TimedOut = clock.GetElapsedTime(approvedAt) >= Limits.Session ||
                clock.GetElapsedTime(Interlocked.Read(ref lastActivity)) >= Limits.Idle;
            if (TimedOut || canKeepControl?.Invoke() == false ||
                !Send(new Envelope(MessageKind.Ping, Tick: clock.GetTimestamp())))
                return;
        }
    }
}

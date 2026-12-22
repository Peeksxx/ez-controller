using System.Security.Cryptography;

namespace EzController.Core;

sealed class TargetSession(PeerConnection connection, ControllerRecord controller, string targetId, IDesktopSeat desktop,
    PressedInput input, Func<bool> isTrusted, Action<TargetStatus> status, TimeProvider clock)
{
    static readonly TimeSpan WatchInterval = TimeSpan.FromMilliseconds(50);

    readonly long revision = desktop.Revision;
    readonly InputRate rate = new();
    DisplayRect[] displays = [];
    long startedAt;
    long lastActivity;
    bool active;
    bool shared;

    bool CanContinue => desktop.Available && desktop.Revision == revision && isTrusted();

    bool IsExpired => clock.GetElapsedTime(lastActivity) >= Limits.Idle || clock.GetElapsedTime(startedAt) >= Limits.Session;

    public async Task Run(CancellationToken stop)
    {
        if (!CanContinue || !input.Release())
            throw new IOException("The desktop has not released input from the previous session.");

        using var session = CancellationTokenSource.CreateLinkedTokenSource(stop);
        using var watch = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
        var watchdog = Watch(session, watch.Token);
        try
        {
            await Authorize(session.Token).ConfigureAwait(false);
            if (CanContinue)
                await Serve(session.Token).ConfigureAwait(false);
        }
        finally
        {
            desktop.ShowOverlay(null);
            desktop.Leave();
            try
            {
                watch.Cancel();
                await watchdog.ConfigureAwait(false);
            }
            finally
            {
                input.Release();
            }
        }
    }

    async Task Authorize(CancellationToken stop)
    {
        using var deadline = stop.WithLimit(Limits.Approval);
        var nonce = Nonce.Create();
        await connection.Write(new Envelope(MessageKind.Challenge, Nonce: nonce), deadline.Token).ConfigureAwait(false);
        var request = await connection.Read(deadline.Token).ConfigureAwait(false);
        if (request.Kind != MessageKind.Approve || request.Seats is null || request.Proof is null)
            throw new InvalidDataException("Expected hardware-key approval.");
        var challenge = HardwareApproval.Challenge(controller.Id, request.Seats);
        if (!request.Seats.Any(seat => seat.Receiver == targetId && CryptographicOperations.FixedTimeEquals(seat.Nonce, nonce)))
            throw new InvalidDataException("The approval is for a different connection.");
        HardwareApproval.Verify(controller.Credential, request.Proof, challenge);
        shared = request.Seats.Length > 1;
    }

    async Task Serve(CancellationToken stop)
    {
        displays = desktop.Displays();
        if (!DisplayRect.IsValidSet(displays))
            throw new InvalidDataException("Display layout is unsupported.");
        startedAt = lastActivity = clock.GetTimestamp();
        ReportConnected();
        await connection.Write(new Envelope(MessageKind.Ready, Displays: displays), stop).ConfigureAwait(false);

        while (true)
        {
            using var packet = stop.WithLimit(input.HasHeld ? Limits.HeldInput : Limits.Heartbeat);
            var message = await connection.Read(packet.Token).ConfigureAwait(false);
            if (!CanContinue || packet.IsCancellationRequested || !rate.Accept() || IsExpired)
                return;
            if (message.Kind == MessageKind.Ping)
                await connection.Write(new Envelope(MessageKind.Pong, Tick: message.Tick), packet.Token).ConfigureAwait(false);
            else if (message.Kind == MessageKind.Leave && active)
            {
                if (!TryLeave())
                    return;
            }
            else
                Handle(message);
        }
    }

    void Handle(Envelope message)
    {
        switch (message.Kind)
        {
            case MessageKind.Activity when shared && !active && message.Input is null:
                break;
            case MessageKind.Enter when !active:
                active = true;
                status(new TargetStatus(TargetState.Controlled, "Controlled by " + controller.Name));
                break;
            case MessageKind.Input when active && message.Input is not null:
                input.Apply(message.Input, displays);
                break;
            case MessageKind.Overlay when active && message.Overlay is null or { IsValid: true }:
                desktop.ShowOverlay(message.Overlay);
                break;
            default:
                throw new InvalidDataException("Message is not allowed in this session state.");
        }
        lastActivity = clock.GetTimestamp();
    }

    bool TryLeave()
    {
        desktop.ShowOverlay(null);
        desktop.Leave();
        if (!input.Release())
            return false;
        active = false;
        ReportConnected();
        return true;
    }

    void ReportConnected() => status(new TargetStatus(TargetState.Approved, "Connected to " + controller.Name));

    async Task Watch(CancellationTokenSource session, CancellationToken stop)
    {
        using var ticks = new PeriodicTimer(WatchInterval);
        try
        {
            while (await ticks.WaitForNextTickAsync(stop).ConfigureAwait(false))
            {
                if (CanContinue)
                    continue;
                session.Cancel();
                return;
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        catch
        {
            session.Cancel();
            throw;
        }
    }
}

namespace EzController.Core;

sealed class TargetPairing(LocalIdentity identity, SettingsStore settings, IDesktopSeat desktop, string name,
    Func<PairPrompt, CancellationToken, Task<bool>> confirm, TimeProvider clock)
{
    readonly PairingCooldown cooldown = new(clock);
    readonly Lock gate = new();
    CancellationTokenSource? attempt;
    int completed;

    public int Completed => Volatile.Read(ref completed);

    public void YieldToSession()
    {
        lock (gate)
            _ = attempt?.CancelAsync();
    }

    public async Task<bool> TryPair(PeerConnection connection, Envelope request, Func<bool> isOccupied, CancellationToken stop)
    {
        if (!Names.IsValid(request.Label) || request.Credential is null)
            throw new InvalidDataException("Invalid pairing request.");
        request.Credential.Validate();
        using var deadline = stop.WithLimit(Limits.Pairing);
        if (!TryBegin(deadline, isOccupied))
        {
            await connection.Write(new Envelope(MessageKind.Busy), stop).ConfigureAwait(false);
            return false;
        }
        try
        {
            var controller = new ControllerRecord(request.Label, connection.PeerCertificate, request.Credential);
            if (!await Agree(connection, controller, deadline.Token).ConfigureAwait(false))
                return false;
            Trust(controller, deadline.Token);
            await Announce(connection, MessageKind.Confirm, deadline.Token).ConfigureAwait(false);
            return true;
        }
        finally
        {
            lock (gate)
                attempt = null;
        }
    }

    bool TryBegin(CancellationTokenSource deadline, Func<bool> isOccupied)
    {
        lock (gate)
        {
            if (attempt is not null || isOccupied() || !desktop.Available || cooldown.IsActive)
                return false;
            attempt = deadline;
            return true;
        }
    }

    void Trust(ControllerRecord controller, CancellationToken stop)
    {
        lock (gate)
        {
            stop.ThrowIfCancellationRequested();
            settings.WriteTarget(new TargetSettings(controller));
            Interlocked.Increment(ref completed);
        }
    }

    async Task<bool> Agree(PeerConnection connection, ControllerRecord controller, CancellationToken stop)
    {
        var code = await ExchangeNonces(connection, controller, stop).ConfigureAwait(false);
        var peerDecision = connection.ReadDecision(stop);
        if (await Ask(controller, code, peerDecision, stop).ConfigureAwait(false))
        {
            if (await peerDecision.ConfigureAwait(false))
                return true;
            cooldown.Start(cancelledByLaptop: true);
            return false;
        }
        var cancelledByLaptop = !stop.IsCancellationRequested && peerDecision.IsCompleted &&
            !await peerDecision.ConfigureAwait(false);
        cooldown.Start(cancelledByLaptop);
        await Announce(connection, MessageKind.Deny, stop).ConfigureAwait(false);
        return false;
    }

    static async Task Announce(PeerConnection connection, string decision, CancellationToken stop)
    {
        try
        {
            await connection.Write(new Envelope(decision), stop).ConfigureAwait(false);
        }
        catch (Exception error) when (Wire.IsConnectionFailure(error))
        {
        }
    }

    async Task<string> ExchangeNonces(PeerConnection connection, ControllerRecord controller, CancellationToken stop)
    {
        var nonce = Nonce.Create();
        var commitment = PairingCode.Commit(identity.Id, controller.Id, nonce, name);
        await connection.Write(new Envelope(MessageKind.Commit, Nonce: commitment), stop).ConfigureAwait(false);
        var offer = await connection.Read(Limits.Handshake, stop).ConfigureAwait(false);
        if (offer.Kind != MessageKind.Nonce || !Nonce.IsValid(offer.Nonce))
            throw new InvalidDataException("Invalid pairing nonce.");
        var reveal = new Envelope(MessageKind.Reveal, Nonce: nonce, Label: name, Displays: desktop.Displays());
        await connection.Write(reveal, stop).ConfigureAwait(false);
        return PairingCode.Create(controller.Id, identity.Id, offer.Nonce, nonce, controller.Credential,
            controller.Name, name);
    }

    async Task<bool> Ask(ControllerRecord controller, string code, Task<bool> peerDecision, CancellationToken stop)
    {
        var existing = settings.ReadTarget().Controller;
        var isSameLaptop = existing?.Id == controller.Id;
        var replaces = isSameLaptop ? null : existing?.Name;
        var keyChanged = isSameLaptop && !existing!.Credential.IsSameKey(controller.Credential);
        try
        {
            var prompt = new PairPrompt(controller.Name, controller.Credential, code, replaces, keyChanged, peerDecision);
            return await confirm(prompt, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}

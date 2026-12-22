using EzController.Core;

namespace EzController.App;

sealed partial class ControllerWindow
{
    void OnPulse()
    {
        control.Tick();
        if (links.Count == 0)
            return;
        if (!NativeDesktop.IsOnConsole)
            Disconnect("Disconnected because this laptop locked or switched desktops.");
        else
            RemoveClosedSeats();
    }

    void OnReleased(string? reason)
    {
        if (IsDisposed || isClosed)
            return;
        Activate();
        Say(reason, reason is not null);
    }

    void RemoveClosedSeats()
    {
        foreach (var seat in links.Where(link => link.Closed).ToArray())
        {
            links.Remove(seat);
            seat.Dispose();
            var reason = seat.Target.Name + (seat.TimedOut
                ? " disconnected because the session reached its time limit. Connect again to continue."
                : " disconnected. Connect again to continue.");
            control.Forget(seat, reason);
            if (!control.IsActive)
                Say(reason, true);
        }
    }

    async Task TakeControl(int slot, int display)
    {
        if (control.IsActive || pending is not null || slot >= desk.Targets.Length || desk.Credential is null)
            return;
        var target = desk.Targets[slot];
        var seat = FindSeat(target) ?? await Connect(target);
        if (seat is null)
            return;
        if (await HeldInput.WaitForRelease() is { } held)
        {
            Say("Windows still sees " + held + " held down. Let go of all keys and mouse buttons, then try again.", true);
            return;
        }
        if (isClosed || control.IsActive || seat.Closed)
            return;
        Say(null);
        if (control.Start(seat, display, Screen.FromControl(this).Bounds) is { } problem)
            Say(problem, true);
    }

    async Task<LinkedSeat?> Connect(TargetRecord wanted)
    {
        using var attempt = new CancellationTokenSource();
        var opened = new List<LinkedSeat>();
        pending = attempt;
        busyId = wanted.Id;
        try
        {
            Say("Reaching " + wanted.Name);
            await OpenSeats(wanted, opened, attempt.Token);
            await Approve(wanted, opened, attempt.Token);
            return Adopt(wanted, opened);
        }
        catch (Exception error)
        {
            foreach (var seat in opened)
                seat.Dispose();
            if (!attempt.IsCancellationRequested)
                Say(ErrorText.Describe(error), true);
            return null;
        }
        finally
        {
            pending = null;
            busyId = null;
            RefreshView();
        }
    }

    async Task OpenSeats(TargetRecord wanted, List<LinkedSeat> opened, CancellationToken stop)
    {
        var identity = Identity;
        var attempts = desk.Targets
            .Where(target => FindSeat(target) is null && (target.Id == wanted.Id || online.GetValueOrDefault(target.Id)))
            .Select(target => (Target: target, Opening: LinkedSeat.Open(identity, target, stop))).ToArray();
        Exception? failure = null;
        foreach (var (target, opening) in attempts)
        {
            try
            {
                opened.Add(await opening);
            }
            catch (Exception error)
            {
                online[target.Id] = false;
                if (target.Id == wanted.Id)
                    failure = error;
            }
        }
        stop.ThrowIfCancellationRequested();
        if (failure is null)
            return;
        if (failure is InvalidDataException)
            throw failure;

        Say("Looking for " + wanted.Name + " on the network");
        await Search();
        stop.ThrowIfCancellationRequested();
        if (!online.GetValueOrDefault(wanted.Id) || desk.Targets.FirstOrDefault(target => target.Id == wanted.Id) is not { } moved)
            throw new InvalidOperationException(
                wanted.Name + " is not answering. Check that it is on, unlocked and running EZ-Controller.");
        opened.Add(await LinkedSeat.Open(identity, moved, stop));
    }

    async Task Approve(TargetRecord wanted, List<LinkedSeat> opened, CancellationToken stop)
    {
        var challenges = opened.Select(seat => seat.Challenge).OrderBy(seat => seat.Receiver, StringComparer.Ordinal).ToArray();
        Say("Enter your YubiKey PIN, then touch the key to approve " +
            string.Join(", ", opened.Select(seat => seat.Target.Name)) + ".");
        var window = Handle;
        var credential = desk.Credential!;
        var challenge = HardwareApproval.Challenge(Identity.Id, challenges);
        var proof = await Task.Run(() => SecurityKey.Approve(window, credential, challenge), stop);
        stop.ThrowIfCancellationRequested();
        foreach (var seat in opened)
        {
            try
            {
                await seat.Approve(challenges, proof, stop, control.CanHoldSession);
            }
            catch (Exception) when (seat.Target.Id != wanted.Id)
            {
                seat.Dispose();
            }
        }
        stop.ThrowIfCancellationRequested();
    }

    LinkedSeat? Adopt(TargetRecord wanted, List<LinkedSeat> opened)
    {
        foreach (var seat in opened.Where(seat => desk.Targets.All(target => target.Id != seat.Target.Id)))
            seat.Dispose();
        var ready = opened.Where(seat => !seat.Closed).ToArray();
        links.AddRange(ready);
        foreach (var seat in ready)
        {
            online[seat.Target.Id] = true;
            Remember(seat.Target.Id, null, seat.Displays);
        }
        var chosen = ready.FirstOrDefault(seat => seat.Target.Id == wanted.Id);
        if (chosen is null)
            Say(wanted.Name + " disconnected. Connect again to continue.", true);
        else
            Say(null);
        return chosen;
    }

    void Disconnect(string? reason)
    {
        pending?.Cancel();
        control.Release(reason);
        foreach (var seat in links)
            seat.Dispose();
        links.Clear();
        if (reason is not null)
            Say(reason, true);
    }
}

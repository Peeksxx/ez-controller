using EzController.Core;

namespace EzController.App;

sealed partial class ControllerWindow
{
    static readonly TimeSpan ProbeInterval = TimeSpan.FromSeconds(4);

    Computer[] Computers() => desk.Targets
        .Select((target, slot) => new Computer(slot, target, FindSeat(target), online.GetValueOrDefault(target.Id))).ToArray();

    LinkedSeat? FindSeat(TargetRecord target) =>
        links.FirstOrDefault(link => link.Target.Id == target.Id && !link.Closed);

    void AddComputer()
    {
        if (desk.Credential is null || pending is not null)
            return;
        using var window = new AddWindow(Identity, desk.Credential, desk.Targets);
        if (window.ShowDialog(this) != DialogResult.OK || window.Result is not { } added)
            return;
        var targets = desk.Targets.ToList();
        var slot = targets.FindIndex(saved => saved.Id == added.Id);
        if (slot >= 0)
            targets[slot] = added;
        else
            targets.Add(added);
        online[added.Id] = true;
        message = null;
        Save(desk with { Targets = targets.ToArray() });
    }

    void Reorder(int slot, int direction)
    {
        var other = slot + direction;
        if (other < 0 || other >= desk.Targets.Length)
            return;
        var targets = desk.Targets.ToArray();
        (targets[slot], targets[other]) = (targets[other], targets[slot]);
        Save(desk with { Targets = targets });
    }

    void Forget(Computer computer)
    {
        if (!ConfirmWindow.Ask(this, "Forget " + computer.Name + "?",
            "You will need to compare a new code on both screens to add it again.", "Forget"))
            return;
        if (FindSeat(computer.Target) is { } seat)
        {
            links.Remove(seat);
            seat.Dispose();
        }
        Save(desk with { Targets = desk.Targets.Where(target => target.Id != computer.Target.Id).ToArray() });
    }

    void Remember(string id, string? address, DisplayRect[] displays)
    {
        var slot = Array.FindIndex(desk.Targets, target => target.Id == id);
        if (slot < 0)
            return;
        var saved = desk.Targets[slot];
        var isSameAddress = address is null || address == saved.Address;
        if (isSameAddress && displays.SequenceEqual(saved.Displays))
            return;
        var targets = desk.Targets.ToArray();
        targets[slot] = saved with { Address = address ?? saved.Address, Displays = displays };
        Save(desk with { Targets = targets });
    }

    async Task SearchNetwork()
    {
        Say("Searching the network");
        await Search();
        Say(null);
    }

    async Task Search()
    {
        var found = await Discovery.Scan(Identity, closing.Token);
        if (isClosed)
            return;
        foreach (var target in found.Where(target => desk.Targets.Any(saved => saved.Id == target.Id)))
        {
            online[target.Id] = true;
            Remember(target.Id, target.Address.ToString(), target.Displays);
        }
    }

    async Task WatchNetwork()
    {
        while (!closing.IsCancellationRequested)
        {
            if (!control.IsActive && pending is null && desk.Targets.Length != 0 && WindowState != FormWindowState.Minimized)
                await ProbeComputers();
            await Task.Delay(ProbeInterval, closing.Token);
        }
    }

    async Task ProbeComputers()
    {
        try
        {
            var identity = Identity;
            var answers = await Task.WhenAll(desk.Targets.Where(target => FindSeat(target) is null)
                .Select(target => UpdateStatus(identity, target)));
            if (isClosed || hasSearched || answers.All(isOnline => isOnline))
                return;
            hasSearched = true;
            await Search();
            RefreshView();
        }
        catch (Exception error) when (!closing.IsCancellationRequested)
        {
            Say(ErrorText.Describe(error), true);
        }
    }

    async Task<bool> UpdateStatus(LocalIdentity identity, TargetRecord target)
    {
        LanAddress.TryParse(target.Address, out var address);
        var found = await Discovery.Probe(identity, address, target.Certificate, closing.Token);
        if (isClosed)
            return false;
        online[target.Id] = found is not null;
        if (found is not null)
            Remember(target.Id, null, found.Displays);
        RefreshView();
        return found is not null;
    }
}

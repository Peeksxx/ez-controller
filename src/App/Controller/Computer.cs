using EzController.Core;

namespace EzController.App;

sealed record Computer(int Slot, TargetRecord Target, LinkedSeat? Seat, bool IsOnline)
{
    public int Number => Slot + 1;

    public string Name => Target.Name;

    public bool IsReachable => Seat is not null || IsOnline;

    public DisplayRect[] Displays => Seat?.Displays ?? Target.Displays;

    public StatusCell Status => Seat is not null ? new StatusCell(Tone.Good, "Connected")
        : IsOnline ? new StatusCell(Tone.Accent, "Online")
        : new StatusCell(Tone.Muted, "Offline");

    public KeysCell Shortcut => new("Ctrl", "Alt", Number.ToString());
}

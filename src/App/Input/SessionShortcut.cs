using EzController.Core;

namespace EzController.App;

enum KeyRoute
{
    Remote,
    Ignore,
    Release,
    Switch
}

sealed class SessionShortcut
{
    static readonly (int ScanCode, int VirtualKey)[] Modifiers =
    [
        (ScanCodes.LeftControl, VirtualKeys.LeftControl),
        (ScanCodes.RightControl, VirtualKeys.RightControl),
        (ScanCodes.LeftShift, VirtualKeys.LeftShift),
        (ScanCodes.RightShift, VirtualKeys.RightShift),
        (ScanCodes.LeftAlt, VirtualKeys.LeftAlt),
        (ScanCodes.RightAlt, VirtualKeys.RightAlt),
        (ScanCodes.LeftWindows, VirtualKeys.LeftWindows),
        (ScanCodes.RightWindows, VirtualKeys.RightWindows)
    ];

    readonly HashSet<int> held = [];

    bool HasControl => held.Contains(ScanCodes.LeftControl) || held.Contains(ScanCodes.RightControl);

    bool HasAlt => held.Contains(ScanCodes.LeftAlt) || held.Contains(ScanCodes.RightAlt);

    public void Reset(Func<int, bool> isDown)
    {
        held.Clear();
        foreach (var (scanCode, virtualKey) in Modifiers)
            if (isDown(virtualKey))
                held.Add(scanCode);
    }

    public KeyRoute Route(KeyEvent key, out int slot)
    {
        slot = -1;
        if (key.IsInjected)
            return KeyRoute.Ignore;
        if (ScanCodes.IsModifier(key.ScanCode) && !key.IsAltGrControl)
            Track(key);
        if (!key.IsDown)
            return KeyRoute.Remote;
        if (key.VirtualKey == VirtualKeys.Escape && HasControl && held.All(IsControl))
            return KeyRoute.Release;
        if (key.VirtualKey is >= VirtualKeys.Digit1 and <= VirtualKeys.Digit9 && HasControl && HasAlt &&
            held.All(code => IsControl(code) || IsAlt(code)))
        {
            slot = (int)key.VirtualKey - VirtualKeys.Digit1;
            return KeyRoute.Switch;
        }
        return KeyRoute.Remote;
    }

    void Track(KeyEvent key)
    {
        if (key.IsDown)
            held.Add(key.ScanCode);
        else
            held.Remove(key.ScanCode);
    }

    static bool IsControl(int scanCode) => scanCode is ScanCodes.LeftControl or ScanCodes.RightControl;

    static bool IsAlt(int scanCode) => scanCode is ScanCodes.LeftAlt or ScanCodes.RightAlt;
}

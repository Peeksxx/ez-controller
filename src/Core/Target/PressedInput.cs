namespace EzController.Core;

sealed class PressedInput(IDesktopSeat desktop)
{
    readonly HashSet<int> keys = [];
    readonly HashSet<int> buttons = [];

    public bool HasHeld => keys.Count != 0 || buttons.Count != 0;

    public void Apply(InputEvent input, DisplayRect[] displays)
    {
        switch (input.Kind)
        {
            case InputKind.Move when displays.Any(display => display.Contains(input.A, input.B)):
                desktop.Move(input.A, input.B);
                break;
            case InputKind.Key when ScanCodes.IsSupported(input.A):
                Change(keys, desktop.Key, input.A, input.Down, repeats: true);
                break;
            case InputKind.Button when input.A is >= 1 and <= Limits.MouseButtons:
                Change(buttons, desktop.Button, input.A, input.Down, repeats: false);
                break;
            case InputKind.Scroll when IsScroll(input.A) && IsScroll(input.B):
                desktop.Scroll(input.A, input.B);
                break;
            default:
                throw new InvalidDataException("Input event is outside the supported range.");
        }
    }

    public bool Release()
    {
        if (!HasHeld || !desktop.Available)
            return !HasHeld;
        foreach (var button in buttons.ToArray())
            TryRelease(buttons, desktop.Button, button);
        foreach (var key in keys.OrderBy(ScanCodes.IsModifier).ToArray())
            TryRelease(keys, desktop.Key, key);
        return !HasHeld;
    }

    static bool IsScroll(int steps) => steps is >= -Limits.ScrollSteps and <= Limits.ScrollSteps;

    static void Change(HashSet<int> held, Action<int, bool> send, int value, bool down, bool repeats)
    {
        if (down)
        {
            if (held.Contains(value) && !repeats)
                return;
            send(value, true);
            held.Add(value);
        }
        else if (held.Contains(value))
        {
            send(value, false);
            held.Remove(value);
        }
    }

    static void TryRelease(HashSet<int> held, Action<int, bool> send, int value)
    {
        try
        {
            send(value, false);
            held.Remove(value);
        }
        catch (Exception)
        {
        }
    }
}

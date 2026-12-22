using EzController.Core;

namespace EzController.App;

sealed class WindowsSeat(Action<OverlayState?> showOverlay) : IDesktopSeat
{
    readonly PointerVisibility pointer = new();
    volatile bool paused;
    long revision;

    public bool Available => !paused && NativeDesktop.IsOnConsole;

    public long Revision => Interlocked.Read(ref revision);

    public void Pause()
    {
        paused = true;
        Interrupt();
    }

    public void Resume() => paused = false;

    public void Interrupt() => Interlocked.Increment(ref revision);

    public DisplayRect[] Displays() => Screen.AllScreens.Select(screen => screen.Bounds)
        .Select(bounds => new DisplayRect(bounds.X, bounds.Y, bounds.Width, bounds.Height)).ToArray();

    public void Move(int x, int y)
    {
        RequireDesktop();
        var desktop = SystemInformation.VirtualScreen;
        if (!desktop.Contains(x, y))
            throw new IOException("The requested point is outside the Windows desktop.");
        NativeInput.Move(x, y, desktop);
        pointer.Force();
    }

    public void Key(int scanCode, bool down)
    {
        RequireDesktop();
        NativeInput.Key(scanCode, down);
    }

    public void Button(int button, bool down)
    {
        RequireDesktop();
        NativeInput.Button(button, down);
    }

    public void Scroll(int vertical, int horizontal)
    {
        RequireDesktop();
        if (vertical != 0)
            NativeInput.ScrollVertical(vertical);
        if (horizontal != 0)
            NativeInput.ScrollHorizontal(horizontal);
    }

    public void ShowOverlay(OverlayState? state) => showOverlay(state);

    public void Leave() => pointer.Restore();

    void RequireDesktop()
    {
        if (!Available)
            throw new IOException("The Windows desktop is unavailable.");
    }
}

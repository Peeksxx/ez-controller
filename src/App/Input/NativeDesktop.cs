using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EzController.App;

static unsafe class NativeDesktop
{
    const uint ReadObjects = 1;
    const int ObjectName = 2;
    const int NameCapacity = 128;
    const uint HardwareOrigin = 1;
    const uint SystemOrigin = 4;

    static readonly uint OwnSession = (uint)Process.GetCurrentProcess().SessionId;

    public static bool HasConsole => WTSGetActiveConsoleSessionId() == OwnSession;

    public static bool IsOnConsole => HasConsole && IsDefaultDesktop();

    public static bool IsDeviceInput =>
        GetCurrentInputMessageSource(out var source) && source.Origin is HardwareOrigin or SystemOrigin;

    public static bool HasForeground(nint window) => GetForegroundWindow() == window;

    public static bool CanCapture(nint window) => HasForeground(window) && IsOnConsole;

    public static bool IsKeyDown(int virtualKey) => GetAsyncKeyState(virtualKey) < 0;

    public static bool CaptureMouse(nint window)
    {
        SetCapture(window);
        return OwnsMouse(window);
    }

    public static bool OwnsMouse(nint window) => GetCapture() == window;

    public static void ReleaseMouse(nint window)
    {
        if (OwnsMouse(window))
            ReleaseCapture();
    }

    public static bool MovePointer(Point position) => SetCursorPos(position.X, position.Y);

    public static bool Confine(Rectangle bounds)
    {
        var edges = Edges.From(bounds);
        return ClipCursor(&edges);
    }

    public static bool IsConfined(Rectangle bounds) => GetClipCursor(out var edges) && edges == Edges.From(bounds);

    public static bool Unconfine(Rectangle bounds) =>
        GetClipCursor(out var edges) && (edges != Edges.From(bounds) || ClipCursor(null));

    public static bool WatchSession(nint window) => WTSRegisterSessionNotification(window, 0);

    public static void UnwatchSession(nint window) => WTSUnRegisterSessionNotification(window);

    static bool IsDefaultDesktop()
    {
        var desktop = OpenInputDesktop(0, false, ReadObjects);
        if (desktop == 0)
            return false;
        try
        {
            var name = stackalloc char[NameCapacity];
            const uint size = NameCapacity * sizeof(char);
            return GetUserObjectInformationW(desktop, ObjectName, name, size, out var length) &&
                length is >= sizeof(char) and <= size &&
                new ReadOnlySpan<char>(name, (int)length / sizeof(char)).TrimEnd('\0').SequenceEqual("Default");
        }
        finally
        {
            CloseDesktop(desktop);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    record struct Edges(int Left, int Top, int Right, int Bottom)
    {
        public static Edges From(Rectangle bounds) => new(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct InputSource
    {
        public uint Device;
        public uint Origin;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool GetCurrentInputMessageSource(out InputSource source);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern nint SetCapture(nint window);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern nint GetCapture();

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool ReleaseCapture();

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool ClipCursor(Edges* bounds);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool GetClipCursor(out Edges bounds);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern nint GetForegroundWindow();

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern nint OpenInputDesktop(uint flags, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint access);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool CloseDesktop(nint desktop);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool GetUserObjectInformationW(nint handle, int index, void* data, uint size, out uint length);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", ExactSpelling = true)]
    static extern bool WTSRegisterSessionNotification(nint window, uint flags);

    [DllImport("wtsapi32.dll", ExactSpelling = true)]
    static extern bool WTSUnRegisterSessionNotification(nint window);
}

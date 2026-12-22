using System.Runtime.InteropServices;

namespace EzController.App;

sealed unsafe class PointerVisibility
{
    const uint ReadMouseKeys = 0x0036;
    const uint WriteMouseKeys = 0x0037;
    const uint MouseKeysOn = 0x1;
    const uint MouseKeysAvailable = 0x2;
    const uint CursorShowing = 0x1;
    const uint CursorSuppressed = 0x2;

    readonly Lock gate = new();
    MouseKeys? original;

    public void Force()
    {
        lock (gate)
        {
            if (original is not null || IsShowing())
                return;
            var keys = new MouseKeys { Size = (uint)sizeof(MouseKeys) };
            if (!SystemParametersInfoW(ReadMouseKeys, keys.Size, &keys, 0))
                return;
            var saved = keys;
            keys.Flags |= MouseKeysOn | MouseKeysAvailable;
            if (SystemParametersInfoW(WriteMouseKeys, keys.Size, &keys, 0))
                original = saved;
        }
    }

    public void Restore()
    {
        lock (gate)
        {
            if (original is not { } saved)
                return;
            if (SystemParametersInfoW(WriteMouseKeys, saved.Size, &saved, 0))
                original = null;
        }
    }

    static bool IsShowing()
    {
        var info = new CursorInfo { Size = (uint)sizeof(CursorInfo) };
        return !GetCursorInfo(ref info) || (info.Flags & CursorShowing) != 0 && (info.Flags & CursorSuppressed) == 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MouseKeys
    {
        public uint Size;
        public uint Flags;
        public uint MaximumSpeed;
        public uint TimeToMaximumSpeed;
        public uint ControlSpeed;
        public uint Reserved1;
        public uint Reserved2;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct CursorInfo
    {
        public uint Size;
        public uint Flags;
        public nint Cursor;
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool GetCursorInfo(ref CursorInfo info);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool SystemParametersInfoW(uint action, uint parameter, void* value, uint flags);
}

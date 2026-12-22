using System.Runtime.InteropServices;

namespace EzController.App;

sealed class KeyboardHook(Func<KeyEvent, bool> handle) : IDisposable
{
    const int LowLevelKeyboard = 13;

    HookProcedure? callback;
    nint hook;
    nint window;

    public bool Start(nint owner)
    {
        Dispose();
        window = owner;
        callback ??= Dispatch;
        hook = SetWindowsHookExW(LowLevelKeyboard, callback, GetModuleHandleW(null), 0);
        return hook != 0;
    }

    public void Dispose()
    {
        window = 0;
        if (hook != 0)
            UnhookWindowsHookEx(hook);
        hook = 0;
    }

    nint Dispatch(int code, nint message, nint data)
    {
        if (code == 0 && window != 0 && NativeDesktop.HasForeground(window))
        {
            var key = Marshal.PtrToStructure<HookKey>(data);
            if (handle(new KeyEvent(key.VirtualKey, key.Scan, key.Flags)))
                return 1;
        }
        return CallNextHookEx(0, code, message, data);
    }

    delegate nint HookProcedure(int code, nint message, nint data);

    [StructLayout(LayoutKind.Sequential)]
    struct HookKey
    {
        public uint VirtualKey;
        public uint Scan;
        public uint Flags;
        public uint Time;
        public nuint Extra;
    }

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    static extern nint SetWindowsHookExW(int kind, HookProcedure callback, nint module, uint thread);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern nint GetModuleHandleW(string? name);
}

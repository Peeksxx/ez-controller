using System.Runtime.InteropServices;
using EzController.Core;

namespace EzController.App;

static unsafe class NativeInput
{
    const uint KeyboardInput = 1;
    const uint ExtendedKey = 0x01;
    const uint KeyRelease = 0x02;
    const uint UseScanCode = 0x08;
    const uint MoveFlag = 0x0001;
    const uint VerticalWheel = 0x0800;
    const uint HorizontalWheel = 0x1000;
    const uint WholeDesktop = 0x4000;
    const uint AbsolutePosition = 0x8000;
    const int FirstExtraButton = 4;
    const int FirstExtendedScanCode = 0x100;
    const int WheelStep = 120;
    const int AxisRange = 65536;

    static readonly (uint Down, uint Up)[] ButtonFlags =
        [(0x0002, 0x0004), (0x0008, 0x0010), (0x0020, 0x0040), (0x0080, 0x0100), (0x0080, 0x0100)];

    public static void Move(int x, int y, Rectangle desktop) => Send(new Mouse
    {
        X = NormalizeAxis(x, desktop.Left, desktop.Width),
        Y = NormalizeAxis(y, desktop.Top, desktop.Height),
        Flags = MoveFlag | WholeDesktop | AbsolutePosition
    });

    public static void Button(int button, bool down)
    {
        var (press, release) = ButtonFlags[button - 1];
        Send(new Mouse
        {
            Flags = down ? press : release,
            Data = button >= FirstExtraButton ? button - FirstExtraButton + 1 : 0
        });
    }

    public static void ScrollVertical(int steps) => Send(new Mouse { Flags = VerticalWheel, Data = steps * WheelStep });

    public static void ScrollHorizontal(int steps) => Send(new Mouse { Flags = HorizontalWheel, Data = steps * WheelStep });

    public static void Key(int scanCode, bool down)
    {
        var release = down ? 0 : KeyRelease;
        Send(new Input
        {
            Type = KeyboardInput,
            Data = new InputData
            {
                Keyboard = scanCode == ScanCodes.Pause
                    ? new Keyboard { VirtualKey = VirtualKeys.Pause, Flags = release }
                    : new Keyboard
                    {
                        Scan = (ushort)(scanCode & 0xff),
                        Flags = UseScanCode | release | (scanCode >= FirstExtendedScanCode ? ExtendedKey : 0)
                    }
            }
        });
    }

    static int NormalizeAxis(int position, int origin, int length)
    {
        var scaled = (((long)position - origin) * AxisRange + AxisRange / 2) / length;
        return (int)Math.Clamp(scaled, 0, AxisRange - 1);
    }

    static void Send(Mouse mouse) => Send(new Input { Data = new InputData { Mouse = mouse } });

    static void Send(Input input)
    {
        if (SendInput(1, &input, sizeof(Input)) != 1)
            throw new IOException("Windows refused input in the target window.");
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Input
    {
        public uint Type;
        public InputData Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct InputData
    {
        [FieldOffset(0)] public Mouse Mouse;
        [FieldOffset(0)] public Keyboard Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Mouse
    {
        public int X;
        public int Y;
        public int Data;
        public uint Flags;
        public uint Time;
        public nuint Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Keyboard
    {
        public ushort VirtualKey;
        public ushort Scan;
        public uint Flags;
        public uint Time;
        public nuint Extra;
    }

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    static extern uint SendInput(uint count, Input* input, int size);
}

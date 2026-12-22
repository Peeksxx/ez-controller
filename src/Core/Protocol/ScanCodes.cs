namespace EzController.Core;

public static class ScanCodes
{
    public const int LeftControl = 0x1d;
    public const int LeftShift = 0x2a;
    public const int RightShift = 0x36;
    public const int LeftAlt = 0x38;
    public const int RightControl = 0x11d;
    public const int RightAlt = 0x138;
    public const int LeftWindows = 0x15b;
    public const int RightWindows = 0x15c;
    public const int Pause = 0x245;

    public static bool IsSupported(int scanCode) => scanCode is
        >= 0x01 and <= 0x53 or 0x56 or 0x57 or 0x58 or
        RightControl or 0x11c or 0x135 or 0x137 or RightAlt or 0x145 or
        0x147 or 0x148 or 0x149 or 0x14b or 0x14d or 0x14f or
        0x150 or 0x151 or 0x152 or 0x153 or LeftWindows or RightWindows or 0x15d or Pause;

    public static bool IsModifier(int scanCode) => scanCode is LeftControl or LeftShift or RightShift or LeftAlt
        or RightControl or RightAlt or LeftWindows or RightWindows;
}

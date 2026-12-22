using EzController.Core;

namespace EzController.App;

readonly record struct KeyEvent(uint VirtualKey, uint Scan, uint Flags)
{
    const uint ExtendedFlag = 0x01;
    const uint InjectedFlag = 0x10;
    const uint ReleasedFlag = 0x80;
    const uint AltGrControlScan = 0x21d;
    const int NumLockScan = 0x145;
    const int PrintScreenScan = 0x137;
    const int ExtendedScan = 0x100;

    public bool IsDown => (Flags & ReleasedFlag) == 0;

    public bool IsInjected => (Flags & InjectedFlag) != 0;

    public bool IsAltGrControl => Scan == AltGrControlScan;

    public int ScanCode => (int)VirtualKey switch
    {
        VirtualKeys.Pause => ScanCodes.Pause,
        VirtualKeys.NumLock => NumLockScan,
        VirtualKeys.PrintScreen => PrintScreenScan,
        _ => (int)(Scan & 0xff) | ((Flags & ExtendedFlag) != 0 ? ExtendedScan : 0)
    };
}

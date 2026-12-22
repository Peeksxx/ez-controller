namespace EzController.App;

static class WindowMessages
{
    public const int ActivateApp = 0x001c;
    public const int SettingChange = 0x001a;
    public const int DisplayChange = 0x007e;
    public const int KeyDown = 0x0100;
    public const int KeyUp = 0x0101;
    public const int SystemKeyDown = 0x0104;
    public const int SystemKeyUp = 0x0105;
    public const int SystemCommand = 0x0112;
    public const int MouseMove = 0x0200;
    public const int LeftDown = 0x0201;
    public const int LeftUp = 0x0202;
    public const int LeftDoubleClick = 0x0203;
    public const int RightDown = 0x0204;
    public const int RightUp = 0x0205;
    public const int RightDoubleClick = 0x0206;
    public const int MiddleDown = 0x0207;
    public const int MiddleUp = 0x0208;
    public const int MiddleDoubleClick = 0x0209;
    public const int VerticalWheel = 0x020a;
    public const int ExtraDown = 0x020b;
    public const int ExtraUp = 0x020c;
    public const int ExtraDoubleClick = 0x020d;
    public const int HorizontalWheel = 0x020e;
    public const int CaptureChanged = 0x0215;
    public const int PowerBroadcast = 0x0218;
    public const int SessionChange = 0x02b1;

    const int CloseCommand = 0xf060;
    const int CommandMask = 0xfff0;
    const int Suspend = 4;
    const int ConsoleConnect = 1;
    const int ConsoleDisconnect = 2;
    const int RemoteDisconnect = 4;
    const int LogOff = 6;
    const int Lock = 7;
    const int Unlock = 8;

    public static bool IsSessionLost(Message message) => message.Msg == SessionChange &&
        (int)message.WParam is ConsoleDisconnect or RemoteDisconnect or LogOff or Lock;

    public static bool IsConsoleLost(Message message) =>
        message.Msg == SessionChange && (int)message.WParam == ConsoleDisconnect;

    public static bool IsSessionRestored(Message message) => message.Msg == SessionChange &&
        (int)message.WParam is ConsoleConnect or Unlock;

    public static bool IsCloseButton(Message message) =>
        message.Msg == SystemCommand && ((int)message.WParam & CommandMask) == CloseCommand;

    public static bool IsSuspend(Message message) => message.Msg == PowerBroadcast && (int)message.WParam == Suspend;

    public static bool IsKeyboard(Message message) =>
        message.Msg is KeyDown or KeyUp or SystemKeyDown or SystemKeyUp;
}

namespace EzController.App;

enum PointerAction
{
    Move,
    Press,
    Release,
    VerticalScroll,
    HorizontalScroll
}

readonly record struct PointerEvent(PointerAction Action, int Value = 0)
{
    public const int LeftButton = 1;
    public const int RightButton = 2;
    public const int MiddleButton = 3;
    const int ExtraButtonOffset = 3;

    public bool IsButton => Action is PointerAction.Press or PointerAction.Release;

    public static PointerEvent? Decode(Message message)
    {
        var high = (ushort)((nuint)message.WParam >> 16);
        return message.Msg switch
        {
            WindowMessages.MouseMove => new(PointerAction.Move),
            WindowMessages.LeftDown or WindowMessages.LeftDoubleClick => new(PointerAction.Press, LeftButton),
            WindowMessages.LeftUp => new(PointerAction.Release, LeftButton),
            WindowMessages.RightDown or WindowMessages.RightDoubleClick => new(PointerAction.Press, RightButton),
            WindowMessages.RightUp => new(PointerAction.Release, RightButton),
            WindowMessages.MiddleDown or WindowMessages.MiddleDoubleClick => new(PointerAction.Press, MiddleButton),
            WindowMessages.MiddleUp => new(PointerAction.Release, MiddleButton),
            WindowMessages.VerticalWheel => new(PointerAction.VerticalScroll, (short)high),
            WindowMessages.HorizontalWheel => new(PointerAction.HorizontalScroll, (short)high),
            WindowMessages.ExtraDown or WindowMessages.ExtraDoubleClick when high is 1 or 2 =>
                new(PointerAction.Press, high + ExtraButtonOffset),
            WindowMessages.ExtraUp when high is 1 or 2 => new(PointerAction.Release, high + ExtraButtonOffset),
            _ => null
        };
    }
}

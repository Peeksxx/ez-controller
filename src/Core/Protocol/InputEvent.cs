namespace EzController.Core;

public sealed record InputEvent(string Kind, int A = 0, int B = 0, bool Down = false)
{
    public static InputEvent Move(int x, int y) => new(InputKind.Move, x, y);

    public static InputEvent Key(int scanCode, bool down) => new(InputKind.Key, scanCode, Down: down);

    public static InputEvent Button(int button, bool down) => new(InputKind.Button, button, Down: down);

    public static InputEvent Scroll(int vertical, int horizontal) => new(InputKind.Scroll, vertical, horizontal);
}

public static class InputKind
{
    public const string Move = "move";
    public const string Key = "key";
    public const string Button = "button";
    public const string Scroll = "scroll";
}

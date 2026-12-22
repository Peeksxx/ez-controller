namespace EzController.Core;

public interface IDesktopSeat
{
    bool Available { get; }

    long Revision { get; }

    DisplayRect[] Displays();

    void Move(int x, int y);

    void Key(int scanCode, bool down);

    void Button(int button, bool down);

    void Scroll(int vertical, int horizontal);

    void ShowOverlay(OverlayState? state);

    void Leave();
}

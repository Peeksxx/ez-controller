using System.Diagnostics;
using EzController.Core;

namespace EzController.App;

sealed class RemoteControl : IMessageFilter, IDisposable
{
    const string TookOver = "Paused because another window took over. Choose a computer to continue.";
    const string InjectedClick = "A program tried to click for you. EZ-Controller ignored it.";
    const int WheelStep = 120;
    const int FramesPerRefresh = 3;
    static readonly TimeSpan InputFreshness = TimeSpan.FromMilliseconds(350);

    readonly Func<Computer[]> computers;
    readonly IReadOnlyList<LinkedSeat> links;
    readonly ControlScreen screen = new();
    readonly KeyboardHook keyboard;
    readonly SessionShortcut shortcut = new();
    readonly EdgePressure pressure = new();
    readonly HashSet<int> keys = [];
    readonly HashSet<int> buttons = [];
    readonly Queue<(KeyEvent Key, int Slot)> keyEvents = [];

    LinkedSeat? current;
    PickerState? picker;
    OverlayState? sentOverlay;
    Rectangle clipBounds;
    Rectangle? pendingUnclip;
    Point park;
    Point remote;
    long inputTick;
    long lastTick;
    int frame;
    int wheelX;
    int wheelY;
    bool hasMoved;
    bool releaseRequested;
    bool isKeyboardOverloaded;
    volatile bool isActive;

    public RemoteControl(Func<Computer[]> computers, IReadOnlyList<LinkedSeat> links)
    {
        this.computers = computers;
        this.links = links;
        keyboard = new KeyboardHook(QueueKey);
        screen.Lost += () => Release(TookOver);
        Application.AddMessageFilter(this);
    }

    public event Action<string?>? Released;

    public event Action<int>? ConnectRequested;

    public bool IsActive => isActive;

    public bool CanHoldSession() => NativeDesktop.IsOnConsole &&
        (!isActive || Stopwatch.GetElapsedTime(Interlocked.Read(ref inputTick)) < InputFreshness);

    public string? Start(LinkedSeat seat, int display, Rectangle monitor)
    {
        if (isActive || seat.Closed)
            return null;
        if (HeldInput.IsAnyHeld())
            return "Let go of all keys and mouse buttons first, then try again.";

        screen.Bounds = monitor;
        Present(seat);
        screen.Show();
        screen.Activate();
        clipBounds = Rectangle.Intersect(monitor, SystemInformation.VirtualScreen);
        park = new Point(clipBounds.Left + clipBounds.Width / 2, clipBounds.Top + clipBounds.Height / 2);
        if (!NativeDesktop.CanCapture(screen.Handle) || !NativeDesktop.CaptureMouse(screen.Handle) ||
            !NativeDesktop.Confine(clipBounds) || !NativeDesktop.MovePointer(park))
        {
            Abandon();
            return "Windows would not hand over the mouse. Try again.";
        }
        if (!keyboard.Start(screen.Handle))
        {
            Abandon();
            return "Windows would not hand over the keyboard. Try again.";
        }
        shortcut.Reset(NativeDesktop.IsKeyDown);
        Interlocked.Exchange(ref inputTick, Stopwatch.GetTimestamp());
        lastTick = 0;
        current = null;
        isActive = true;
        var index = display >= 0 && display < seat.Displays.Length ? display : DeskLayout.Primary(seat.Displays);
        MoveTo(seat, DeskLayout.Center(seat.Displays[index]));
        return null;
    }

    public void Tick()
    {
        if (pendingUnclip is { } bounds && NativeDesktop.IsOnConsole && NativeDesktop.Unconfine(bounds))
            pendingUnclip = null;
        if (!isActive)
            return;
        if (!StillOwnsInput())
        {
            Release(TookOver);
            return;
        }
        var now = Stopwatch.GetTimestamp();
        var elapsed = lastTick == 0 ? 0 : Stopwatch.GetElapsedTime(lastTick, now).TotalSeconds;
        lastTick = now;
        Interlocked.Exchange(ref inputTick, now);
        DrainKeyboard();
        SamplePointer(withButton: false);
        if (current is null)
            return;
        if (picker is null)
            pressure.Decay(elapsed);
        FlushMotion();
        SyncOverlay();
        if (++frame % FramesPerRefresh == 0)
            Present(current);
    }

    public void Forget(LinkedSeat seat, string reason)
    {
        if (seat != current)
            return;
        current = null;
        Release(reason);
    }

    public void Release(string? reason)
    {
        if (!isActive)
            return;
        LeaveCurrent();
        current = null;
        ResetGesture();
        StopCapture();
        screen.Hide();
        Released?.Invoke(reason);
    }

    public bool PreFilterMessage(ref Message message)
    {
        if (!isActive)
            return false;
        if (WindowMessages.IsKeyboard(message))
        {
            Release("Keyboard capture stopped. Choose a computer to continue.");
            return true;
        }
        if (PointerEvent.Decode(message) is not { } pointer)
            return false;
        if (!StillOwnsInput())
        {
            Release(TookOver);
            return true;
        }
        if (pointer.IsButton && !NativeDesktop.IsDeviceInput)
        {
            screen.Notice = InjectedClick;
            return true;
        }
        DrainKeyboard();
        SamplePointer(withButton: pointer.Action != PointerAction.Move);
        if (isActive)
            Handle(pointer);
        return true;
    }

    public void Dispose()
    {
        Application.RemoveMessageFilter(this);
        Release(null);
        screen.Dispose();
    }

    bool StillOwnsInput() => NativeDesktop.CanCapture(screen.Handle) && NativeDesktop.OwnsMouse(screen.Handle) &&
        NativeDesktop.IsConfined(clipBounds);

    void Present(LinkedSeat seat)
    {
        var monitor = DeskLayout.IndexAt(seat.Displays, remote);
        screen.Present(new ControlView(seat, Math.Max(0, monitor), computers()));
    }

    void MoveTo(LinkedSeat seat, Point landing)
    {
        LeaveCurrent();
        ResetGesture();
        keys.Clear();
        buttons.Clear();
        wheelX = wheelY = 0;
        current = seat;
        remote = landing;
        seat.Send(new Envelope(MessageKind.Enter));
        hasMoved = true;
        FlushMotion();
        Present(seat);
    }

    void LeaveCurrent()
    {
        if (current is not { } seat)
            return;
        FlushMotion();
        if (sentOverlay is not null)
            seat.Send(new Envelope(MessageKind.Overlay));
        seat.Send(new Envelope(MessageKind.Leave));
    }

    void ResetGesture()
    {
        picker = null;
        sentOverlay = null;
        pressure.Reset();
    }

    void SwitchTo(int slot)
    {
        var target = computers().FirstOrDefault(computer => computer.Slot == slot);
        if (target is null)
            return;
        if (target.Seat is not { } seat)
        {
            Release(null);
            ConnectRequested?.Invoke(slot);
        }
        else if (seat != current)
            MoveTo(seat, DeskLayout.Center(seat.Displays[DeskLayout.Primary(seat.Displays)]));
    }

    void OpenPicker(int side)
    {
        if (current is not { } seat)
            return;
        var others = computers().Where(computer => computer.IsReachable && computer.Target.Id != seat.Target.Id);
        picker = new PickerState(side, remote, others.ToArray());
        pressure.Reset();
    }

    void AcceptPicker(PickerState open)
    {
        if (open.Choice is not { } choice || current is not { } seat)
            return;
        picker = null;
        if (choice.Kind == PickerItem.Laptop)
            Release(null);
        else if (open.ChosenComputer is { Seat: { Closed: false } next })
            MoveTo(next, DeskLayout.Enter(next.Displays, open.Side, DeskLayout.HeightAt(seat.Displays, open.Anchor.Y)));
        else if (open.ChosenComputer is { } computer)
            SwitchTo(computer.Slot);
    }

    void SyncOverlay()
    {
        if (current is null)
            return;
        var wanted = picker is { } open
            ? new OverlayState(open.Side, open.Anchor.X, open.Anchor.Y, OverlayState.FullPressure, open.Items, open.Selected)
            : pressure.Level > 0
                ? new OverlayState(pressure.Side, remote.X, remote.Y, pressure.Level)
                : null;
        if (wanted == sentOverlay)
            return;
        sentOverlay = wanted;
        current.Send(new Envelope(MessageKind.Overlay, Overlay: wanted));
    }

    void SamplePointer(bool withButton)
    {
        if (!isActive)
            return;
        var position = Cursor.Position;
        if (position == park)
            return;
        if (!NativeDesktop.MovePointer(park))
        {
            Release("Windows took the mouse back. Choose a computer to continue.");
            return;
        }
        MoveRemote(position.X - park.X, position.Y - park.Y, withButton);
    }

    void MoveRemote(int dx, int dy, bool withButton)
    {
        if (current is null)
            return;
        if (picker is { } open)
        {
            open.Move(dx, dy);
            return;
        }
        var next = DeskLayout.Step(current.Displays, remote, dx, dy, out var exit);
        hasMoved |= next != remote;
        remote = next;
        if (exit == 0 || withButton || keys.Count != 0 || buttons.Count != 0)
        {
            pressure.Retreat(dx);
            return;
        }
        pressure.Push(exit, dx);
        if (!pressure.IsFull)
            return;
        FlushMotion();
        OpenPicker(exit);
    }

    void Handle(PointerEvent pointer)
    {
        if (picker is { } open)
        {
            if (pointer is { Action: PointerAction.Press, Value: PointerEvent.LeftButton })
                AcceptPicker(open);
            else if (pointer is { Action: PointerAction.Press, Value: PointerEvent.RightButton })
                picker = null;
            SyncOverlay();
            return;
        }
        switch (pointer.Action)
        {
            case PointerAction.Press:
                ChangeButton(pointer.Value, true);
                break;
            case PointerAction.Release:
                ChangeButton(pointer.Value, false);
                break;
            case PointerAction.VerticalScroll:
                Scroll(ref wheelY, pointer.Value, steps => InputEvent.Scroll(steps, 0));
                break;
            case PointerAction.HorizontalScroll:
                Scroll(ref wheelX, pointer.Value, steps => InputEvent.Scroll(0, steps));
                break;
        }
    }

    bool QueueKey(KeyEvent key)
    {
        if (!isActive)
            return false;
        var route = shortcut.Route(key, out var slot);
        if (route == KeyRoute.Release)
        {
            releaseRequested = true;
            keyEvents.Clear();
        }
        else if (route != KeyRoute.Ignore && !releaseRequested && !isKeyboardOverloaded)
        {
            if (keyEvents.Count < Limits.KeyboardQueue)
                keyEvents.Enqueue((key, slot));
            else
            {
                isKeyboardOverloaded = true;
                keyEvents.Clear();
            }
        }
        return true;
    }

    void DrainKeyboard()
    {
        if (releaseRequested)
            Release(null);
        else if (isKeyboardOverloaded)
            Release("Too many keys at once. Choose a computer to continue.");
        while (isActive && keyEvents.TryDequeue(out var entry))
            if (entry.Slot >= 0)
                SwitchTo(entry.Slot);
            else
                ForwardKey(entry.Key);
    }

    void ForwardKey(KeyEvent key)
    {
        if (picker is not null)
        {
            if (key.VirtualKey == VirtualKeys.Escape && key.IsDown)
            {
                picker = null;
                SyncOverlay();
            }
            return;
        }
        var scanCode = key.ScanCode;
        if (!ScanCodes.IsSupported(scanCode) || key.VirtualKey == VirtualKeys.None)
            return;
        FlushMotion();
        if (key.IsDown)
        {
            keys.Add(scanCode);
            Send(InputEvent.Key(scanCode, true));
        }
        else if (keys.Remove(scanCode))
            Send(InputEvent.Key(scanCode, false));
    }

    void ChangeButton(int button, bool down)
    {
        FlushMotion();
        if (down ? buttons.Add(button) : buttons.Remove(button))
            Send(InputEvent.Button(button, down));
    }

    void Scroll(ref int total, int delta, Func<int, InputEvent> create)
    {
        total += delta;
        var steps = total / WheelStep;
        total %= WheelStep;
        if (steps == 0)
            return;
        FlushMotion();
        while (steps != 0)
        {
            var batch = Math.Clamp(steps, -Limits.ScrollSteps, Limits.ScrollSteps);
            Send(create(batch));
            steps -= batch;
        }
    }

    void FlushMotion()
    {
        if (!hasMoved || current is null)
            return;
        hasMoved = false;
        Send(InputEvent.Move(remote.X, remote.Y));
    }

    void Send(InputEvent input) => current?.SendInput(input, links);

    void Abandon()
    {
        ReleaseMouse();
        screen.Hide();
    }

    void ReleaseMouse()
    {
        if (!NativeDesktop.Unconfine(clipBounds))
            pendingUnclip = clipBounds;
        NativeDesktop.ReleaseMouse(screen.Handle);
    }

    void StopCapture()
    {
        isActive = false;
        ReleaseMouse();
        keyboard.Dispose();
        hasMoved = false;
        releaseRequested = false;
        isKeyboardOverloaded = false;
        keyEvents.Clear();
        keys.Clear();
        buttons.Clear();
    }
}

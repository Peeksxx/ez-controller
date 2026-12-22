using EzController.Core;

namespace EzController.App;

sealed class TargetWindow : AppWindow
{
    const int DetailGap = 4;
    const int SectionGap = 16;

    readonly TargetHost host;
    readonly WindowsSeat seat;
    readonly TextBlock heading = new(TextStyle.Heading);
    readonly TextBlock detail = new(TextStyle.Body, Tone.Muted);
    readonly TableView facts = new(new Column("Setting", 170), new Column("Value"), new Column("", 124));
    readonly FlatMenu menu = new();
    bool isWatchingSession;

    public TargetWindow(TargetHost host, WindowsSeat seat)
        : base(Brand.Name, "Target, " + Names.Local, Steps.Target(2), new Size(680, 380))
    {
        this.host = host;
        this.seat = seat;
        MakeFixed();
        Header.AddAction("Hide", _ => Hide());
        Header.AddAction("Menu", button => menu.Show(button, new Point(0, button.Height)));
        menu.Add("Use this PC as the controller", host.SwitchRole);
        Controls.AddRange([heading, detail, facts]);
        ResumeLayout(true);
    }

    public void RefreshView()
    {
        if (IsDisposed || Disposing)
            return;
        var status = host.Status;
        var laptop = host.PairedLaptop;
        var hasFailed = status.State == TargetState.Failed;
        var (title, help) = status.State switch
        {
            TargetState.Failed => ("This PC needs attention", status.Text),
            TargetState.Stopped => ("Stopped", "Open EZ-Controller again to let your laptop connect."),
            TargetState.Approved or TargetState.Controlled => (status.Text,
                "Push the pointer into the left or right edge to switch computers. Ctrl+Esc on the laptop takes control back."),
            _ when laptop is null => ("Pair your laptop",
                "On your laptop, open EZ-Controller and add this PC. Then compare the 6-digit code on both screens."),
            _ => ("Ready for " + laptop, "You can close this window. EZ-Controller keeps waiting in the tray.")
        };
        heading.Show(title, Tone.Text);
        detail.Show(help, hasFailed ? Tone.Danger : Tone.Muted);
        StepLine.Steps = Steps.Target(host.IsInUse ? 4 : laptop is null ? 2 : 3, hasFailed);
        facts.Show(Facts(laptop));
        Status.Show(status.Text, "Sessions end after 15 minutes without use", ToneOf(status.State));
        PerformLayout();
    }

    protected override void ArrangeBody(Rectangle body)
    {
        var y = heading.Place(body.X, body.Y, body.Width);
        y = detail.Place(body.X, y + this.Px(DetailGap), body.Width) + this.Px(SectionGap);
        facts.SetBounds(body.X, y, body.Width, Math.Max(0, Math.Min(facts.ContentHeight, body.Bottom - y)));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        isWatchingSession = NativeDesktop.WatchSession(Handle);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (isWatchingSession)
            NativeDesktop.UnwatchSession(Handle);
        base.OnHandleDestroyed(e);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
            RefreshView();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!host.IsQuitting && e.CloseReason != CloseReason.WindowsShutDown)
        {
            e.Cancel = true;
            host.Quit();
            return;
        }
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message message)
    {
        if (WindowMessages.IsCloseButton(message))
        {
            Hide();
            return;
        }
        if (WindowMessages.IsSessionLost(message))
            seat.Pause();
        if (WindowMessages.IsSessionRestored(message))
            seat.Resume();
        if (WindowMessages.IsConsoleLost(message))
            host.StopListening();
        if (WindowMessages.IsSuspend(message) || message.Msg == WindowMessages.DisplayChange)
            seat.Interrupt();
        base.WndProc(ref message);
        if (message.Msg == WindowMessages.DisplayChange)
            RefreshView();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            menu.Dispose();
        base.Dispose(disposing);
    }

    Row[] Facts(string? laptop)
    {
        var startsWithWindows = Autostart.IsEnabled;
        var displays = seat.Displays();
        var sizes = string.Join(", ", displays.Select(display => display.Width + " x " + display.Height));
        var forget = new CellButton("Forget", "Forget the paired laptop", _ => host.ForgetLaptop());
        var toggle = new CellButton(startsWithWindows ? "Turn off" : "Turn on",
            (startsWithWindows ? "Turn off" : "Turn on") + " start with Windows", _ => host.SetAutostart(!startsWithWindows));
        var end = new CellButton("End session", "Disconnect the laptop from this PC", _ => host.EndSession());
        return
        [
            new Row([new TextCell("Paired laptop"), new TextCell(laptop ?? "None", Tone: laptop is null ? Tone.Muted : Tone.Text),
                laptop is null ? new TextCell("") : new ButtonsCell(host.IsInUse ? end : forget)]),
            new Row([new TextCell("Monitors"), new TextCell(displays.Length.ToString(), sizes), new TextCell("")]),
            new Row([new TextCell("Start with Windows"), new TextCell(startsWithWindows ? "On" : "Off"), new ButtonsCell(toggle)])
        ];
    }

    static Tone ToneOf(TargetState state) => state switch
    {
        TargetState.Approved or TargetState.Controlled => Tone.Good,
        TargetState.Ready => Tone.Accent,
        TargetState.Failed => Tone.Danger,
        TargetState.Waiting => Tone.Warning,
        _ => Tone.Muted
    };
}

using EzController.Core;

namespace EzController.App;

sealed partial class ControllerWindow : AppWindow
{
    const int PulseMilliseconds = 12;
    const int MonitorButtonLimit = 4;
    const int DetailGap = 4;
    const int SectionGap = 16;

    readonly SettingsStore settings;
    readonly TextBlock heading = new(TextStyle.Heading);
    readonly TextBlock detail = new(TextStyle.Body, Tone.Muted);
    readonly FlatButton start = new("", ButtonKind.Primary);
    readonly TableView table = new(new Column("No.", 48), new Column("Computer"), new Column("Status", 124),
        new Column("Monitor", 156), new Column("Shortcut", 132), new Column("", 142));
    readonly FlatButton add;
    readonly FlatMenu mainMenu = new();
    readonly FlatMenu rowMenu = new();
    readonly System.Windows.Forms.Timer pulse = new() { Interval = PulseMilliseconds };
    readonly CancellationTokenSource closing = new();
    readonly Dictionary<string, bool> online = [];
    readonly List<LinkedSeat> links = [];
    readonly RemoteControl control;

    ControllerSettings desk;
    LocalIdentity? localIdentity;
    CancellationTokenSource? pending;
    string? busyId;
    string? message;
    bool isWarning;
    bool isClosed;
    bool hasSearched;
    bool isWatchingSession;

    public ControllerWindow(SettingsStore settings)
        : base(Brand.Name, "Controller, " + Names.Local, Steps.Laptop(2), new Size(900, 470))
    {
        this.settings = settings;
        desk = settings.ReadController();
        if (desk.Targets.Length > Limits.Targets || desk.Targets.Any(target => target is not { IsValid: true }))
            throw new InvalidDataException("The saved computer list is damaged. Delete desk.json in the ez-controller folder.");
        control = new RemoteControl(Computers, links);
        control.Released += OnReleased;
        control.ConnectRequested += slot => Run(() => TakeControl(slot, -1));

        MinimumSize = new Size(860, 400);
        add = Header.AddAction("Add computer", _ => Guard(AddComputer));
        Header.AddAction("Menu", button => mainMenu.Show(button, new Point(0, button.Height)));
        Controls.AddRange([heading, detail, start, table]);
        ResumeLayout(true);

        start.Click += (_, _) => Guard(desk.Credential is null ? Enroll : AddComputer);
        mainMenu.Add("Replace YubiKey", () => Guard(ReplaceKey));
        mainMenu.Add("Search the network again", () => Run(SearchNetwork));
        mainMenu.AddSeparator();
        mainMenu.Add("Use this computer as a target", () => Guard(SwitchRole));
        pulse.Tick += (_, _) => OnPulse();
        RefreshView();
    }

    public string? NextRole { get; private set; }

    LocalIdentity Identity => localIdentity ??= new LocalIdentity(settings);

    int CurrentStep => desk.Credential is null ? 2 : desk.Targets.Length == 0 ? 3 : links.Count == 0 ? 4 : 5;

    public void Reveal() => this.TryPost(() =>
    {
        if (control.IsActive)
            return;
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        Activate();
    });

    protected override void ArrangeBody(Rectangle body)
    {
        var y = heading.Place(body.X, body.Y, body.Width);
        y = detail.Place(body.X, y + this.Px(DetailGap), body.Width) + this.Px(SectionGap);
        start.Place(body.X, y);
        table.SetBounds(body.X, y, body.Width, Math.Max(0, Math.Min(table.ContentHeight, body.Bottom - y)));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        isWatchingSession = NativeDesktop.WatchSession(Handle);
        pulse.Start();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        pulse.Stop();
        Disconnect(null);
        if (isWatchingSession)
            NativeDesktop.UnwatchSession(Handle);
        isWatchingSession = false;
        base.OnHandleDestroyed(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Run(WatchNetwork);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        closing.Cancel();
        Disconnect(null);
        isClosed = true;
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message message)
    {
        if ((links.Count != 0 || pending is not null) && (WindowMessages.IsSessionLost(message) ||
            WindowMessages.IsSuspend(message) || message.Msg == WindowMessages.DisplayChange))
            Disconnect("Disconnected because this laptop locked, slept or changed displays.");
        base.WndProc(ref message);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            pulse.Dispose();
            control.Dispose();
            localIdentity?.Dispose();
            mainMenu.Dispose();
            rowMenu.Dispose();
            closing.Dispose();
        }
        base.Dispose(disposing);
    }

    void Say(string? text, bool isProblem = false)
    {
        message = text;
        isWarning = isProblem;
        RefreshView();
    }

    void RefreshView()
    {
        if (isClosed || IsDisposed || Disposing)
            return;
        var step = CurrentStep;
        var hasProblem = isWarning && message is not null;
        var (title, help) = step switch
        {
            2 => ("Set up your security key",
                "Plug in your YubiKey. Every connection asks for its PIN and a touch."),
            3 => ("Add your first computer",
                "Install EZ-Controller on that PC and choose Target. Then add it here and compare a 6-digit code."),
            _ => ("Choose a computer", "The keyboard and mouse go to that computer. Ctrl+Esc brings them back.")
        };
        heading.Show(title, Tone.Text);
        detail.Show(message ?? help, hasProblem ? Tone.Danger : Tone.Muted);
        StepLine.Steps = Steps.Laptop(step, hasProblem && links.Count == 0);
        start.Text = step == 2 ? "Set up key" : "Add computer";
        start.Visible = step < 4;
        table.Visible = step >= 4;
        add.Visible = step >= 4;
        add.Enabled = desk.Targets.Length < Limits.Targets && pending is null;

        var computers = Computers();
        table.Show(computers.Select(ToRow).ToArray());
        Status.Show(Summarize(computers), step >= 4 ? "Ctrl+Esc returns to this laptop" : "",
            links.Count != 0 ? Tone.Good : null);
        PerformLayout();
    }

    static string Summarize(Computer[] computers)
    {
        if (computers.Length == 0)
            return "No computers added yet";
        var connected = computers.Count(computer => computer.Seat is not null);
        var reachable = computers.Count(computer => computer.IsReachable);
        return $"{computers.Length} added, {reachable} online, {connected} connected";
    }

    Row ToRow(Computer computer)
    {
        var isBusy = computer.Target.Id == busyId;
        var isConnected = computer.Seat is not null;
        var action = new CellButton(isConnected ? "Control" : "Connect",
            (isConnected ? "Control " : "Connect to ") + computer.Name, _ => Run(() => TakeControl(computer.Slot, -1)),
            ButtonKind.Primary, pending is null);
        var more = new CellButton("...", "More options for " + computer.Name,
            button => ShowRowMenu(computer, button, new Point(0, button.Height)), ButtonKind.Quiet);
        return new Row(
        [
            new TextCell(computer.Number.ToString(), Tone: Tone.Muted),
            new TextCell(computer.Name, computer.Target.Address),
            isBusy ? new StatusCell(Tone.Warning, "Connecting") : computer.Status,
            MonitorCell(computer),
            computer.Shortcut,
            new ButtonsCell(action, more)
        ], ShowMenu: (owner, location) => ShowRowMenu(computer, owner, location));
    }

    Cell MonitorCell(Computer computer)
    {
        var monitors = computer.Displays.Select((display, index) => (Display: display, Index: index))
            .OrderBy(monitor => monitor.Display.X).ThenBy(monitor => monitor.Display.Y).ToArray();
        if (monitors.Length == 1)
            return new TextCell("1 monitor", Tone: Tone.Muted);
        if (monitors.Length > MonitorButtonLimit)
            return new ButtonsCell(new CellButton("Choose", "Choose a monitor on " + computer.Name,
                button => ShowMonitorMenu(computer, monitors.Select(monitor => monitor.Index).ToArray(), button),
                IsEnabled: pending is null));
        return new ButtonsCell(monitors.Select((monitor, place) => new CellButton((place + 1).ToString(),
            $"Monitor {place + 1} on {computer.Name}", _ => Run(() => TakeControl(computer.Slot, monitor.Index)),
            IsEnabled: pending is null)).ToArray());
    }

    void ShowMonitorMenu(Computer computer, int[] monitors, Control owner)
    {
        rowMenu.Items.Clear();
        for (var place = 0; place < monitors.Length; place++)
        {
            var display = monitors[place];
            rowMenu.Add("Monitor " + (place + 1), () => Run(() => TakeControl(computer.Slot, display)));
        }
        rowMenu.Show(owner, new Point(0, owner.Height));
    }

    void ShowRowMenu(Computer computer, Control owner, Point location)
    {
        rowMenu.Items.Clear();
        rowMenu.Add("Move up", () => Guard(() => Reorder(computer.Slot, -1))).Enabled = computer.Slot > 0;
        rowMenu.Add("Move down", () => Guard(() => Reorder(computer.Slot, 1))).Enabled =
            computer.Slot < desk.Targets.Length - 1;
        rowMenu.AddSeparator();
        rowMenu.Add("Forget " + computer.Name, () => Guard(() => Forget(computer))).Enabled = pending is null;
        rowMenu.Show(owner, location);
    }

    void Guard(Action work)
    {
        try
        {
            work();
        }
        catch (Exception error)
        {
            Say(ErrorText.Describe(error), true);
        }
    }

    async void Run(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (OperationCanceledException) when (closing.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Say(ErrorText.Describe(error), true);
        }
    }

    void Save(ControllerSettings replacement)
    {
        settings.WriteController(replacement);
        desk = replacement;
        RefreshView();
    }

    void Enroll()
    {
        Say("Follow the Windows prompt. Enter the YubiKey's PIN, then touch it.");
        var credential = SecurityKey.Enroll(Handle);
        message = null;
        Save(desk with { Credential = credential });
    }

    void ReplaceKey()
    {
        if (!ConfirmWindow.Ask(this, "Set up a different YubiKey?",
            "Every computer must be added again, because they only trust the current key.", "Replace key"))
            return;
        Disconnect(null);
        Say("Follow the Windows prompt. Enter the new YubiKey's PIN, then touch it.");
        var credential = SecurityKey.Enroll(Handle);
        message = null;
        online.Clear();
        Save(new ControllerSettings([], credential));
    }

    void SwitchRole()
    {
        if (!ConfirmWindow.Ask(this, "Use this computer as a target?",
            "It will wait for a controller instead. The computers added here are kept.", "Use as target"))
            return;
        NextRole = Role.Target;
        Close();
    }
}

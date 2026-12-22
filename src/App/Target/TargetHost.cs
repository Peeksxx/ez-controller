using System.Net.Sockets;
using EzController.Core;

namespace EzController.App;

sealed class TargetHost : ApplicationContext
{
    const int TooltipLimit = 63;
    static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(10);
    static readonly TimeSpan QuitPatience = TimeSpan.FromSeconds(2);
    static readonly TimeSpan ConsoleCheckInterval = TimeSpan.FromSeconds(1);

    readonly SettingsStore settings;
    readonly TargetWindow window;
    readonly NotifyIcon tray;
    readonly FlatMenu trayMenu = new();
    readonly ToolStripMenuItem startupItem;
    readonly ToolStripMenuItem endItem;
    readonly EdgeOverlay overlay = new();
    readonly WindowsSeat seat;
    readonly CancellationTokenSource stop = new();
    readonly Task listening;
    LocalIdentity? identity;
    TargetServer? server;
    CancellationTokenSource? shift;

    public TargetHost(SettingsStore settings, bool startHidden)
    {
        this.settings = settings;
        seat = new WindowsSeat(ShowOverlay);
        window = new TargetWindow(this, seat);
        _ = window.Handle;
        trayMenu.Add("Open EZ-Controller", Reveal);
        endItem = trayMenu.Add("End session", EndSession);
        endItem.Enabled = false;
        startupItem = trayMenu.Add("Start with Windows", () => SetAutostart(!Autostart.IsEnabled));
        startupItem.Checked = Autostart.IsEnabled;
        trayMenu.AddSeparator();
        trayMenu.Add("Quit", Quit);
        tray = new NotifyIcon { Icon = Brand.Icon, Text = Brand.Name, Visible = true, ContextMenuStrip = trayMenu };
        tray.MouseClick += OnTrayClick;
        if (Autostart.IsEnabled)
            Autostart.Set(true);
        listening = Listen();
        if (!startHidden || PairedLaptop is null)
            window.Show();
    }

    public string? NextRole { get; private set; }

    public string? PairedLaptop => settings.ReadTarget().Controller?.Name;

    public TargetStatus Status { get; private set; } = new(TargetState.Waiting, "Starting");

    public bool IsInUse => Status.State is TargetState.Approved or TargetState.Controlled;

    public bool IsQuitting { get; private set; }

    public void Reveal() => window.TryPost(() =>
    {
        window.Show();
        if (window.WindowState == FormWindowState.Minimized)
            window.WindowState = FormWindowState.Normal;
        window.Activate();
    });

    public void Quit() => _ = Leave(null);

    public void EndSession() => seat.Interrupt();

    public void StopListening() => shift?.Cancel();

    public void SetAutostart(bool isEnabled)
    {
        try
        {
            Autostart.Set(isEnabled);
        }
        catch (Exception error)
        {
            Report(new TargetStatus(TargetState.Failed, ErrorText.Describe(error)));
        }
        startupItem.Checked = Autostart.IsEnabled;
        window.RefreshView();
    }

    public void ForgetLaptop()
    {
        if (PairedLaptop is not { } name || !ConfirmWindow.Ask(window, "Forget " + name + "?",
            "It can no longer control this PC until you pair it again.", "Forget"))
            return;
        seat.Pause();
        try
        {
            settings.WriteTarget(new TargetSettings());
            Report(new TargetStatus(TargetState.Waiting, "Waiting for your laptop to pair"));
        }
        catch (Exception error)
        {
            Report(new TargetStatus(TargetState.Failed, ErrorText.Describe(error)));
        }
        finally
        {
            seat.Resume();
        }
    }

    public void SwitchRole()
    {
        if (ConfirmWindow.Ask(window, "Use this PC as the controller?",
            "It stops waiting for your laptop. The pairing is kept in case you switch back.", "Use as controller"))
            _ = Leave(Role.Controller);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            tray.Dispose();
            trayMenu.Dispose();
            overlay.Dispose();
            window.Dispose();
            identity?.Dispose();
            stop.Dispose();
        }
        base.Dispose(disposing);
    }

    void OnTrayClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            Reveal();
    }

    void ShowOverlay(OverlayState? state) => window.TryPost(() => overlay.Show(state));

    async Task Listen()
    {
        while (!stop.IsCancellationRequested)
        {
            using var turn = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            shift = turn;
            try
            {
                identity ??= new LocalIdentity(settings);
                server ??= new TargetServer(identity, settings, seat, Report, Confirm);
                await server.Listen(turn.Token);
                while (!NativeDesktop.HasConsole && !stop.IsCancellationRequested)
                    await Pause(ConsoleCheckInterval);
                continue;
            }
            catch (SocketException)
            {
                Report(new TargetStatus(TargetState.Failed,
                    "Another program is using network port " + Limits.Port + ". Trying again."));
            }
            catch (Exception error)
            {
                Report(new TargetStatus(TargetState.Failed, ErrorText.Describe(error)));
            }
            finally
            {
                shift = null;
            }
            await Pause(RetryInterval);
        }
    }

    async Task Pause(TimeSpan length) => await Task.Delay(length, stop.Token).ConfigureAwait(
        ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

    void Report(TargetStatus status) => window.TryPost(() =>
    {
        Status = status;
        var tooltip = Brand.Name + ": " + status.Text;
        tray.Text = tooltip[..Math.Min(TooltipLimit, tooltip.Length)];
        endItem.Enabled = IsInUse;
        window.RefreshView();
    });

    Task<bool> Confirm(PairPrompt prompt, CancellationToken cancelled)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var isAsked = window.TryPost(() =>
        {
            var dialog = new PairPromptWindow(prompt);
            _ = dialog.Handle;
            var registration = cancelled.Register(dialog.Dismiss);
            dialog.FormClosed += (_, _) =>
            {
                registration.Dispose();
                answer.TrySetResult(dialog.IsAllowed);
                dialog.Dispose();
            };
            _ = DismissWhenRefused(prompt.PeerDecision, dialog);
            dialog.Show();
            dialog.Activate();
        });
        return isAsked ? answer.Task : Task.FromResult(false);
    }

    static async Task DismissWhenRefused(Task<bool> peerDecision, PairPromptWindow dialog)
    {
        if (!await peerDecision)
            dialog.Dismiss();
    }

    async Task Leave(string? nextRole)
    {
        if (IsQuitting)
            return;
        IsQuitting = true;
        NextRole = nextRole;
        stop.Cancel();
        await Task.WhenAny(listening, Task.Delay(QuitPatience));
        seat.Leave();
        tray.Visible = false;
        overlay.Close();
        window.Close();
        ExitThread();
    }
}

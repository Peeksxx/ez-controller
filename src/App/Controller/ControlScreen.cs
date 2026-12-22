using System.Diagnostics;
using EzController.Core;

namespace EzController.App;

sealed record ControlView(LinkedSeat Seat, int Monitor, Computer[] Computers);

sealed class ControlScreen : Form
{
    const int ContentWidth = 760;
    const int BodyTop = 40;
    const int SectionGap = 28;
    const int KeyRowHeight = 32;
    const int KeyColumnWidth = 190;

    static readonly Column[] Columns =
        [new("No.", 52), new("Computer"), new("Status", 140), new("Monitors", 100), new("Shortcut", 150)];

    static readonly (string[] Keys, string Text)[] Help =
    [
        (["Ctrl", "Esc"], "Return the keyboard and mouse to this laptop"),
        (["Ctrl", "Alt", "1-" + Limits.Targets], "Go to the computer with that number"),
        (["Screen edge"], "Push into the left or right edge to choose a computer")
    ];

    static readonly TimeSpan LatencyInterval = TimeSpan.FromSeconds(1);

    ControlView? view;
    double latency;
    long latencyReadAt;
    string notice = "";
    string shown = "";

    public ControlScreen()
    {
        Text = Brand.Name;
        Icon = Brand.Icon;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        DoubleBuffered = true;
        Theme.Changed += Invalidate;
    }

    public event Action? Lost;

    public string Notice
    {
        set
        {
            notice = value;
            Invalidate();
        }
    }

    public void Present(ControlView next)
    {
        if (view?.Seat != next.Seat)
        {
            notice = "";
            latencyReadAt = 0;
        }
        view = next;
        if (Stopwatch.GetElapsedTime(latencyReadAt) >= LatencyInterval)
        {
            latency = next.Seat.LatencyMs;
            latencyReadAt = Stopwatch.GetTimestamp();
        }
        var summary = Describe(next) + string.Join('|', next.Computers.Select(computer => computer.Name + computer.Status.Text));
        if (summary == shown)
            return;
        shown = summary;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var palette = Theme.Current;
        var scale = Draw.ScaleOf(this);
        var header = new Rectangle(0, 0, Width, Draw.Px(HeaderBar.BarHeight, scale));
        var steps = new Rectangle(0, header.Bottom, Width, Draw.Px(Steps.StripHeight, scale));
        var status = new Rectangle(0, Height - Draw.Px(StatusBar.BarHeight, scale), Width, Draw.Px(StatusBar.BarHeight, scale));
        Draw.Fill(g, palette.Ground, ClientRectangle);
        if (view is null)
            return;
        HeaderBar.PaintBar(g, header, "Controlling " + view.Seat.Target.Name, Width, palette, scale);
        Steps.Laptop(5).Paint(g, steps, palette, scale);
        Draw.HorizontalLine(g, palette.Border, 0, Width, steps.Bottom - Draw.Hairline(scale), scale);
        PaintBody(g, view, steps.Bottom, palette, scale);
        StatusBar.PaintBar(g, status, notice.Length == 0 ? "The keyboard and mouse control " + view.Seat.Target.Name : notice,
            "Ctrl+Esc returns to this laptop", notice.Length == 0 ? Tone.Good : Tone.Warning, palette, scale);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Lost?.Invoke();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WindowMessages.ActivateApp && message.WParam == 0 ||
            message.Msg == WindowMessages.CaptureChanged && message.LParam != Handle)
            Lost?.Invoke();
        base.WndProc(ref message);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Theme.Changed -= Invalidate;
        base.Dispose(disposing);
    }

    string Describe(ControlView view)
    {
        var delay = latency > 0 ? $"   {Math.Max(1, Math.Round(latency))} ms" : "";
        var monitors = view.Seat.Displays.Length;
        var place = monitors > 1 ? $"   Pointer on monitor {view.Monitor + 1} of {monitors}" : "";
        return view.Seat.Target.Address + delay + place;
    }

    void PaintBody(Graphics g, ControlView view, int top, Palette palette, float scale)
    {
        var width = Math.Min(Width - Draw.Px(BodyTop * 2, scale), Draw.Px(ContentWidth, scale));
        var left = (Width - width) / 2;
        var y = top + Draw.Px(BodyTop, scale);

        var title = new Rectangle(left, y, width, TextStyle.Title.At(scale).Height);
        Draw.Text(g, view.Seat.Target.Name, TextStyle.Title, palette.Text, title, scale);
        var detail = new Rectangle(left, title.Bottom + Draw.Px(2, scale), width, Draw.Px(20, scale));
        Draw.Text(g, Describe(view), TextStyle.Body, palette.Muted, detail, scale);

        var table = new Rectangle(left, detail.Bottom + Draw.Px(SectionGap, scale), width, 0);
        var rows = view.Computers.Select(computer => ToRow(computer, view.Seat)).ToArray();
        Table.Paint(g, table, Columns, rows, palette, scale);

        y = table.Top + Table.HeightOf(rows.Length, scale) + Draw.Px(SectionGap, scale);
        foreach (var (keys, text) in Help)
        {
            var row = new Rectangle(left, y, width, Draw.Px(KeyRowHeight, scale));
            Draw.Keys(g, palette, left, row.Top + row.Height / 2, scale, keys);
            Draw.Text(g, text, TextStyle.Body, palette.Text,
                Rectangle.FromLTRB(left + Draw.Px(KeyColumnWidth, scale), row.Top, row.Right, row.Bottom), scale);
            y = row.Bottom;
        }
    }

    static Row ToRow(Computer computer, LinkedSeat current)
    {
        var isCurrent = computer.Seat == current;
        return new Row(
        [
            new TextCell(computer.Number.ToString(), Tone: Tone.Muted),
            new TextCell(computer.Name),
            isCurrent ? new StatusCell(Tone.Good, "Controlling") : computer.Status,
            new TextCell(computer.Displays.Length.ToString()),
            computer.Shortcut
        ], isCurrent);
    }
}

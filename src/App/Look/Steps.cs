using System.Drawing.Drawing2D;

namespace EzController.App;

sealed record Steps(string[] Names, int Current, bool HasFailed = false)
{
    public const int StripHeight = 56;
    const int CircleSize = 24;
    const int CircleTop = 7;
    const int LabelTop = 33;
    const int LabelHeight = 18;
    const int ConnectorGap = 6;
    const int MaximumColumnWidth = 190;

    static readonly string[] LaptopNames = ["Role", "Security key", "Add computers", "Connect", "Control"];
    static readonly string[] TargetNames = ["Role", "Pair laptop", "Ready", "In use"];
    static readonly string[] PairingNames = ["Find", "Compare code", "Allow"];
    static readonly string[] RoleNames = ["Choose role", "Set up", "Ready"];

    public string Summary => $"Step {Current} of {Names.Length}, {Names[Current - 1]}" + (HasFailed ? ", needs attention" : "");

    public static Steps ChooseRole() => new(RoleNames, 1);

    public static Steps Laptop(int current, bool hasFailed = false) => new(LaptopNames, current, hasFailed);

    public static Steps Target(int current, bool hasFailed = false) => new(TargetNames, current, hasFailed);

    public static Steps Pairing(int current, bool hasFailed = false) => new(PairingNames, current, hasFailed);

    public void Paint(Graphics g, Rectangle bounds, Palette palette, float scale)
    {
        Draw.Fill(g, palette.Ground, bounds);
        var column = Math.Min(bounds.Width / Names.Length, Draw.Px(MaximumColumnWidth, scale));
        var left = bounds.Left + (bounds.Width - column * Names.Length) / 2;
        for (var step = 1; step <= Names.Length; step++)
        {
            var center = left + column * (step - 1) + column / 2;
            if (step < Names.Length)
                PaintConnector(g, palette, center, column, bounds.Top, step < Current, scale);
            PaintCircle(g, palette, center, bounds.Top, step, scale);
            PaintLabel(g, palette, center, column, bounds.Top, step, scale);
        }
    }

    static void PaintConnector(Graphics g, Palette palette, int center, int column, int top, bool isDone, float scale)
    {
        var reach = Draw.Px(CircleSize / 2f + ConnectorGap, scale);
        var y = top + Draw.Px(CircleTop + CircleSize / 2f, scale);
        Draw.HorizontalLine(g, isDone ? palette.Accent : palette.StrongBorder, center + reach, center + column - reach, y, scale);
    }

    void PaintCircle(Graphics g, Palette palette, int center, int top, int step, float scale)
    {
        var size = Draw.Px(CircleSize, scale);
        var circle = new Rectangle(center - size / 2, top + Draw.Px(CircleTop, scale), size, size);
        var line = Draw.Hairline(scale);
        var isCurrent = step == Current;
        var color = isCurrent && HasFailed ? palette.Danger : step <= Current ? palette.Accent : palette.StrongBorder;
        using var fill = new SolidBrush(step <= Current ? color : palette.Ground);
        using var outline = new Pen(color, line);
        using var tick = new Pen(palette.Ground, 1.6f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        Draw.Smooth(g, () =>
        {
            var edge = RectangleF.Inflate(circle, -line / 2f, -line / 2f);
            g.FillEllipse(fill, edge);
            g.DrawEllipse(outline, edge);
            if (step < Current)
                g.DrawLines(tick,
                [
                    new PointF(circle.X + size * 0.31f, circle.Y + size * 0.52f),
                    new PointF(circle.X + size * 0.44f, circle.Y + size * 0.65f),
                    new PointF(circle.X + size * 0.69f, circle.Y + size * 0.37f)
                ]);
        });
        if (step >= Current)
            Draw.Text(g, step.ToString(), TextStyle.SmallStrong, isCurrent ? palette.Ground : palette.Muted, circle, scale,
                Draw.Center);
    }

    void PaintLabel(Graphics g, Palette palette, int center, int column, int top, int step, float scale)
    {
        var bounds = new Rectangle(center - column / 2, top + Draw.Px(LabelTop, scale), column, Draw.Px(LabelHeight, scale));
        var isCurrent = step == Current;
        var color = isCurrent && HasFailed ? palette.Danger : step <= Current ? palette.Text : palette.Muted;
        Draw.Text(g, Names[step - 1], isCurrent ? TextStyle.SmallStrong : TextStyle.Small, color, bounds, scale, Draw.Center);
    }
}

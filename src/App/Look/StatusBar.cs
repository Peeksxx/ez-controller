namespace EzController.App;

sealed class StatusBar : PaintedControl
{
    public const int BarHeight = 24;
    const int SidePadding = 12;
    const int DotGap = 12;

    Tone? dot;
    string left = "";
    string right = "";

    public StatusBar() => AccessibleRole = AccessibleRole.StatusBar;

    public void Show(string leftText, string rightText = "", Tone? tone = null)
    {
        if ((leftText, rightText, tone) == (left, right, dot))
            return;
        (left, right, dot) = (leftText, rightText, tone);
        AccessibleName = right.Length == 0 ? left : left + ", " + right;
        Invalidate();
    }

    public static void PaintBar(Graphics g, Rectangle bounds, string left, string right, Tone? dot, Palette palette, float scale)
    {
        Draw.Fill(g, palette.Ground, bounds);
        Draw.HorizontalLine(g, palette.Border, bounds.Left, bounds.Right, bounds.Top, scale);
        var x = bounds.Left + Draw.Px(SidePadding, scale);
        if (dot is { } tone)
        {
            Draw.Dot(g, palette.Of(tone), x, bounds.Top + bounds.Height / 2f, scale);
            x += Draw.Px(DotGap, scale);
        }
        var edge = bounds.Right - Draw.Px(SidePadding, scale);
        var room = Draw.Measure(right, TextStyle.Small, scale).Width;
        Draw.Text(g, right, TextStyle.Small, palette.Muted, Rectangle.FromLTRB(edge - room, bounds.Top, edge, bounds.Bottom),
            scale, Draw.Right);
        var limit = room == 0 ? edge : edge - room - Draw.Px(SidePadding, scale);
        Draw.Text(g, left, TextStyle.Small, palette.Muted, Rectangle.FromLTRB(x, bounds.Top, limit, bounds.Bottom), scale);
    }

    protected override void Render(Graphics g, Rectangle bounds, Palette palette, float scale) =>
        PaintBar(g, bounds, left, right, dot, palette, scale);
}

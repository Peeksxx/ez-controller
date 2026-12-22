using System.Drawing.Drawing2D;

namespace EzController.App;

static class Draw
{
    public const TextFormatFlags Left = TextFormatFlags.Left | OneLine;
    public const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | OneLine;
    public const TextFormatFlags Right = TextFormatFlags.Right | OneLine;
    public const TextFormatFlags Paragraph = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | Plain;

    const TextFormatFlags Plain = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
    const TextFormatFlags OneLine =
        TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | Plain;
    const float CornerRadius = 3;
    const float DotSize = 6;
    static readonly Size Unlimited = new(int.MaxValue, int.MaxValue);

    public static float ScaleOf(Control control) => control.DeviceDpi / 96f;

    public static int Px(this Control control, float value) => Px(value, ScaleOf(control));

    public static int Px(float value, float scale) => (int)MathF.Round(value * scale);

    public static int Hairline(float scale) => Math.Max(1, (int)scale);

    public static void Text(Graphics g, string text, TextStyle style, Color color, Rectangle bounds, float scale,
        TextFormatFlags flags = Left) => TextRenderer.DrawText(g, text, style.At(scale), bounds, color, flags);

    public static Size Measure(string text, TextStyle style, float scale) =>
        TextRenderer.MeasureText(text, style.At(scale), Unlimited, Left);

    public static int MeasureHeight(string text, TextStyle style, int width, float scale) =>
        TextRenderer.MeasureText(text, style.At(scale), new Size(width, 0), Paragraph).Height;

    public static void Fill(Graphics g, Color color, Rectangle bounds)
    {
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, bounds);
    }

    public static void HorizontalLine(Graphics g, Color color, int left, int right, int y, float scale) =>
        Fill(g, color, new Rectangle(left, y, right - left, Hairline(scale)));

    public static void VerticalLine(Graphics g, Color color, int x, int top, int bottom, float scale) =>
        Fill(g, color, new Rectangle(x, top, Hairline(scale), bottom - top));

    public static void Box(Graphics g, Rectangle bounds, Color fill, Color border, float scale)
    {
        var line = Hairline(scale);
        var edge = RectangleF.Inflate(bounds, -line / 2f, -line / 2f);
        using var shape = Rounded(edge, CornerRadius * scale);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(border, line);
        Smooth(g, () =>
        {
            g.FillPath(brush, shape);
            g.DrawPath(pen, shape);
        });
    }

    public static void Dot(Graphics g, Color color, float x, float centerY, float scale)
    {
        var size = DotSize * scale;
        using var brush = new SolidBrush(color);
        Smooth(g, () => g.FillEllipse(brush, x, centerY - size / 2, size, size));
    }

    public static int Keys(Graphics g, Palette palette, int x, int centerY, float scale, params string[] keys)
    {
        var height = Px(20, scale);
        foreach (var key in keys)
        {
            var width = Math.Max(height, Measure(key, TextStyle.Key, scale).Width + Px(12, scale));
            var cap = new Rectangle(x, centerY - height / 2, width, height);
            Box(g, cap, palette.Ground, palette.StrongBorder, scale);
            var line = Hairline(scale);
            Fill(g, palette.StrongBorder, new Rectangle(x + line, cap.Bottom - line * 2, width - line * 2, line));
            Text(g, key, TextStyle.Key, palette.Text, cap with { Height = height - line }, scale, Center);
            x = cap.Right + Px(4, scale);
        }
        return x;
    }

    public static void Smooth(Graphics g, Action paint)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        paint();
        g.Restore(state);
    }

    public static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var size = radius * 2;
        path.AddArc(bounds.Left, bounds.Top, size, size, 180, 90);
        path.AddArc(bounds.Right - size, bounds.Top, size, size, 270, 90);
        path.AddArc(bounds.Right - size, bounds.Bottom - size, size, size, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - size, size, size, 90, 90);
        path.CloseFigure();
        return path;
    }
}

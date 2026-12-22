namespace EzController.App;

sealed class Callout : PaintedControl
{
    const int BarWidth = 3;
    const int HorizontalPadding = 12;
    const int VerticalPadding = 8;

    public Callout(string text)
    {
        Text = text;
        AccessibleRole = AccessibleRole.Alert;
        AccessibleName = text;
    }

    public int Place(int x, int y, int width)
    {
        var inner = width - this.Px(HorizontalPadding * 2);
        var height = Draw.MeasureHeight(Text, TextStyle.Body, inner, Draw.ScaleOf(this)) + this.Px(VerticalPadding * 2);
        SetBounds(x, y, width, height);
        return y + height;
    }

    protected override void Render(Graphics g, Rectangle bounds, Palette palette, float scale)
    {
        Draw.Fill(g, palette.Panel, bounds);
        Draw.Fill(g, palette.Warning, bounds with { Width = Draw.Px(BarWidth, scale) });
        var padding = new Size(-Draw.Px(HorizontalPadding, scale), -Draw.Px(VerticalPadding, scale));
        Draw.Text(g, Text, TextStyle.Body, palette.Text, Rectangle.Inflate(bounds, padding.Width, padding.Height), scale,
            Draw.Paragraph);
    }
}

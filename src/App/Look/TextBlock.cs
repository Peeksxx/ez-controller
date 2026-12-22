namespace EzController.App;

sealed class TextBlock : PaintedControl
{
    readonly TextStyle style;
    Tone tone;

    public TextBlock(TextStyle style, Tone tone = Tone.Text, string text = "")
    {
        this.style = style;
        this.tone = tone;
        Text = text;
        AccessibleRole = AccessibleRole.StaticText;
    }

    public void Show(string text, Tone shade)
    {
        if (text == Text && shade == tone)
            return;
        tone = shade;
        Text = text;
        Invalidate();
    }

    public int Place(int x, int y, int width)
    {
        var height = Text.Length == 0 ? 0 : Draw.MeasureHeight(Text, style, width, Draw.ScaleOf(this));
        SetBounds(x, y, width, height);
        return y + height;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        AccessibleName = Text;
        Invalidate();
    }

    protected override void Render(Graphics g, Rectangle bounds, Palette palette, float scale)
    {
        Draw.Fill(g, palette.Ground, bounds);
        Draw.Text(g, Text, style, palette.Of(tone), bounds, scale, Draw.Paragraph);
    }
}

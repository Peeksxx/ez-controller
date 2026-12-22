namespace EzController.App;

enum ButtonKind
{
    Normal,
    Primary,
    Quiet
}

sealed class FlatButton : Button
{
    const int StandardHeight = 26;
    const int HorizontalPadding = 10;

    ButtonKind kind;
    bool isHovered;

    public FlatButton(string text, ButtonKind kind = ButtonKind.Normal)
    {
        this.kind = kind;
        Text = text;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public ButtonKind Kind
    {
        get => kind;
        set
        {
            if (value == kind)
                return;
            kind = value;
            Invalidate();
        }
    }

    TextStyle Style => kind == ButtonKind.Primary ? TextStyle.BodyStrong : TextStyle.Body;

    public override Size GetPreferredSize(Size proposed)
    {
        var width = Draw.Measure(Text, Style, Draw.ScaleOf(this)).Width + this.Px(HorizontalPadding * 2);
        return new Size(Math.Max(width, this.Px(StandardHeight)), this.Px(StandardHeight));
    }

    public int Place(int x, int y)
    {
        Bounds = new Rectangle(new Point(x, y), GetPreferredSize(Size.Empty));
        return Right;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        isHovered = false;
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
        var ground = Parent?.BackColor ?? palette.Ground;
        var fill = isHovered && Enabled ? palette.Hover : ground;
        var border = (kind, Enabled) switch
        {
            (ButtonKind.Quiet, _) => fill,
            (_, true) => palette.StrongBorder,
            _ => palette.Border
        };
        if (Focused && ShowFocusCues)
            border = palette.Text;
        var text = (kind, Enabled) switch
        {
            (_, false) => palette.Faint,
            (ButtonKind.Quiet, _) when !isHovered => palette.Muted,
            _ => palette.Text
        };
        Draw.Fill(g, ground, ClientRectangle);
        Draw.Box(g, ClientRectangle, fill, border, scale);
        Draw.Text(g, Text, Style, text, ClientRectangle, scale, Draw.Center);
    }
}

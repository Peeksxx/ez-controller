namespace EzController.App;

sealed class HeaderBar : PaintedControl
{
    public const int BarHeight = 38;
    const int LeftPadding = 14;
    const int RightPadding = 8;
    const int Gap = 10;

    public HeaderBar(string context)
    {
        Text = context;
        AccessibleRole = AccessibleRole.TitleBar;
        AccessibleName = Brand.Name + ", " + context;
    }

    public FlatButton AddAction(string text, Action<Control> run)
    {
        var button = new FlatButton(text, ButtonKind.Quiet);
        button.Click += (_, _) => run(button);
        Controls.Add(button);
        return button;
    }

    public static void PaintBar(Graphics g, Rectangle bounds, string context, int rightEdge, Palette palette, float scale)
    {
        Draw.Fill(g, palette.Ground, bounds);
        var mark = Brand.PaintMark(g, bounds.Left + Draw.Px(LeftPadding, scale), bounds.Top + bounds.Height / 2, scale);
        var left = mark + Draw.Px(Gap, scale);
        Draw.Text(g, context, TextStyle.Body, palette.Muted, Rectangle.FromLTRB(left, bounds.Top, rightEdge, bounds.Bottom), scale);
        Draw.HorizontalLine(g, palette.Border, bounds.Left, bounds.Right, bounds.Bottom - Draw.Hairline(scale), scale);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var right = Width - this.Px(RightPadding);
        foreach (var button in Controls.OfType<FlatButton>().Reverse())
        {
            button.Size = button.GetPreferredSize(Size.Empty);
            right -= button.Width;
            button.Location = new Point(right, (Height - button.Height) / 2);
        }
    }

    protected override void Render(Graphics g, Rectangle bounds, Palette palette, float scale)
    {
        var rightEdge = Controls.OfType<FlatButton>().Select(button => button.Left).DefaultIfEmpty(bounds.Right).Min();
        PaintBar(g, bounds, Text, rightEdge - Draw.Px(Gap, scale), palette, scale);
    }
}

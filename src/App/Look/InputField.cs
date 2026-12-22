namespace EzController.App;

sealed class InputField : Control
{
    const int HorizontalPadding = 8;
    const int LineRoom = 2;

    public InputField(string placeholder, int maximumLength)
    {
        Box = new TextBox
        {
            AutoSize = false, BorderStyle = BorderStyle.None, MaxLength = maximumLength, PlaceholderText = placeholder,
            AccessibleName = placeholder
        };
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        Cursor = Cursors.IBeam;
        Controls.Add(Box);
        Box.GotFocus += (_, _) => Invalidate();
        Box.LostFocus += (_, _) => Invalidate();
    }

    public TextBox Box { get; }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Box.Focus();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        Box.Font = TextStyle.Body.At(Draw.ScaleOf(this));
        var padding = this.Px(HorizontalPadding);
        var line = Box.Font.Height + this.Px(LineRoom);
        Box.SetBounds(padding, (Height - line) / 2, Width - padding * 2, line);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var palette = Theme.Current;
        Box.BackColor = palette.Ground;
        Box.ForeColor = palette.Text;
        Draw.Fill(e.Graphics, palette.Ground, ClientRectangle);
        Draw.Box(e.Graphics, ClientRectangle, palette.Ground, Box.Focused ? palette.Text : palette.StrongBorder,
            Draw.ScaleOf(this));
    }
}

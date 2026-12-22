namespace EzController.App;

abstract class PaintedControl : Control
{
    protected PaintedControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }

    protected sealed override void OnPaint(PaintEventArgs e) =>
        Render(e.Graphics, ClientRectangle, Theme.Current, Draw.ScaleOf(this));

    protected abstract void Render(Graphics g, Rectangle bounds, Palette palette, float scale);
}

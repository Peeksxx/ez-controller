namespace EzController.App;

sealed class StepLine : PaintedControl
{
    Steps steps;

    public StepLine(Steps steps)
    {
        this.steps = steps;
        AccessibleRole = AccessibleRole.ProgressBar;
        AccessibleName = steps.Summary;
    }

    public Steps Steps
    {
        get => steps;
        set
        {
            if (value == steps)
                return;
            steps = value;
            AccessibleName = value.Summary;
            Invalidate();
        }
    }

    protected override void Render(Graphics g, Rectangle bounds, Palette palette, float scale)
    {
        steps.Paint(g, bounds, palette, scale);
        Draw.HorizontalLine(g, palette.Border, bounds.Left, bounds.Right, bounds.Bottom - Draw.Hairline(scale), scale);
    }
}

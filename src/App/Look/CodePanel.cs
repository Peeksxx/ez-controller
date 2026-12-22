namespace EzController.App;

sealed class CodePanel : PaintedControl
{
    public const int PanelHeight = 68;

    public CodePanel() => AccessibleRole = AccessibleRole.StaticText;

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        AccessibleName = "Pairing code " + Text;
        Invalidate();
    }

    protected override void Render(Graphics g, Rectangle bounds, Palette palette, float scale)
    {
        Draw.Fill(g, palette.Ground, bounds);
        Draw.Box(g, bounds, palette.Panel, palette.Border, scale);
        Draw.Text(g, Text, TextStyle.Code, palette.Text, bounds, scale, Draw.Center);
    }
}

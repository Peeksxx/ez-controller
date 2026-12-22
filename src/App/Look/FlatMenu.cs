namespace EzController.App;

sealed class FlatMenu : ContextMenuStrip
{
    public FlatMenu()
    {
        ShowImageMargin = false;
        Renderer = new MenuRenderer();
    }

    public ToolStripMenuItem Add(string text, Action run)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += (_, _) => run();
        Items.Add(item);
        return item;
    }

    public void AddSeparator() => Items.Add(new ToolStripSeparator());

    protected override void OnOpening(System.ComponentModel.CancelEventArgs e)
    {
        BackColor = Theme.Current.Ground;
        foreach (ToolStripItem item in Items)
            item.ForeColor = item.Enabled ? Theme.Current.Text : Theme.Current.Faint;
        base.OnOpening(e);
    }

    sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new MenuColors()) => RoundedEdges = false;

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var color = e.Item is { Selected: true, Enabled: true } ? Theme.Current.Hover : Theme.Current.Ground;
            Draw.Fill(e.Graphics, color, new Rectangle(1, 0, e.Item.Width - 2, e.Item.Height));
        }
    }

    sealed class MenuColors : ProfessionalColorTable
    {
        public override Color MenuBorder => Theme.Current.StrongBorder;
        public override Color ToolStripDropDownBackground => Theme.Current.Ground;
        public override Color SeparatorDark => Theme.Current.Border;
        public override Color SeparatorLight => Theme.Current.Ground;
    }
}

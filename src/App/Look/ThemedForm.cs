namespace EzController.App;

class ThemedForm : Form
{
    protected ThemedForm(string title, Size size)
    {
        SuspendLayout();
        Text = title;
        Icon = Brand.Icon;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = size;
        DoubleBuffered = true;
        ApplyColors();
        Theme.Changed += ApplyTheme;
    }

    protected void MakeFixed(bool isDialog = false)
    {
        FormBorderStyle = isDialog ? FormBorderStyle.FixedDialog : FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = !isDialog;
        ShowInTaskbar = !isDialog;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyTitleBar(Handle);
        PerformLayout();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        PerformLayout();
        Invalidate(true);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WindowMessages.SettingChange)
            Theme.Refresh();
        base.WndProc(ref message);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Theme.Changed -= ApplyTheme;
        base.Dispose(disposing);
    }

    void ApplyColors()
    {
        BackColor = Theme.Current.Ground;
        ForeColor = Theme.Current.Text;
    }

    void ApplyTheme()
    {
        ApplyColors();
        if (IsHandleCreated)
            Theme.ApplyTitleBar(Handle);
        foreach (var table in Controls.OfType<TableView>().Where(table => table.IsHandleCreated))
            Theme.ApplyScrollBars(table.Handle);
        PerformLayout();
        Invalidate(true);
    }
}

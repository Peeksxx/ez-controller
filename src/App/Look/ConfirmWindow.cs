namespace EzController.App;

sealed class ConfirmWindow : ThemedForm
{
    const int Inset = 20;
    const int Gap = 8;

    readonly TextBlock question;
    readonly TextBlock detail;
    readonly FlatButton accept;
    readonly FlatButton cancel = new("Cancel");

    ConfirmWindow(string question, string detail, string action) : base(Brand.Name, new Size(420, 150))
    {
        this.question = new TextBlock(TextStyle.BodyStrong, Tone.Text, question);
        this.detail = new TextBlock(TextStyle.Body, Tone.Muted, detail);
        accept = new FlatButton(action) { DialogResult = DialogResult.OK };
        cancel.DialogResult = DialogResult.Cancel;
        MakeFixed(isDialog: true);
        StartPosition = FormStartPosition.CenterParent;
        Controls.AddRange([this.question, this.detail, cancel, accept]);
        CancelButton = cancel;
        ActiveControl = cancel;
        ResumeLayout(true);
    }

    public static bool Ask(IWin32Window owner, string question, string detail, string action)
    {
        using var window = new ConfirmWindow(question, detail, action);
        return window.ShowDialog(owner) == DialogResult.OK;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var inset = this.Px(Inset);
        var width = ClientSize.Width - inset * 2;
        var y = question.Place(inset, inset, width);
        detail.Place(inset, y + this.Px(Gap), width);
        var size = cancel.GetPreferredSize(Size.Empty);
        var bottom = ClientSize.Height - inset - size.Height;
        cancel.Place(ClientSize.Width - inset - size.Width, bottom);
        accept.Place(cancel.Left - this.Px(Gap) - accept.GetPreferredSize(Size.Empty).Width, bottom);
    }
}

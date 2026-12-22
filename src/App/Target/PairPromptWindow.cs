using System.Security.Cryptography;
using EzController.Core;

namespace EzController.App;

sealed class PairPromptWindow : ThemedForm
{
    const int Inset = 20;
    const int Gap = 8;
    const int SectionGap = 14;
    const int ReadingMilliseconds = 1500;
    const int ChallengeSize = 32;

    readonly FidoCredential credential;
    readonly TextBlock heading;
    readonly TextBlock detail;
    readonly CodePanel code = new();
    readonly Callout[] warnings;
    readonly FlatButton allow = new("Allow", ButtonKind.Primary);
    readonly FlatButton deny = new("Deny");
    readonly System.Windows.Forms.Timer reading = new() { Interval = ReadingMilliseconds };

    public PairPromptWindow(PairPrompt prompt) : base("Pair with " + prompt.Controller, new Size(460, 240))
    {
        credential = prompt.Credential;
        heading = new TextBlock(TextStyle.Heading, Tone.Text, prompt.Controller + " wants to control this PC");
        detail = new TextBlock(TextStyle.Body, Tone.Muted,
            "Allow only if you started this and your laptop shows exactly this code.");
        code.Text = prompt.Code;
        warnings = WarningsFor(prompt).Select(text => new Callout(text)).ToArray();
        MakeFixed(isDialog: true);
        ShowInTaskbar = true;
        TopMost = true;
        Controls.AddRange([heading, detail, code, .. warnings, deny, allow]);
        CancelButton = deny;
        ActiveControl = deny;
        allow.Enabled = false;
        reading.Tick += (_, _) =>
        {
            reading.Stop();
            allow.Enabled = true;
        };
        allow.Click += async (_, _) => await ProveKey();
        deny.Click += (_, _) => Close();
        ResumeLayout(true);
    }

    public bool IsAllowed { get; private set; }

    public void Dismiss() => this.TryPost(Close);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        reading.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            reading.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var inset = this.Px(Inset);
        var width = ClientSize.Width - inset * 2;
        var y = heading.Place(inset, inset, width);
        y = detail.Place(inset, y + this.Px(4), width) + this.Px(SectionGap);
        code.SetBounds(inset, y, width, this.Px(CodePanel.PanelHeight));
        y = code.Bottom + this.Px(SectionGap);
        foreach (var warning in warnings)
            y = warning.Place(inset, y, width) + this.Px(SectionGap);
        deny.Place(ClientSize.Width - inset - deny.GetPreferredSize(Size.Empty).Width, y);
        allow.Place(deny.Left - this.Px(Gap) - allow.GetPreferredSize(Size.Empty).Width, y);
        var height = deny.Bottom + inset;
        if (ClientSize.Height != height)
            ClientSize = new Size(ClientSize.Width, height);
    }

    async Task ProveKey()
    {
        allow.Enabled = false;
        TopMost = false;
        Say("Now plug the YubiKey into this PC",
            "Enter its PIN and touch it. This proves the laptop sent your real key and not a copy made by malware.");
        var owner = Handle;
        try
        {
            await Task.Run(() => SecurityKey.Approve(owner, credential, RandomNumberGenerator.GetBytes(ChallengeSize)));
            IsAllowed = !IsDisposed;
        }
        catch (Exception error)
        {
            if (!IsDisposed)
                Refuse(ErrorText.Describe(error));
        }
        if (IsAllowed)
            Close();
    }

    void Refuse(string reason)
    {
        Say("The YubiKey was not confirmed", reason, Tone.Danger);
        allow.Text = "Try again";
        allow.Enabled = true;
        TopMost = true;
        PerformLayout();
    }

    void Say(string title, string text, Tone tone = Tone.Muted)
    {
        heading.Show(title, Tone.Text);
        detail.Show(text, tone);
        PerformLayout();
    }

    static IEnumerable<string> WarningsFor(PairPrompt prompt)
    {
        if (prompt.Replaces is { } replaced)
            yield return "This replaces " + replaced + ", which will lose access to this PC.";
        if (prompt.KeyChanged)
            yield return "This laptop is already paired, but it is now using a different security key. " +
                "Deny this unless you just replaced your YubiKey.";
    }
}

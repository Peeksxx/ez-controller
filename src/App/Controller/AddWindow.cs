using System.Net;
using EzController.Core;

namespace EzController.App;

sealed class AddWindow : AppWindow
{
    const int AddressLength = 15;
    const int FieldHeight = 26;
    const int Gap = 8;
    const int SectionGap = 16;

    readonly LocalIdentity identity;
    readonly FidoCredential credential;
    readonly TargetRecord[] saved;
    readonly CancellationTokenSource stop = new();
    readonly TextBlock heading = new(TextStyle.Heading);
    readonly TextBlock detail = new(TextStyle.Body, Tone.Muted);
    readonly TableView results = new(new Column("Computer"), new Column("Address", 130), new Column("Monitors", 90),
        new Column("", 118));
    readonly CodePanel code = new();
    readonly InputField address = new("Not listed? Type its address, like 192.168.1.20", AddressLength);
    readonly FlatButton addAddress = new("Add");
    readonly FlatButton searchAgain = new("Search again");
    readonly FlatButton matches = new("The codes match", ButtonKind.Primary);
    readonly FlatButton cancel = new("Close");

    PairingRequest? request;
    FoundTarget[] found = [];
    bool isSearching;
    bool isComparing;
    bool isConfirmed;

    public AddWindow(LocalIdentity identity, FidoCredential credential, TargetRecord[] saved)
        : base("Add a computer", "Add a computer", Steps.Pairing(1), new Size(640, 440))
    {
        this.identity = identity;
        this.credential = credential;
        this.saved = saved;
        MakeFixed(isDialog: true);
        StartPosition = FormStartPosition.CenterParent;
        Controls.AddRange([heading, detail, results, code, address, addAddress, searchAgain, matches, cancel]);
        ResumeLayout(true);

        addAddress.Click += (_, _) => AddByAddress();
        address.Box.KeyDown += OnAddressKey;
        searchAgain.Click += async (_, _) => await Search();
        matches.Click += async (_, _) => await Confirm();
        cancel.Click += (_, _) => Close();
        Status.Show("Both computers need this network set to Private in Windows Settings");
        ShowSearch();
    }

    public TargetRecord? Result { get; private set; }

    protected override void ArrangeBody(Rectangle body)
    {
        var y = heading.Place(body.X, body.Y, body.Width);
        y = detail.Place(body.X, y + this.Px(4), body.Width) + this.Px(SectionGap);
        var button = cancel.GetPreferredSize(Size.Empty);
        var bottom = body.Bottom - button.Height;
        cancel.Place(body.Right - button.Width, bottom);
        matches.Place(cancel.Left - this.Px(Gap) - matches.GetPreferredSize(Size.Empty).Width, bottom);
        searchAgain.Place(body.X, bottom);

        code.SetBounds(body.X, y, body.Width, this.Px(CodePanel.PanelHeight));
        var addWidth = addAddress.GetPreferredSize(Size.Empty).Width;
        var field = bottom - this.Px(SectionGap + FieldHeight);
        address.SetBounds(body.X, field, body.Width - addWidth - this.Px(Gap), this.Px(FieldHeight));
        addAddress.Place(body.Right - addWidth, field);
        var room = field - this.Px(SectionGap) - y;
        results.SetBounds(body.X, y, body.Width, Math.Max(0, Math.Min(results.ContentHeight, room)));
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await Search();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        stop.Cancel();
        if (request is { } open && !isConfirmed)
            _ = Refuse(open);
        else
            request?.Dispose();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            stop.Dispose();
        base.Dispose(disposing);
    }

    void Say(string title, string text, Tone tone = Tone.Muted)
    {
        heading.Show(title, Tone.Text);
        detail.Show(text, tone);
        PerformLayout();
    }

    void ShowSearch()
    {
        isComparing = false;
        StepLine.Steps = Steps.Pairing(1);
        cancel.Text = "Close";
        AcceptButton = null;
        UpdateControls();
    }

    void ShowComparison()
    {
        isComparing = true;
        StepLine.Steps = Steps.Pairing(2);
        cancel.Text = "Cancel";
        code.Text = "";
        matches.Enabled = false;
        UpdateControls();
    }

    void UpdateControls()
    {
        results.Visible = !isComparing && found.Length != 0;
        address.Visible = addAddress.Visible = searchAgain.Visible = !isComparing;
        code.Visible = matches.Visible = isComparing;
        searchAgain.Enabled = !isSearching;
        PerformLayout();
    }

    async Task Search()
    {
        if (isSearching || request is not null)
            return;
        isSearching = true;
        ShowFound([]);
        Say("Looking for computers", "Searching this network for PCs running EZ-Controller as a target.");
        try
        {
            var answers = await Discovery.Scan(identity, stop.Token);
            if (IsDisposed || isComparing)
                return;
            ShowFound(answers);
            if (answers.Length == 0)
                Say("No computers found", "Open EZ-Controller on the other PC and choose Target, then search again.");
            else
                Say("Choose a computer", "You will compare a 6-digit code on both screens.");
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error)
        {
            if (!IsDisposed)
                Say("The search failed", ErrorText.Describe(error), Tone.Danger);
        }
        finally
        {
            isSearching = false;
            if (!IsDisposed)
                UpdateControls();
        }
    }

    void ShowFound(FoundTarget[] targets)
    {
        found = targets;
        results.Show(targets.Select(ToRow).ToArray());
        UpdateControls();
    }

    Row ToRow(FoundTarget target)
    {
        var isKnown = saved.Any(record => record.Id == target.Id);
        var action = new CellButton(isKnown ? "Pair again" : "Add", (isKnown ? "Pair again with " : "Add ") + target.Name,
            async _ => await Pair(target.Address), isKnown ? ButtonKind.Normal : ButtonKind.Primary);
        return new Row(
        [
            new TextCell(target.Name, isKnown ? "Already added" : ""),
            new TextCell(target.Address.ToString(), Tone: Tone.Muted),
            new TextCell(target.Displays.Length.ToString(), Tone: Tone.Muted),
            new ButtonsCell(action)
        ]);
    }

    void OnAddressKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
            return;
        e.SuppressKeyPress = true;
        AddByAddress();
    }

    async void AddByAddress()
    {
        if (LanAddress.TryParse(address.Box.Text.Trim(), out var target))
            await Pair(target);
        else
            Say("Check the address", "That is not a home network address. It looks like 192.168.1.20.", Tone.Danger);
    }

    async Task Pair(IPAddress target)
    {
        if (request is not null || isComparing)
            return;
        ShowComparison();
        Say("Contacting " + target, "Making a private connection.");
        try
        {
            var opened = await PairingRequest.Start(identity, Names.Local, credential, target, stop.Token);
            if (IsDisposed)
            {
                opened.Dispose();
                return;
            }
            if (saved.Any(record => record.Id != opened.Target.Id && Names.AreSame(record.Name, opened.Target.Name)))
            {
                await Refuse(opened);
                throw new InvalidOperationException("Another computer already uses the name " + opened.Target.Name +
                    ". Rename one of them in Windows.");
            }
            request = opened;
            code.Text = opened.Code;
            matches.Enabled = true;
            AcceptButton = matches;
            Say("Does " + opened.Target.Name + " show this code?",
                "Compare every digit with its screen. If one is different, cancel.");
            if (!await opened.PeerDecision && matches.Enabled && !IsDisposed)
                Fail(opened.Target.Name + " refused", "Pairing was refused or timed out on that computer.");
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            if (IsDisposed)
                return;
            ShowSearch();
            Say("Could not pair", ErrorText.Describe(error), Tone.Danger);
        }
    }

    async Task Confirm()
    {
        if (request is not { } open)
            return;
        isConfirmed = true;
        matches.Enabled = false;
        StepLine.Steps = Steps.Pairing(3);
        Say("Now click Allow on " + open.Target.Name,
            "Then plug the YubiKey into that computer, enter its PIN and touch it. This is needed once per computer.");
        var isPaired = await open.Finish(true);
        if (IsDisposed)
            return;
        if (!isPaired)
        {
            Fail("Pairing did not finish", open.Target.Name + " refused or timed out. Close this and try again.");
            return;
        }
        Result = open.Target;
        DialogResult = DialogResult.OK;
        Close();
    }

    static async Task Refuse(PairingRequest unwanted)
    {
        await unwanted.Finish(false);
        unwanted.Dispose();
    }

    void Fail(string title, string text)
    {
        matches.Enabled = false;
        cancel.Text = "Close";
        StepLine.Steps = StepLine.Steps with { HasFailed = true };
        Say(title, text, Tone.Danger);
    }
}

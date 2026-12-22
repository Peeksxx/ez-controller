using EzController.Core;

namespace EzController.App;

sealed class RoleWindow : AppWindow
{
    const int SectionGap = 16;

    readonly TextBlock heading = new(TextStyle.Heading, Tone.Text, "What is this computer?");
    readonly TableView choices = new(new Column("Role", 110), new Column("What it does"), new Column("", 104));

    RoleWindow() : base(Brand.Name, "Set up " + Names.Local, Steps.ChooseRole(), new Size(680, 300))
    {
        MakeFixed();
        Controls.AddRange([heading, choices]);
        choices.Show(
        [
            ToRow("Controller", "The laptop you use to control your other PCs", Role.Controller),
            ToRow("Target", "A PC you want to control from your laptop", Role.Target)
        ]);
        Status.Show("You can change this later from the menu");
        ResumeLayout(true);
    }

    public string? Choice { get; private set; }

    public static string? Ask()
    {
        using var window = new RoleWindow();
        Application.Run(window);
        return window.Choice;
    }

    protected override void ArrangeBody(Rectangle body)
    {
        var y = heading.Place(body.X, body.Y, body.Width) + this.Px(SectionGap);
        choices.SetBounds(body.X, y, body.Width, choices.ContentHeight);
    }

    Row ToRow(string name, string purpose, string role) => new(
    [
        new TextCell(name),
        new TextCell(purpose, Tone: Tone.Muted),
        new ButtonsCell(new CellButton("Choose", "Choose " + name, _ => Choose(role), ButtonKind.Primary))
    ]);

    void Choose(string role)
    {
        Choice = role;
        Close();
    }
}

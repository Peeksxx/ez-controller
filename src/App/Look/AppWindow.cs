namespace EzController.App;

abstract class AppWindow : ThemedForm
{
    const int BodyPadding = 20;

    protected AppWindow(string title, string context, Steps steps, Size size) : base(title, size)
    {
        Header = new HeaderBar(context);
        StepLine = new StepLine(steps);
        Status = new StatusBar();
        Controls.AddRange([Header, StepLine, Status]);
    }

    protected HeaderBar Header { get; }

    protected StepLine StepLine { get; }

    protected StatusBar Status { get; }

    protected abstract void ArrangeBody(Rectangle body);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var width = ClientSize.Width;
        var header = this.Px(HeaderBar.BarHeight);
        var steps = this.Px(Steps.StripHeight);
        var status = this.Px(StatusBar.BarHeight);
        Header.SetBounds(0, 0, width, header);
        StepLine.SetBounds(0, header, width, steps);
        Status.SetBounds(0, ClientSize.Height - status, width, status);
        var body = Rectangle.FromLTRB(0, header + steps, width, ClientSize.Height - status);
        ArrangeBody(Rectangle.Inflate(body, -this.Px(BodyPadding), -this.Px(BodyPadding)));
    }
}

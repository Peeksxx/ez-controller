namespace EzController.App;

sealed class TableView : Panel
{
    const int ButtonGap = 6;

    readonly Column[] columns;
    readonly List<TableButton> buttons = [];
    Row[] rows = [];

    public TableView(params Column[] columns)
    {
        this.columns = columns;
        AccessibleRole = AccessibleRole.Table;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        AutoScroll = true;
    }

    public int ContentHeight => Table.HeightOf(rows.Length, Draw.ScaleOf(this));

    Rectangle Content => new(0, AutoScrollPosition.Y, ClientSize.Width, ContentHeight);

    public void Show(Row[] content)
    {
        rows = content;
        var wanted = rows.SelectMany(row => row.Cells.OfType<ButtonsCell>()).SelectMany(cell => cell.Buttons).ToArray();
        SuspendLayout();
        while (buttons.Count < wanted.Length)
        {
            var button = new TableButton();
            buttons.Add(button);
            Controls.Add(button.Control);
        }
        while (buttons.Count > wanted.Length)
        {
            buttons[^1].Control.Dispose();
            buttons.RemoveAt(buttons.Count - 1);
        }
        for (var i = 0; i < wanted.Length; i++)
            buttons[i].Show(wanted[i]);
        AccessibleDescription = string.Join(". ", rows.Select(Describe));
        AutoScrollMinSize = new Size(0, ContentHeight);
        ResumeLayout(false);
        PerformLayout();
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyScrollBars(Handle);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        PlaceButtons();
        base.OnLayout(e);
        PlaceButtons();
    }

    protected override void OnScroll(ScrollEventArgs e)
    {
        base.OnScroll(e);
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Right)
            return;
        var scale = Draw.ScaleOf(this);
        var edges = Table.Edges(columns, Content, scale);
        for (var row = 0; row < rows.Length; row++)
            if ((Table.CellBounds(edges, Content, row, 0, scale) with { X = 0, Width = Width }).Contains(e.Location))
                rows[row].ShowMenu?.Invoke(this, e.Location);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var palette = Theme.Current;
        Draw.Fill(e.Graphics, palette.Ground, ClientRectangle);
        Table.Paint(e.Graphics, Content, columns, rows, palette, Draw.ScaleOf(this));
    }

    void PlaceButtons()
    {
        var scale = Draw.ScaleOf(this);
        var edges = Table.Edges(columns, Content, scale);
        var next = 0;
        for (var row = 0; row < rows.Length; row++)
            for (var column = 0; column < columns.Length; column++)
                if (rows[row].Cells[column] is ButtonsCell cell)
                {
                    var bounds = Table.CellBounds(edges, Content, row, column, scale);
                    var x = bounds.Left + this.Px(Table.CellPadding);
                    foreach (var _ in cell.Buttons)
                    {
                        var button = buttons[next++].Control;
                        button.BackColor = Theme.Current.Ground;
                        var size = button.GetPreferredSize(Size.Empty);
                        x = button.Place(x, bounds.Top + (bounds.Height - size.Height) / 2) + this.Px(ButtonGap);
                    }
                }
    }

    static string Describe(Row row) => string.Join(", ", row.Cells.Select(cell => cell switch
    {
        TextCell text => text.Note.Length == 0 ? text.Text : text.Text + " " + text.Note,
        StatusCell status => status.Text,
        KeysCell keys => string.Join(" ", keys.Keys),
        _ => ""
    }).Where(text => text.Length != 0));

    sealed class TableButton
    {
        Action<Control>? run;

        public TableButton() => Control.Click += (_, _) => run?.Invoke(Control);

        public FlatButton Control { get; } = new("");

        public void Show(CellButton content)
        {
            run = content.Run;
            Control.Text = content.Text;
            Control.AccessibleName = content.Description;
            Control.Kind = content.Kind;
            Control.Enabled = content.IsEnabled;
        }
    }
}

namespace EzController.App;

sealed record Column(string Title, int Width = 0);

abstract record Cell;

sealed record TextCell(string Text, string Note = "", Tone Tone = Tone.Text) : Cell;

sealed record StatusCell(Tone Tone, string Text) : Cell;

sealed record KeysCell(params string[] Keys) : Cell;

sealed record ButtonsCell(params CellButton[] Buttons) : Cell;

sealed record CellButton(string Text, string Description, Action<Control> Run, ButtonKind Kind = ButtonKind.Normal,
    bool IsEnabled = true);

sealed record Row(Cell[] Cells, bool IsActive = false, Action<Control, Point>? ShowMenu = null);

static class Table
{
    public const int HeaderHeight = 30;
    public const int RowHeight = 40;
    public const int CellPadding = 12;
    const int DotGap = 12;
    const int NoteGap = 10;

    public static int HeightOf(int rows, float scale) =>
        Draw.Px(HeaderHeight, scale) + rows * Draw.Px(RowHeight, scale) + Draw.Hairline(scale);

    public static int[] Edges(Column[] columns, Rectangle bounds, float scale)
    {
        var fixedWidth = columns.Sum(column => Draw.Px(column.Width, scale));
        var edges = new int[columns.Length + 1];
        edges[0] = bounds.Left;
        for (var i = 0; i < columns.Length; i++)
            edges[i + 1] = edges[i] + (columns[i].Width == 0 ? bounds.Width - fixedWidth : Draw.Px(columns[i].Width, scale));
        return edges;
    }

    public static Rectangle CellBounds(int[] edges, Rectangle bounds, int row, int column, float scale)
    {
        var height = Draw.Px(RowHeight, scale);
        var top = bounds.Top + Draw.Px(HeaderHeight, scale) + row * height;
        return Rectangle.FromLTRB(edges[column], top, edges[column + 1], top + height);
    }

    public static void Paint(Graphics g, Rectangle bounds, Column[] columns, IReadOnlyList<Row> rows, Palette palette,
        float scale)
    {
        var edges = Edges(columns, bounds, scale);
        var header = Draw.Px(HeaderHeight, scale);
        var padding = Draw.Px(CellPadding, scale);
        var line = Draw.Hairline(scale);
        var bottom = bounds.Top + HeightOf(rows.Count, scale);

        Draw.Fill(g, palette.Panel, bounds with { Height = header });
        for (var column = 0; column < columns.Length; column++)
            Draw.Text(g, columns[column].Title, TextStyle.BodyStrong, palette.Text,
                Rectangle.FromLTRB(edges[column] + padding, bounds.Top, edges[column + 1], bounds.Top + header), scale);
        for (var row = 0; row < rows.Count; row++)
        {
            var area = CellBounds(edges, bounds, row, 0, scale) with { Width = bounds.Width };
            Draw.Fill(g, rows[row].IsActive ? palette.Selection : palette.Ground, area);
            for (var column = 0; column < columns.Length; column++)
            {
                var cell = CellBounds(edges, bounds, row, column, scale);
                PaintCell(g, rows[row].Cells[column], Rectangle.FromLTRB(cell.Left + padding, cell.Top, cell.Right - padding / 2,
                    cell.Bottom), palette, scale);
            }
            Draw.HorizontalLine(g, palette.Border, bounds.Left, bounds.Right, area.Top, scale);
        }
        Draw.HorizontalLine(g, palette.Border, bounds.Left, bounds.Right, bounds.Top, scale);
        Draw.HorizontalLine(g, palette.Border, bounds.Left, bounds.Right, bottom - line, scale);
        for (var column = 0; column <= columns.Length; column++)
            if (column == 0 || column == columns.Length || columns[column - 1].Title.Length + columns[column].Title.Length > 0)
                Draw.VerticalLine(g, palette.Border, Math.Min(edges[column], bounds.Right - line), bounds.Top, bottom, scale);
    }

    static void PaintCell(Graphics g, Cell cell, Rectangle bounds, Palette palette, float scale)
    {
        switch (cell)
        {
            case TextCell { Text: var text, Note: var note, Tone: var tone }:
                Draw.Text(g, text, TextStyle.Body, palette.Of(tone), bounds, scale);
                var used = Draw.Measure(text, TextStyle.Body, scale).Width + Draw.Px(NoteGap, scale);
                if (note.Length != 0 && used < bounds.Width)
                    Draw.Text(g, note, TextStyle.Small, palette.Muted,
                        Rectangle.FromLTRB(bounds.Left + used, bounds.Top, bounds.Right, bounds.Bottom), scale);
                break;
            case StatusCell { Tone: var tone, Text: var text }:
                Draw.Dot(g, palette.Of(tone), bounds.Left, bounds.Top + bounds.Height / 2f, scale);
                Draw.Text(g, text, TextStyle.Body, palette.Text,
                    Rectangle.FromLTRB(bounds.Left + Draw.Px(DotGap, scale), bounds.Top, bounds.Right, bounds.Bottom), scale);
                break;
            case KeysCell { Keys: var keys }:
                Draw.Keys(g, palette, bounds.Left, bounds.Top + bounds.Height / 2, scale, keys);
                break;
        }
    }
}

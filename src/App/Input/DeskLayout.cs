using EzController.Core;

namespace EzController.App;

static class DeskLayout
{
    const int EntryInset = 3;

    public static int Primary(DisplayRect[] displays) =>
        Math.Max(0, Array.FindIndex(displays, display => display.Contains(0, 0)));

    public static int IndexAt(DisplayRect[] displays, Point position) =>
        Array.FindIndex(displays, display => display.Contains(position.X, position.Y));

    public static Point Center(DisplayRect display) =>
        new(display.X + display.Width / 2, display.Y + display.Height / 2);

    public static double HeightAt(DisplayRect[] displays, int y)
    {
        var (top, span) = Rows(displays);
        return (y - top) / (double)Math.Max(1, span);
    }

    public static Point Enter(DisplayRect[] displays, int direction, double height)
    {
        var (top, span) = Rows(displays);
        var y = top + (int)Math.Round(height * span);
        var edge = displays.OrderBy(display => Math.Abs(Math.Clamp(y, display.Y, display.Bottom - 1) - y))
            .ThenBy(display => direction > 0 ? display.X : -display.Right).First();
        var inset = Math.Min(EntryInset, edge.Width - 1);
        var x = direction > 0 ? edge.X + inset : edge.Right - 1 - inset;
        return new Point(x, Math.Clamp(y, edge.Y, edge.Bottom - 1));
    }

    public static Point Step(DisplayRect[] displays, Point start, int dx, int dy, out int exit)
    {
        exit = 0;
        var current = displays.First(display => display.Contains(start.X, start.Y));
        var x = start.X + dx;
        var y = start.Y + dy;
        if (displays.Any(display => display.Contains(x, y)))
            return new Point(x, y);

        var row = Math.Clamp(y, current.Y, current.Bottom - 1);
        var column = Math.Clamp(x, current.X, current.Right - 1);
        if (x != column)
        {
            if (NextInRow(displays, current, row, right: dx > 0) is { } beside)
            {
                var landing = dx > 0 ? beside.X + x - current.Right : beside.Right + x - current.X;
                return new Point(Math.Clamp(landing, beside.X, beside.Right - 1), row);
            }
            exit = Math.Sign(dx);
        }
        if (y != row && NextInColumn(displays, current, column, down: dy > 0) is { } stacked)
        {
            exit = 0;
            var landing = dy > 0 ? stacked.Y + y - current.Bottom : stacked.Bottom + y - current.Y;
            return new Point(column, Math.Clamp(landing, stacked.Y, stacked.Bottom - 1));
        }
        return new Point(column, row);
    }

    static (int Top, int Span) Rows(DisplayRect[] displays)
    {
        var top = displays.Min(display => display.Y);
        return (top, displays.Max(display => display.Bottom) - top - 1);
    }

    static DisplayRect? NextInRow(DisplayRect[] displays, DisplayRect current, int row, bool right) =>
        displays.Where(display => row >= display.Y && row < display.Bottom &&
                (right ? display.X >= current.Right : display.Right <= current.X))
            .MinBy(display => right ? display.X : -display.Right);

    static DisplayRect? NextInColumn(DisplayRect[] displays, DisplayRect current, int column, bool down) =>
        displays.Where(display => column >= display.X && column < display.Right &&
                (down ? display.Y >= current.Bottom : display.Bottom <= current.Y))
            .MinBy(display => down ? display.Y : -display.Bottom);
}

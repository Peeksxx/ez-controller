using EzController.Core;

namespace EzController.App;

sealed class PickerState
{
    const double Reach = 220;

    readonly Computer?[] computers;
    double x;
    double y;

    public PickerState(int side, Point anchor, Computer[] others)
    {
        Side = side;
        Anchor = anchor;
        computers = [.. others, null, null];
        Items =
        [
            .. others.Select(computer => new PickerItem(PickerItem.Computer, PickerLabel.Join(computer.Number, computer.Name), computer.Displays)),
            new PickerItem(PickerItem.Laptop, "This laptop", []),
            new PickerItem(PickerItem.Cancel, "Cancel", [])
        ];
    }

    public int Side { get; }

    public Point Anchor { get; }

    public PickerItem[] Items { get; }

    public int Selected { get; private set; } = -1;

    public PickerItem? Choice => Selected < 0 ? null : Items[Selected];

    public Computer? ChosenComputer => Selected < 0 ? null : computers[Selected];

    public void Move(int dx, int dy)
    {
        x += dx;
        y += dy;
        var length = Math.Sqrt(x * x + y * y);
        if (length > Reach)
        {
            x *= Reach / length;
            y *= Reach / length;
        }
        Selected = Picker.Choose(Side, x, y, Items.Length);
    }
}

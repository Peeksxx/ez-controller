namespace EzController.Core;

public static class Picker
{
    const double DeadZone = 44;
    const double DegreesPerItem = 24;
    const double MaximumSpread = 62;

    public static double Angle(int index, int count)
    {
        if (count <= 1)
            return 0;
        var spread = Math.Min(MaximumSpread, DegreesPerItem * (count - 1));
        return (-spread + 2 * spread * index / (count - 1)) * Math.PI / 180;
    }

    public static int Choose(int side, double x, double y, int count)
    {
        var inward = -side * x;
        if (count < 1 || x * x + y * y < DeadZone * DeadZone || inward <= -DeadZone / 2)
            return -1;
        var angle = Math.Atan2(y, Math.Max(inward, 0.001));
        return Enumerable.Range(0, count).MinBy(index => Math.Abs(angle - Angle(index, count)));
    }
}

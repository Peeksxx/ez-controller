using EzController.Core;

namespace EzController.App;

sealed class EdgePressure
{
    const double Goal = 700;
    const double DecayPerSecond = 520;
    const double RetreatFactor = 4;
    const int DisplaySteps = 50;

    double pressure;

    public int Side { get; private set; }

    public bool IsFull => pressure >= Goal;

    public int Level => (int)Math.Min(OverlayState.FullPressure,
        Math.Round(pressure / Goal * DisplaySteps) * (OverlayState.FullPressure / DisplaySteps));

    public void Push(int side, int distance)
    {
        if (side != Side)
        {
            pressure = 0;
            Side = side;
        }
        pressure += Math.Abs(distance);
    }

    public void Retreat(int distance)
    {
        if (Side != 0 && Math.Sign(distance) == -Side)
            pressure = Math.Max(0, pressure - Math.Abs(distance) * RetreatFactor);
    }

    public void Decay(double seconds)
    {
        if (pressure <= 0)
            return;
        pressure = Math.Max(0, pressure - DecayPerSecond * seconds);
        if (pressure == 0)
            Side = 0;
    }

    public void Reset()
    {
        pressure = 0;
        Side = 0;
    }
}

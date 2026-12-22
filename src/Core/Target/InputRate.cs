using System.Diagnostics;

namespace EzController.Core;

sealed class InputRate
{
    long previous = Stopwatch.GetTimestamp();
    double available = Limits.InputBurst;

    public bool Accept()
    {
        var now = Stopwatch.GetTimestamp();
        var refill = Stopwatch.GetElapsedTime(previous, now).TotalSeconds * Limits.InputsPerSecond;
        available = Math.Min(Limits.InputBurst, available + refill);
        previous = now;
        return --available >= 0;
    }
}

namespace EzController.Core;

public static class Limits
{
    public const int Port = 39473;
    public const int Targets = 8;
    public const int KeyboardQueue = 128;
    public const int InputBurst = KeyboardQueue + 32;
    public const int InputsPerSecond = 600;
    public const int ScrollSteps = 12;
    public const int MouseButtons = 5;

    public static readonly TimeSpan TlsHandshake = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan Handshake = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan Probe = TimeSpan.FromMilliseconds(1500);
    public static readonly TimeSpan Approval = TimeSpan.FromSeconds(90);
    public static readonly TimeSpan Pairing = TimeSpan.FromMinutes(4);
    public static readonly TimeSpan Idle = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan Session = TimeSpan.FromHours(8);
    public static readonly TimeSpan HeartbeatInterval = TimeSpan.FromMilliseconds(125);
    public static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan HeldInput = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan ActivityInterval = TimeSpan.FromSeconds(1);

    public static CancellationTokenSource WithLimit(this CancellationToken stop, TimeSpan limit)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(stop);
        source.CancelAfter(limit);
        return source;
    }
}

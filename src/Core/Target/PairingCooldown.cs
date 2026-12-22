namespace EzController.Core;

sealed class PairingCooldown(TimeProvider clock)
{
    static readonly TimeSpan AfterCancel = TimeSpan.FromSeconds(3);
    static readonly TimeSpan AfterRefusal = TimeSpan.FromSeconds(30);

    volatile Wait? last;

    public bool IsActive => last is { } wait && clock.GetElapsedTime(wait.Since) < wait.Length;

    public void Start(bool cancelledByLaptop)
    {
        var isRepeat = last is { } wait && clock.GetElapsedTime(wait.Since) < AfterRefusal;
        last = new Wait(clock.GetTimestamp(), cancelledByLaptop && !isRepeat ? AfterCancel : AfterRefusal);
    }

    sealed record Wait(long Since, TimeSpan Length);
}

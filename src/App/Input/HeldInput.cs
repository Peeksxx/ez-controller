using System.Diagnostics;

namespace EzController.App;

static class HeldInput
{
    const int FirstMouseButton = 0x01;
    const int PollMilliseconds = 15;
    static readonly TimeSpan Patience = TimeSpan.FromSeconds(1);

    public static async Task<string?> WaitForRelease()
    {
        var started = Stopwatch.GetTimestamp();
        while (Find() is { } held)
        {
            if (Stopwatch.GetElapsedTime(started) > Patience)
                return ((Keys)held).ToString();
            await Task.Delay(PollMilliseconds);
        }
        return null;
    }

    public static bool IsAnyHeld() => Find() is not null;

    static int? Find()
    {
        for (var key = FirstMouseButton; key <= VirtualKeys.LastKeyboardKey; key++)
            if (NativeDesktop.IsKeyDown(key))
                return key;
        return null;
    }
}

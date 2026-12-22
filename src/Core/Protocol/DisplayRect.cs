using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace EzController.Core;

public sealed record DisplayRect(int X, int Y, int Width, int Height)
{
    const int MaximumSize = 16384;
    const int MaximumCount = 16;

    [JsonIgnore]
    public int Right => X + Width;

    [JsonIgnore]
    public int Bottom => Y + Height;

    [JsonIgnore]
    public bool IsValid => IsCoordinate(X) && IsCoordinate(Y) &&
        Width is > 0 and <= MaximumSize && Height is > 0 and <= MaximumSize &&
        Right <= short.MaxValue + 1 && Bottom <= short.MaxValue + 1;

    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;

    public static bool IsCoordinate(int value) => value is >= short.MinValue and <= short.MaxValue;

    public static bool IsValidSet([NotNullWhen(true)] DisplayRect[]? displays) =>
        displays is { Length: >= 1 and <= MaximumCount } && displays.All(display => display is { IsValid: true });
}

using System.Text.Json.Serialization;

namespace EzController.Core;

public sealed record OverlayState(int Side, int X, int Y, int Pressure, PickerItem[]? Items = null, int Selected = -1)
{
    public const int FullPressure = 1000;
    const int FixedItems = 2;

    [JsonIgnore]
    public bool IsValid => Side is -1 or 1 && Pressure is >= 0 and <= FullPressure &&
        DisplayRect.IsCoordinate(X) && DisplayRect.IsCoordinate(Y) && HasValidSelection;

    bool HasValidSelection => Items is null
        ? Selected == -1
        : Items.Length is >= 1 and <= Limits.Targets + FixedItems &&
            Items.All(item => item is { IsValid: true }) && Selected >= -1 && Selected < Items.Length;
}

public sealed record PickerItem(string Kind, string Name, DisplayRect[] Displays)
{
    public const string Computer = "computer";
    public const string Laptop = "laptop";
    public const string Cancel = "cancel";

    [JsonIgnore]
    public bool IsValid => Names.IsValid(Name) && Kind switch
    {
        Computer => DisplayRect.IsValidSet(Displays),
        Laptop or Cancel => Displays is { Length: 0 },
        _ => false
    };
}

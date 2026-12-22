using EzController.Core;

namespace EzController.App;

static class PickerLabel
{
    const string Gap = "  ";

    public static string Join(int number, string name)
    {
        var label = number + Gap + name;
        return Names.IsValid(label) ? label : name;
    }

    public static (string Badge, string Name) Split(string label)
    {
        var gap = label.IndexOf(Gap, StringComparison.Ordinal);
        return gap > 0 && label.AsSpan(0, gap).IndexOfAnyExceptInRange('0', '9') < 0
            ? (label[..gap], label[(gap + Gap.Length)..])
            : (label.EnumerateRunes().First().ToString(), label);
    }
}

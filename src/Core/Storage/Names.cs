using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace EzController.Core;

public static class Names
{
    const int MaximumLength = 48;
    const int MaximumMarks = 2;
    const string Fallback = "PC";

    public static string Local => IsValid(Environment.MachineName) ? Environment.MachineName : Fallback;

    public static bool IsValid([NotNullWhen(true)] string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > MaximumLength || name != name.Trim())
            return false;
        var hasLetter = false;
        var marks = 0;
        foreach (var rune in name.EnumerateRunes())
        {
            if (IsInvisible(rune))
                return false;
            if (Rune.IsLetterOrDigit(rune))
            {
                hasLetter = true;
                marks = 0;
            }
            else if (rune.Value == ' ' || Rune.IsPunctuation(rune))
                marks = MaximumMarks;
            else if (!hasLetter || ++marks > MaximumMarks || !IsCombiningMark(rune))
                return false;
        }
        return hasLetter && name.IsNormalized(NormalizationForm.FormC);
    }

    public static bool AreSame(string first, string second) => string.Equals(
        first.Normalize(NormalizationForm.FormKC), second.Normalize(NormalizationForm.FormKC),
        StringComparison.OrdinalIgnoreCase);

    static bool IsInvisible(Rune rune) => rune.Value is 0x115f or 0x1160 or 0x3164 or 0xffa0 or 0x2800 or 0x034f or 0xfffd
        or >= 0x180b and <= 0x180f or >= 0xfe00 and <= 0xfe0f or >= 0xe0100 and <= 0xe01ef;

    static bool IsCombiningMark(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
}

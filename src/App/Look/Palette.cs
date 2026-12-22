namespace EzController.App;

enum Tone
{
    Text,
    Muted,
    Accent,
    Good,
    Warning,
    Danger
}

sealed record Palette(
    bool IsDark,
    Color Accent,
    Color Ground,
    Color Text,
    Color Muted,
    Color Faint,
    Color Border,
    Color StrongBorder,
    Color Panel,
    Color Hover,
    Color Selection,
    Color Good,
    Color Warning,
    Color Danger)
{
    public static readonly Palette Light = new(
        IsDark: false,
        Accent: Color.FromArgb(0x1d, 0x72, 0xe8),
        Ground: Color.FromArgb(0xff, 0xff, 0xff),
        Text: Color.FromArgb(0x22, 0x22, 0x22),
        Muted: Color.FromArgb(0x6e, 0x6e, 0x6e),
        Faint: Color.FromArgb(0x9a, 0x9a, 0x9a),
        Border: Color.FromArgb(0xe4, 0xe4, 0xe4),
        StrongBorder: Color.FromArgb(0xd0, 0xd0, 0xd0),
        Panel: Color.FromArgb(0xf5, 0xf5, 0xf4),
        Hover: Color.FromArgb(0xf2, 0xf2, 0xf2),
        Selection: Color.FromArgb(0xcf, 0xe0, 0xf8),
        Good: Color.FromArgb(0x2e, 0x85, 0x46),
        Warning: Color.FromArgb(0x95, 0x60, 0x00),
        Danger: Color.FromArgb(0xc4, 0x37, 0x2f));

    public static readonly Palette Dark = new(
        IsDark: true,
        Accent: Color.FromArgb(0x5c, 0x9f, 0xf2),
        Ground: Color.FromArgb(0x1e, 0x1e, 0x1e),
        Text: Color.FromArgb(0xd4, 0xd4, 0xd4),
        Muted: Color.FromArgb(0x8f, 0x8f, 0x8f),
        Faint: Color.FromArgb(0x6f, 0x6f, 0x6f),
        Border: Color.FromArgb(0x33, 0x33, 0x33),
        StrongBorder: Color.FromArgb(0x45, 0x45, 0x45),
        Panel: Color.FromArgb(0x26, 0x26, 0x26),
        Hover: Color.FromArgb(0x2a, 0x2a, 0x2a),
        Selection: Color.FromArgb(0x2b, 0x4a, 0x70),
        Good: Color.FromArgb(0x5f, 0xb3, 0x74),
        Warning: Color.FromArgb(0xd9, 0xa4, 0x41),
        Danger: Color.FromArgb(0xe0, 0x68, 0x5f));

    public Color Of(Tone tone) => tone switch
    {
        Tone.Muted => Muted,
        Tone.Accent => Accent,
        Tone.Good => Good,
        Tone.Warning => Warning,
        Tone.Danger => Danger,
        _ => Text
    };
}

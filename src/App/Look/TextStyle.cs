namespace EzController.App;

enum FontKind
{
    Regular,
    Strong,
    Mono
}

readonly record struct TextStyle(float Pixels, FontKind Kind = FontKind.Regular)
{
    const string RegularFamily = "Segoe UI";
    const string StrongFamily = "Segoe UI Semibold";
    const string MonoFamily = "Cascadia Mono";
    const string MonoFallback = "Consolas";

    static readonly Dictionary<(TextStyle Style, float Scale), Font> Cache = [];
    static readonly string Mono =
        FontFamily.Families.Any(family => family.Name == MonoFamily) ? MonoFamily : MonoFallback;

    public static readonly TextStyle Body = new(13);
    public static readonly TextStyle BodyStrong = new(13, FontKind.Strong);
    public static readonly TextStyle Small = new(12);
    public static readonly TextStyle SmallStrong = new(12, FontKind.Strong);
    public static readonly TextStyle Heading = new(17, FontKind.Strong);
    public static readonly TextStyle Title = new(23, FontKind.Strong);
    public static readonly TextStyle Key = new(12, FontKind.Mono);
    public static readonly TextStyle Code = new(30, FontKind.Mono);

    public Font At(float scale)
    {
        if (Cache.TryGetValue((this, scale), out var font))
            return font;
        var family = Kind switch
        {
            FontKind.Strong => StrongFamily,
            FontKind.Mono => Mono,
            _ => RegularFamily
        };
        return Cache[(this, scale)] = new Font(family, Pixels * scale, FontStyle.Regular, GraphicsUnit.Pixel);
    }
}

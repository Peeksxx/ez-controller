using System.Drawing.Drawing2D;
using System.Globalization;
using System.Xml.Linq;

namespace EzController.App;

static class Brand
{
    public const string Name = "EZ-Controller";
    const string IconResource = "icon.ico";
    const string LogoResource = "logo.svg";
    const float MarkHeight = 25;

    static readonly (GraphicsPath Shape, Color Color) Mark = LoadMark();

    public static Icon Icon { get; } = LoadIcon();

    public static int PaintMark(Graphics g, int left, int centerY, float scale)
    {
        var bounds = Mark.Shape.GetBounds();
        var ratio = MarkHeight * scale / bounds.Height;
        using var brush = new SolidBrush(Mark.Color);
        Draw.Smooth(g, () =>
        {
            g.TranslateTransform(left, centerY - bounds.Height * ratio / 2);
            g.ScaleTransform(ratio, ratio);
            g.FillPath(brush, Mark.Shape);
        });
        return left + (int)MathF.Ceiling(bounds.Width * ratio);
    }

    static (GraphicsPath, Color) LoadMark()
    {
        using var stream = Open(LogoResource);
        var drawing = XDocument.Load(stream).Root!.Elements().Single();
        var shape = new GraphicsPath(FillMode.Winding);
        foreach (var outline in drawing.Attribute("d")!.Value.Split('M', StringSplitOptions.RemoveEmptyEntries))
            shape.AddPolygon(outline.TrimEnd('Z').Split('L').Select(ParsePoint).ToArray());
        return (shape, ColorTranslator.FromHtml(drawing.Attribute("fill")!.Value));
    }

    static PointF ParsePoint(string text)
    {
        var parts = text.Split(' ');
        return new PointF(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    static Icon LoadIcon()
    {
        using var stream = Open(IconResource);
        return new Icon(stream);
    }

    static Stream Open(string resource) => typeof(Brand).Assembly.GetManifestResourceStream(resource)
        ?? throw new InvalidOperationException("The app file " + resource + " is missing.");
}

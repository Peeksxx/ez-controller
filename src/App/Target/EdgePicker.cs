using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using EzController.Core;

namespace EzController.App;

sealed class EdgePicker
{
    const float GripWidth = 21;
    const float GripHeight = 42;
    const float NearestArc = 72;
    const float ButtonGap = 33;
    const float ButtonRadius = 18;
    const float ChosenRadius = 21;
    const float ChosenOffset = 6;
    const float SymbolWidth = 1.7f;
    const float LabelGap = 6;
    const float LabelHeight = 26;
    const float LabelPadding = 10;
    const float LabelCorner = 2;
    const float LongestLabel = 260;
    const float TextLift = 1;
    const float Room = 2;
    const TextRenderingHint TextHint = TextRenderingHint.AntiAliasGridFit;

    static readonly TextStyle Badge = new(16, FontKind.Strong);

    readonly OverlayState state;
    readonly PickerItem[] items;
    readonly float scale;
    readonly Palette palette;
    readonly Size size;
    readonly float arc;
    readonly float[] labelWidths;

    EdgePicker(OverlayState state, float scale, Palette palette)
    {
        this.state = state;
        this.scale = scale;
        this.palette = palette;
        items = state.Items ?? [];
        arc = ArcFor(items.Length) * scale;
        labelWidths = MeasureLabels();
        size = Size.Ceiling(items.Length == 0
            ? new SizeF((GripWidth + Room) * scale, (GripHeight + Room * 2) * scale)
            : new SizeF(
                arc + (ChosenOffset + ChosenRadius + LabelGap + Room) * scale + labelWidths.Max(),
                (arc + (ChosenOffset + ChosenRadius + Room) * scale) * 2));
    }

    public static Bitmap Paint(OverlayState state, float scale, Palette palette)
    {
        var picker = new EdgePicker(state, scale, palette);
        var image = new Bitmap(picker.size.Width, picker.size.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.TextRenderingHint = TextHint;
        picker.PaintGrip(g);
        for (var index = 0; index < picker.items.Length; index++)
            picker.PaintButton(g, index);
        return image;
    }

    static float ArcFor(int count)
    {
        if (count < 2)
            return NearestArc;
        var closest = Math.Sin(Picker.Angle(count - 1, count)) - Math.Sin(Picker.Angle(count - 2, count));
        return Math.Max(NearestArc, ButtonGap / (float)closest);
    }

    void PaintGrip(Graphics g)
    {
        var shown = items.Length == 0 ? state.Pressure / (float)OverlayState.FullPressure : 1;
        var width = GripWidth * scale * shown;
        var height = GripHeight * scale * (1 + shown) / 2;
        var edge = At(0, 0);
        using var fill = new SolidBrush(palette.Text);
        using var outline = new Pen(palette.Ground, Draw.Hairline(scale));
        var shape = new RectangleF(edge.X - width, edge.Y - height / 2, width * 2, height);
        g.FillEllipse(fill, shape);
        g.DrawEllipse(outline, shape);
    }

    void PaintButton(Graphics g, int index)
    {
        var item = items[index];
        var isChosen = index == state.Selected;
        var angle = Picker.Angle(index, items.Length);
        var distance = arc + (isChosen ? ChosenOffset * scale : 0);
        var center = At(distance * (float)Math.Cos(angle), distance * (float)Math.Sin(angle));
        var radius = (isChosen ? ChosenRadius : ButtonRadius) * scale;
        var ink = isChosen ? palette.Ground : item.Kind == PickerItem.Cancel ? palette.Muted : palette.Text;

        using var fill = new SolidBrush(isChosen ? palette.Text : palette.Ground);
        using var outline = new Pen(isChosen ? palette.Ground : palette.Faint, Draw.Hairline(scale));
        var circle = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
        g.FillEllipse(fill, circle);
        g.DrawEllipse(outline, circle);
        PaintSymbol(g, item, center, ink);
        if (isChosen)
            PaintLabel(g, NameOf(item), labelWidths[index], center, radius);
    }

    void PaintSymbol(Graphics g, PickerItem item, PointF center, Color ink)
    {
        if (item.Kind == PickerItem.Computer)
        {
            PaintText(g, PickerLabel.Split(item.Name).Badge, Badge, ink,
                new RectangleF(center.X - ChosenRadius * scale, center.Y - ChosenRadius * scale,
                    ChosenRadius * 2 * scale, ChosenRadius * 2 * scale), StringAlignment.Center);
            return;
        }
        var before = g.Save();
        g.TranslateTransform(center.X, center.Y);
        g.ScaleTransform(scale, scale);
        using var pen = new Pen(ink, SymbolWidth)
        {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
        };
        if (item.Kind == PickerItem.Laptop)
        {
            g.DrawRectangle(pen, -6.5f, -5, 13, 8.5f);
            g.DrawLine(pen, -9, 6, 9, 6);
        }
        else
        {
            g.DrawLine(pen, -5, -5, 5, 5);
            g.DrawLine(pen, 5, -5, -5, 5);
        }
        g.Restore(before);
    }

    void PaintLabel(Graphics g, string name, float width, PointF center, float radius)
    {
        var gap = radius + LabelGap * scale;
        var left = state.Side > 0 ? center.X - gap - width : center.X + gap;
        var bounds = new RectangleF(left, center.Y - LabelHeight * scale / 2, width, LabelHeight * scale);
        using var shape = Draw.Rounded(bounds, LabelCorner * scale);
        using var fill = new SolidBrush(palette.Ground);
        using var outline = new Pen(palette.Faint, Draw.Hairline(scale));
        g.FillPath(fill, shape);
        g.DrawPath(outline, shape);
        PaintText(g, name, TextStyle.BodyStrong, palette.Text,
            RectangleF.Inflate(bounds, -LabelPadding * scale, 0), StringAlignment.Near);
    }

    void PaintText(Graphics g, string text, TextStyle style, Color color, RectangleF bounds, StringAlignment alignment)
    {
        using var brush = new SolidBrush(color);
        using var format = CreateFormat(alignment);
        bounds.Offset(0, -TextLift * scale);
        g.DrawString(text, style.At(scale), brush, bounds, format);
    }

    float[] MeasureLabels()
    {
        using var canvas = new Bitmap(1, 1);
        using var g = Graphics.FromImage(canvas);
        g.TextRenderingHint = TextHint;
        using var format = CreateFormat(StringAlignment.Near);
        var font = TextStyle.BodyStrong.At(scale);
        return items.Select(item => Math.Min(LongestLabel * scale, LabelPadding * 2 * scale +
            MathF.Ceiling(g.MeasureString(NameOf(item), font, PointF.Empty, format).Width) + 1)).ToArray();
    }

    static StringFormat CreateFormat(StringAlignment alignment) => new(StringFormat.GenericTypographic)
    {
        FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter,
        Alignment = alignment, LineAlignment = StringAlignment.Center
    };

    PointF At(float inward, float down) => new(state.Side > 0 ? size.Width - inward : inward, size.Height / 2f + down);

    static string NameOf(PickerItem item) =>
        item.Kind == PickerItem.Computer ? PickerLabel.Split(item.Name).Name : item.Name;
}

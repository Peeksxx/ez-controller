using System.Runtime.InteropServices;

namespace EzController.App;

abstract class LayeredWindow : Form
{
    const int TopMostStyle = 0x8;
    const int ClickThroughStyle = 0x20;
    const int ToolWindowStyle = 0x80;
    const int LayeredStyle = 0x80000;
    const int NoActivateStyle = 0x08000000;
    const int UsePixelAlpha = 2;
    const byte SourceAlpha = 1;
    const byte Opaque = 255;

    protected LayeredWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= TopMostStyle | ClickThroughStyle | ToolWindowStyle | LayeredStyle | NoActivateStyle;
            return parameters;
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected void Present(Bitmap image, Point location)
    {
        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var bitmap = image.GetHbitmap(Color.FromArgb(0));
        var previous = SelectObject(memory, bitmap);
        try
        {
            var size = image.Size;
            var origin = Point.Empty;
            var blend = new Blend { Alpha = Opaque, Format = SourceAlpha };
            UpdateLayeredWindow(Handle, screen, ref location, ref size, memory, ref origin, 0, ref blend, UsePixelAlpha);
        }
        finally
        {
            SelectObject(memory, previous);
            DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(0, screen);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct Blend
    {
        public byte Operation;
        public byte Flags;
        public byte Alpha;
        public byte Format;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern bool UpdateLayeredWindow(nint window, nint target, ref Point position, ref Size size, nint source,
        ref Point origin, int key, ref Blend blend, int flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern nint GetDC(nint window);

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern int ReleaseDC(nint window, nint context);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    static extern nint CreateCompatibleDC(nint context);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    static extern bool DeleteDC(nint context);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    static extern nint SelectObject(nint context, nint item);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    static extern bool DeleteObject(nint item);
}

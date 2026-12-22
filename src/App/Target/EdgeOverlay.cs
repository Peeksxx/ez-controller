using System.Runtime.InteropServices;
using EzController.Core;

namespace EzController.App;

sealed class EdgeOverlay : LayeredWindow
{
    const uint NearestMonitor = 2;

    int anchorY;
    bool isOpen;

    public void Show(OverlayState? state)
    {
        if (state is null)
        {
            isOpen = false;
            Hide();
            return;
        }
        if (!isOpen)
            anchorY = state.Y;
        isOpen = state.Items is not null;

        var anchor = new Point(state.X, state.Y);
        var monitor = Screen.FromPoint(anchor).Bounds;
        using var image = EdgePicker.Paint(state, ScaleAt(anchor), Theme.Current);
        var left = state.Side > 0 ? monitor.Right - image.Width : monitor.Left;
        var highest = Math.Max(monitor.Top, monitor.Bottom - image.Height);
        if (!Visible)
            Show();
        Present(image, new Point(left, Math.Clamp(anchorY - image.Height / 2, monitor.Top, highest)));
    }

    static float ScaleAt(Point point)
    {
        var monitor = MonitorFromPoint(point, NearestMonitor);
        return monitor != 0 && GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 && dpi > 0 ? dpi / 96f : 1;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern nint MonitorFromPoint(Point point, uint flags);

    [DllImport("shcore.dll", ExactSpelling = true)]
    static extern int GetDpiForMonitor(nint monitor, int kind, out uint horizontal, out uint vertical);
}

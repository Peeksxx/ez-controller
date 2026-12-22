using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace EzController.App;

static class Theme
{
    const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    const string LightAppsValue = "AppsUseLightTheme";
    const int DarkTitleBar = 20;
    const int BorderColor = 34;
    const int CaptionColor = 35;
    const int CaptionTextColor = 36;

    public static event Action? Changed;

    public static Palette Current { get; private set; } = Read();

    public static void Refresh()
    {
        var palette = Read();
        if (palette == Current)
            return;
        Current = palette;
        Changed?.Invoke();
    }

    public static void ApplyTitleBar(nint window)
    {
        SetAttribute(window, DarkTitleBar, Current.IsDark ? 1 : 0);
        SetAttribute(window, BorderColor, ColorTranslator.ToWin32(Current.StrongBorder));
        SetAttribute(window, CaptionColor, ColorTranslator.ToWin32(Current.Ground));
        SetAttribute(window, CaptionTextColor, ColorTranslator.ToWin32(Current.Text));
    }

    public static void ApplyScrollBars(nint control) =>
        SetWindowTheme(control, Current.IsDark ? "DarkMode_Explorer" : "Explorer", null);

    static Palette Read() => Registry.GetValue(PersonalizeKey, LightAppsValue, 1) is 0 ? Palette.Dark : Palette.Light;

    static void SetAttribute(nint window, int attribute, int value) =>
        DwmSetWindowAttribute(window, attribute, ref value, sizeof(int));

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int SetWindowTheme(nint window, string application, string? identifiers);
}

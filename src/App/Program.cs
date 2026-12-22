using System.Runtime.InteropServices;
using System.Security.Principal;
using EzController.Core;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace EzController.App;

static class Program
{
    [STAThread]
    static void Main(string[] arguments)
    {
        ApplicationConfiguration.Initialize();
        if (IsElevated())
        {
            MessageBox.Show("Open EZ-Controller normally, not with Run as administrator.", Brand.Name);
            return;
        }
        using var instance = new SingleInstance();
        if (!instance.IsFirst)
        {
            instance.ShowExisting();
            return;
        }
        try
        {
            RunRoles(instance, arguments.Contains(Autostart.BackgroundArgument));
        }
        catch (Exception error)
        {
            MessageBox.Show(ErrorText.Describe(error), Brand.Name);
        }
    }

    static bool IsElevated()
    {
        using var user = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
    }

    static void RunRoles(SingleInstance instance, bool startHidden)
    {
        var role = SettingsStore.ReadRole();
        if (role is null)
        {
            role = RoleWindow.Ask();
            startHidden = false;
            Remember(role);
        }
        while (role is not null)
        {
            role = role == Role.Controller ? RunController(instance) : RunTarget(instance, startHidden);
            startHidden = false;
            Remember(role);
        }
    }

    static string? RunController(SingleInstance instance)
    {
        using var window = new ControllerWindow(new SettingsStore(Role.Controller));
        using var wake = instance.OnWake(window.Reveal);
        Application.Run(window);
        return window.NextRole;
    }

    static string? RunTarget(SingleInstance instance, bool startHidden)
    {
        using var host = new TargetHost(new SettingsStore(Role.Target), startHidden);
        using var wake = instance.OnWake(host.Reveal);
        Application.Run(host);
        return host.NextRole;
    }

    static void Remember(string? role)
    {
        if (role is null)
            return;
        SettingsStore.WriteRole(role);
        Autostart.Set(role == Role.Target);
    }
}

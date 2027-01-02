using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace EcranLCD;

// Protocole des moteurs Glide 1.3.0 à 1.3.5 (fr4gout/glide, src/main.rs et src/panel.rs).
// Les réglages restent gérés et enregistrés par Glide.
internal static class GlideIntegration
{
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Glide";
    private const uint HotkeyMessage = 0x0312;
    private const uint TrayMessage = 0x8001;
    private const int LeftButtonUp = 0x0202;

    internal enum Availability { Missing, Unsupported, Stopped, Running }
    internal enum Command { ToggleCursor, IncreaseSize, DecreaseSize, ToggleFocus, OpenPanel }

    internal readonly record struct Settings(bool? CursorEnabled, int? Size, int? FocusMinutes);
    internal readonly record struct Status(Availability Availability, Settings Settings, TimeSpan FocusRemaining);

    internal static Status Read()
    {
        var (availability, window, _) = Locate();
        if (availability != Availability.Running)
            return new Status(availability, default, TimeSpan.Zero);

        string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Glide", "settings.txt");
        Settings settings = default;
        try
        {
            if (File.Exists(file))
                settings = ParseSettings(File.ReadLines(file));
        }
        catch (IOException)
        {
            // Glide peut être en train de remplacer son fichier de réglages.
        }
        catch (UnauthorizedAccessException)
        {
            // Les commandes restent disponibles sans afficher de réglages non vérifiés.
        }

        ulong end = (ulong)GetPropW(window, "GlideFocusEnd");
        ulong now = GetTickCount64();
        TimeSpan remaining = end > now && end - now <= 180 * 60 * 1000
            ? TimeSpan.FromMilliseconds(end - now) : TimeSpan.Zero;
        return new Status(availability, settings, remaining);
    }

    internal static Settings ParseSettings(IEnumerable<string> lines)
    {
        bool? enabled = null;
        int? size = null;
        int? focus = null;
        foreach (string line in lines)
        {
            int space = line.IndexOf(' ');
            if (space <= 0 || !uint.TryParse(line.AsSpan(space + 1).Trim(), NumberStyles.None,
                    CultureInfo.InvariantCulture, out uint value))
                continue;

            switch (line[..space])
            {
                case "on": enabled = value != 0; break;
                case "size": size = (int)Math.Clamp(value, 50u, 300u); break;
                case "focus": focus = (int)Math.Clamp(value, 1u, 180u); break;
            }
        }
        return new Settings(enabled, size, focus);
    }

    internal static bool SupportsVersion(string? text) =>
        Version.TryParse(text, out Version? version)
        && version is { Major: 1, Minor: 3, Build: >= 0 and <= 5, Revision: -1 or 0 };

    internal static bool Send(Command command)
    {
        var (availability, window, _) = Locate();
        if (availability != Availability.Running)
            return false;

        return command switch
        {
            Command.ToggleCursor => PostMessageW(window, HotkeyMessage, 1, 0),
            Command.IncreaseSize => PostMessageW(window, HotkeyMessage, 2, 0),
            Command.DecreaseSize => PostMessageW(window, HotkeyMessage, 3, 0),
            Command.ToggleFocus => PostMessageW(window, HotkeyMessage, 4, 0),
            Command.OpenPanel => PostMessageW(window, TrayMessage, 0, LeftButtonUp),
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
    }

    internal static bool Start()
    {
        var (availability, _, executable) = Locate();
        if (availability != Availability.Stopped || executable is null)
            return availability == Availability.Running;

        // Exécute par le bureau d’Explorer, avec ses droits, même si EcranLCD est élevé.
        Type? shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType is null)
            return false;
        dynamic? shell = Activator.CreateInstance(shellType);
        const int desktopWindow = 8; // SWC_DESKTOP
        const int needDispatch = 1; // SWFO_NEEDDISPATCH
        dynamic? desktop = shell?.Windows().FindWindowSW(0, 0, desktopWindow, 0, needDispatch);
        if (desktop is null)
            return false;
        desktop.Document.Application.ShellExecute(executable, "--quiet", Path.GetDirectoryName(executable), "open", 1);
        return true;
    }

    private static (Availability Availability, IntPtr Window, string? Executable) Locate()
    {
        using RegistryKey? installation = Registry.CurrentUser.OpenSubKey(UninstallKey);
        string? folder = installation?.GetValue("InstallLocation") as string;
        if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathFullyQualified(folder))
            return (Availability.Missing, IntPtr.Zero, null);
        string executable = Path.Combine(folder, "Glide.exe");
        if (!File.Exists(executable))
            return (Availability.Missing, IntPtr.Zero, null);
        if (!SupportsVersion(installation?.GetValue("DisplayVersion") as string))
            return (Availability.Unsupported, IntPtr.Zero, null);

        IntPtr window = FindWindowW("GlideCursor", null);
        if (window == IntPtr.Zero || NativeMethods.GetWindowThreadProcessId(window, out uint pid) == 0)
            return (Availability.Stopped, IntPtr.Zero, executable);

        try
        {
            using Process process = Process.GetProcessById((int)pid);
            if (string.Equals(process.MainModule?.FileName, Path.GetFullPath(executable), StringComparison.OrdinalIgnoreCase))
                return (Availability.Running, window, executable);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Glide peut se fermer entre la détection et la lecture du processus.
        }
        return (Availability.Stopped, IntPtr.Zero, null);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr FindWindowW(string className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nuint GetPropW(IntPtr window, string name);

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr window, uint message, nuint wParam, nint lParam);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern ulong GetTickCount64();
}

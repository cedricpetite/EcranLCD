using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace EcranLCD;

internal static class GameDetection
{
    private static readonly HashSet<string> KnownApplications = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "dwm", "LockApp", "ShellExperienceHost", "StartMenuExperienceHost",
        "SearchHost", "TextInputHost", "ApplicationFrameHost", "SnippingTool",
        "chrome", "msedge", "msedgewebview2", "firefox", "opera", "brave", "vivaldi",
        "vlc", "mpv", "potplayermini64", "wmplayer", "Video.UI", "Microsoft.Media.Player",
        "Microsoft.Photos", "Photos", "POWERPNT", "obs64",
    };

    internal readonly record struct Game(int Pid, string Name, DateTime StartedAt);

    internal static Game? ForegroundGame(IReadOnlyCollection<string> ignoredApplications)
    {
        IntPtr window = NativeMethods.GetForegroundWindow();
        if (window == IntPtr.Zero || IsIconic(window)
            || NativeMethods.GetWindowThreadProcessId(window, out uint pid) == 0
            || pid == 0 || pid == (uint)Environment.ProcessId)
            return null;

        if (!GetClientRect(window, out NativeMethods.WindowRect client))
            return null;
        var origin = Point.Empty;
        if (!ClientToScreen(window, ref origin))
            return null;

        Rectangle area = new(origin.X, origin.Y, client.Right - client.Left, client.Bottom - client.Top);
        if (!CoversMonitor(area, Screen.FromHandle(window).Bounds))
            return null;

        try
        {
            using Process process = Process.GetProcessById((int)pid);
            string name = process.ProcessName;
            if (IsIgnored(name, ignoredApplications) || process.HasExited)
                return null;

            DateTime startedAt = default;
            try
            {
                startedAt = process.StartTime;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                // Certains jeux refusent la lecture de l'heure de démarrage.
            }
            return new Game((int)pid, name, startedAt);
        }
        catch (Exception ex) when (ex is ArgumentException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    internal static bool CoversMonitor(Rectangle clientArea, Rectangle monitor) =>
        monitor.Width > 0 && monitor.Height > 0 && clientArea.Contains(monitor);

    internal static bool IsIgnored(string processName, IReadOnlyCollection<string> ignoredApplications) =>
        KnownApplications.Contains(processName) || ignoredApplications.Contains(processName, StringComparer.OrdinalIgnoreCase);

    internal static string[] LoadIgnoredApplications(string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(root ?? Program.SettingsKeyPath);
        return key?.GetValue("IgnoredGameApplications") is string[] names ? NormalizeNames(names) : [];
    }

    internal static string[] SaveIgnoredApplications(IEnumerable<string> names, string? root = null)
    {
        string[] normalized = NormalizeNames(names);
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(root ?? Program.SettingsKeyPath);
        if (normalized.Length == 0)
            key.DeleteValue("IgnoredGameApplications", throwOnMissingValue: false);
        else
            key.SetValue("IgnoredGameApplications", normalized, RegistryValueKind.MultiString);
        return normalized;
    }

    private static string[] NormalizeNames(IEnumerable<string> names) => names.Select(name => name.Trim())
        .Select(name => name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4].TrimEnd() : name)
        .Where(name => name.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(IntPtr window, out NativeMethods.WindowRect rect);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ClientToScreen(IntPtr window, ref Point point);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr window);
}

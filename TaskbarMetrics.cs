using System.Drawing;
using System.Globalization;
using Microsoft.Win32;

namespace EcranLCD;

internal sealed record TaskbarMetrics(long SampledAt, double Up, double Down, double Cpu, double Gpu,
    long? MemoryBytes, double Disk, long DailyBytes);

internal sealed record TaskbarFontSettings(string FamilyName, float SizePoints)
{
    internal const float DefaultSizePoints = 9f;

    internal static TaskbarFontSettings Default =>
        new(TemperatureTrayIcon.FontFamilyName, DefaultSizePoints);
}

internal static class TaskbarMonitorSettings
{
    // Réglages globaux : visibles même avec le profil « Par défaut » en lecture seule.
    private const string KeyPath = Program.SettingsKeyPath + @"\TaskbarMonitor";
    internal const float MinFontSizePoints = 6f;
    internal const float MaxFontSizePoints = 14f;

    private static string ResolveKeyPath(string? keyPath) => keyPath ?? KeyPath;

    internal static bool LoadVisible(string? keyPath = null)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveKeyPath(keyPath));
            return key?.GetValue("Visible") is 1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (lecture du réglage) : " + ex.Message);
            return false;
        }
    }

    internal static void SaveVisible(bool visible, string? keyPath = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveKeyPath(keyPath));
        key.SetValue("Visible", visible ? 1 : 0, RegistryValueKind.DWord);
    }

    internal static TaskbarFontSettings LoadFont(string? keyPath = null)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveKeyPath(keyPath));
            string? family = key?.GetValue("FontFamily") as string;
            string? size = key?.GetValue("FontSizePoints") as string;
            return float.TryParse(size, NumberStyles.Float, CultureInfo.InvariantCulture, out float points)
                ? NormalizeFont(family, points)
                : TaskbarFontSettings.Default;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (lecture de la police) : " + ex.Message);
            return TaskbarFontSettings.Default;
        }
    }

    internal static void SaveFont(TaskbarFontSettings settings, string? keyPath = null)
    {
        TaskbarFontSettings normalized = NormalizeFont(settings.FamilyName, settings.SizePoints);
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveKeyPath(keyPath));
        key.SetValue("FontFamily", normalized.FamilyName, RegistryValueKind.String);
        key.SetValue("FontSizePoints", normalized.SizePoints.ToString("0.##", CultureInfo.InvariantCulture),
            RegistryValueKind.String);
    }

    internal static TaskbarFontSettings NormalizeFont(string? familyName, float sizePoints)
    {
        string family = string.IsNullOrWhiteSpace(familyName)
            ? TaskbarFontSettings.Default.FamilyName
            : familyName.Trim();
        if (!float.IsFinite(sizePoints) || sizePoints <= 0)
            sizePoints = TaskbarFontSettings.Default.SizePoints;
        sizePoints = Math.Clamp(sizePoints, MinFontSizePoints, MaxFontSizePoints);
        try
        {
            using var fontFamily = new FontFamily(family);
            return new TaskbarFontSettings(fontFamily.Name, sizePoints);
        }
        catch (ArgumentException)
        {
            return TaskbarFontSettings.Default;
        }
    }

    internal static DailyTraffic LoadTraffic(string? keyPath = null)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveKeyPath(keyPath));
            return DailyTraffic.Parse(key?.GetValue("DailyTraffic") as string);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (lecture du trafic) : " + ex.Message);
            return new DailyTraffic();
        }
    }

    internal static void SaveTraffic(string value, string? keyPath = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveKeyPath(keyPath));
        key.SetValue("DailyTraffic", value, RegistryValueKind.String);
    }
}

internal sealed class DailyTraffic(DateOnly day = default, long bytes = 0)
{
    internal long Bytes { get; private set; } = bytes;
    private DateOnly _day = day;
    private string? _saved;
    private long _nextSave;

    internal static DailyTraffic Parse(string? stored)
    {
        string[] fields = stored?.Split(' ') ?? [];
        if (fields.Length != 2 || !DateOnly.TryParseExact(fields[0], "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            || date == default
            || !long.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out long total))
            return new DailyTraffic();

        return new DailyTraffic(date, total) { _saved = stored };
    }

    internal void Record(DateOnly day, long bytes)
    {
        if (day != _day)
        {
            _day = day;
            Bytes = 0;
        }
        Bytes += Math.Clamp(bytes, 0, long.MaxValue - Bytes);
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{_day:yyyy-MM-dd} {Bytes}");

    internal void SaveIfDue(long now, bool force = false)
    {
        if (_day == default || (!force && now < _nextSave))
            return;

        _nextSave = now + 60_000;
        string value = ToString();
        if (value == _saved)
            return;

        try
        {
            TaskbarMonitorSettings.SaveTraffic(value);
            _saved = value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (enregistrement du trafic) : " + ex.Message);
        }
    }
}

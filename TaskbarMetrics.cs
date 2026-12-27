using System.Drawing;
using System.Globalization;
using Microsoft.Win32;

namespace EcranLCD;

internal sealed record TaskbarMetrics(long SampledAt, double Up, double Down, double Cpu, double Gpu,
    long? MemoryBytes, double Disk, long DailyBytes)
{
    internal double? CpuPackageTemperature { get; init; }
    internal double? GpuCoreTemperature { get; init; }
    internal double? GpuHotspotTemperature { get; init; }
    internal double? SsdTemperature { get; init; }
    internal double? CpuClockMhz { get; init; }
    internal double? GpuClockMhz { get; init; }
    internal double? CpuWatts { get; init; }
    internal double? GpuWatts { get; init; }
    internal double? MemoryPercent { get; init; }
    internal double? VramBytes { get; init; }
    internal double? VramPercent { get; init; }
    internal double? DiskReadRate { get; init; }
    internal double? DiskWriteRate { get; init; }
    internal long? SystemDriveFreeBytes { get; init; }
    internal double? SystemDriveFreePercent { get; init; }
    internal double? PumpRpm { get; init; }
    internal double? CaseFanRpm { get; init; }
    internal double? GpuFanRpm { get; init; }
    internal double? LatencyMs { get; init; }
    internal double? PacketLossPercent { get; init; }
    internal double? WifiSignalPercent { get; init; }
    internal double? AudioVolumePercent { get; init; }
    internal bool? AudioMuted { get; init; }

    internal static double? Percentage(double? part, double total) =>
        part is >= 0 and < double.PositiveInfinity && total is > 0 and < double.PositiveInfinity
            ? Math.Min(part.Value / total, 1) * 100
            : null;

    internal static (long? FreeBytes, double? FreePercent) ReadSystemDriveSpace()
    {
        string? root = Path.GetPathRoot(Environment.SystemDirectory);
        if (string.IsNullOrEmpty(root))
            return default;

        try
        {
            var drive = new DriveInfo(root);
            long free = drive.AvailableFreeSpace;
            long total = drive.TotalSize;
            return free >= 0 && total > 0 && free <= total
                ? (free, Percentage(free, total))
                : default;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return default;
        }
    }
}

internal sealed record TaskbarFontSettings(string FamilyName, float SizePoints)
{
    internal const float DefaultSizePoints = 9f;

    internal static TaskbarFontSettings Default =>
        new(TemperatureTrayIcon.FontFamilyName, DefaultSizePoints);
}

internal enum TaskbarMeasure
{
    Upload, Download, Cpu, Memory, Gpu, Disk, DailyTraffic,
    CpuTemperature, GpuTemperature, GpuHotspot, SsdTemperature,
    CpuClock, GpuClock, CpuPower, GpuPower,
    MemoryPercent, VramBytes, VramPercent,
    DiskRead, DiskWrite, SystemDriveFreeBytes, SystemDriveFreePercent,
    PumpSpeed, CaseFanSpeed, GpuFanSpeed,
    Latency, PacketLoss, WifiSignal,
    AudioVolume, AudioMuted,
}

internal enum TaskbarDisplayMode { Automatic, Normal, Compact }

internal readonly record struct TaskbarMeasureOption(TaskbarMeasure Measure, bool Visible, bool Priority = false)
{
    public override string ToString() => Priority ? "★ " + Label : Label;

    private string Label => Measure switch
    {
        TaskbarMeasure.Upload => "Envoi",
        TaskbarMeasure.Download => "Réception",
        TaskbarMeasure.Cpu => "Charge CPU",
        TaskbarMeasure.Memory => "Mémoire utilisée (capacité)",
        TaskbarMeasure.Gpu => "Charge GPU",
        TaskbarMeasure.Disk => "Activité du disque",
        TaskbarMeasure.DailyTraffic => "Trafic total du jour",
        TaskbarMeasure.CpuTemperature => "Température CPU Package",
        TaskbarMeasure.GpuTemperature => "Température du cœur GPU",
        TaskbarMeasure.GpuHotspot => "Température hotspot GPU",
        TaskbarMeasure.SsdTemperature => "Température SSD (max.)",
        TaskbarMeasure.CpuClock => "Fréquence CPU",
        TaskbarMeasure.GpuClock => "Fréquence du cœur GPU",
        TaskbarMeasure.CpuPower => "Puissance CPU",
        TaskbarMeasure.GpuPower => "Puissance GPU",
        TaskbarMeasure.MemoryPercent => "Mémoire utilisée (%)",
        TaskbarMeasure.VramBytes => "VRAM utilisée (Go)",
        TaskbarMeasure.VramPercent => "VRAM utilisée (%)",
        TaskbarMeasure.DiskRead => "Débit de lecture disque",
        TaskbarMeasure.DiskWrite => "Débit d’écriture disque",
        TaskbarMeasure.SystemDriveFreeBytes => "Espace libre du disque système (Go)",
        TaskbarMeasure.SystemDriveFreePercent => "Espace libre du disque système (%)",
        TaskbarMeasure.PumpSpeed => "Vitesse de la pompe",
        TaskbarMeasure.CaseFanSpeed => "Vitesse des ventilateurs du boîtier (max.)",
        TaskbarMeasure.GpuFanSpeed => "Vitesse du ventilateur GPU",
        TaskbarMeasure.Latency => "Latence vers la passerelle locale",
        TaskbarMeasure.PacketLoss => "Pertes vers la passerelle locale",
        TaskbarMeasure.WifiSignal => "Signal Wi-Fi",
        TaskbarMeasure.AudioVolume => "Volume audio",
        TaskbarMeasure.AudioMuted => "État muet",
        _ => throw new ArgumentOutOfRangeException(nameof(Measure)),
    };
}

internal sealed record TaskbarDisplaySettings(IReadOnlyList<TaskbarMeasureOption> Measures, TaskbarDisplayMode Mode)
{
    internal static TaskbarDisplaySettings Default => new(
        Enum.GetValues<TaskbarMeasure>()
            .Select(measure => new TaskbarMeasureOption(measure, measure <= TaskbarMeasure.DailyTraffic)).ToArray(),
        TaskbarDisplayMode.Automatic);

    internal bool NeedsNetwork => Measures.Any(option => option.Visible
        && option.Measure is TaskbarMeasure.Latency or TaskbarMeasure.PacketLoss or TaskbarMeasure.WifiSignal);

    internal bool NeedsAudio => Measures.Any(option => option.Visible
        && option.Measure is TaskbarMeasure.AudioVolume or TaskbarMeasure.AudioMuted);

    internal bool NeedsSystemDrive => Measures.Any(option => option.Visible
        && option.Measure is TaskbarMeasure.SystemDriveFreeBytes or TaskbarMeasure.SystemDriveFreePercent);

    internal static TaskbarDisplaySettings Parse(string? stored)
    {
        TaskbarDisplaySettings defaults = Default;
        string[] fields = stored?.Split('|') ?? [];
        if (fields.Length != 2)
            return defaults;

        TaskbarDisplayMode mode = Enum.TryParse(fields[0], out TaskbarDisplayMode requested)
            && Enum.IsDefined(requested) ? requested : defaults.Mode;
        var measures = new List<TaskbarMeasureOption>();
        var seen = new HashSet<TaskbarMeasure>();
        foreach (string field in fields[1].Split(','))
        {
            bool visible = !field.StartsWith('!');
            string name = visible ? field : field[1..];
            bool priority = name.StartsWith('*');
            if (Enum.TryParse(priority ? name[1..] : name, out TaskbarMeasure measure)
                && Enum.IsDefined(measure) && seen.Add(measure))
                measures.Add(new TaskbarMeasureOption(measure, visible, priority));
        }

        measures.AddRange(defaults.Measures.Where(option => !seen.Contains(option.Measure)));
        return new TaskbarDisplaySettings(measures.Any(option => option.Visible) ? measures : defaults.Measures, mode);
    }

    public override string ToString() =>
        Mode + "|" + string.Join(",", Measures.Select(option =>
            (option.Visible ? "" : "!") + (option.Priority ? "*" : "") + option.Measure));
}

internal static class TaskbarMonitorSettings
{
    // Réglages enregistrés dans le profil actif. Le trafic du jour reste global.
    private const string KeyPath = Program.SettingsKeyPath + @"\TaskbarMonitor";
    private const string TrafficKeyPath = Program.SettingsKeyPath + @"\Stats";
    private const string LegacyTrafficKeyPath = KeyPath;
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

    internal static TaskbarDisplaySettings LoadDisplay(string? keyPath = null)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveKeyPath(keyPath));
            return TaskbarDisplaySettings.Parse(key?.GetValue("DisplayLayout") as string);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (lecture de la disposition) : " + ex.Message);
            return TaskbarDisplaySettings.Default;
        }
    }

    internal static void SaveDisplay(TaskbarDisplaySettings settings, string? keyPath = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveKeyPath(keyPath));
        key.SetValue("DisplayLayout", settings.ToString(), RegistryValueKind.String);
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

    // Déplace le compteur de l'ancien emplacement (propre au bandeau) vers les
    // statistiques communes, avant toute réinitialisation du profil « Par défaut ».
    internal static void MigrateLegacyTraffic(string? legacyKeyPath = null, string? statsKeyPath = null)
    {
        string legacyPath = ResolveKeyPath(legacyKeyPath);
        string statsPath = statsKeyPath ?? TrafficKeyPath;
        try
        {
            using RegistryKey? legacy = Registry.CurrentUser.OpenSubKey(legacyPath);
            if (legacy?.GetValue("DailyTraffic") is not string stored)
                return;
            using (RegistryKey stats = Registry.CurrentUser.CreateSubKey(statsPath))
            {
                if (stats.GetValue("DailyTraffic") is not string)
                    stats.SetValue("DailyTraffic", stored, RegistryValueKind.String);
            }
            using RegistryKey? writable = Registry.CurrentUser.OpenSubKey(legacyPath, writable: true);
            writable?.DeleteValue("DailyTraffic", false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (migration du trafic) : " + ex.Message);
        }
    }

    internal static DailyTraffic LoadTraffic(string? keyPath = null)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath ?? TrafficKeyPath);
            if (key?.GetValue("DailyTraffic") is string stored)
                return DailyTraffic.Parse(stored);
            if (keyPath is not null)
                return new DailyTraffic();
            using RegistryKey? legacy = Registry.CurrentUser.OpenSubKey(LegacyTrafficKeyPath);
            return DailyTraffic.Parse(legacy?.GetValue("DailyTraffic") as string);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (lecture du trafic) : " + ex.Message);
            return new DailyTraffic();
        }
    }

    internal static void SaveTraffic(string value, string? keyPath = null)
    {
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath ?? TrafficKeyPath))
            key.SetValue("DailyTraffic", value, RegistryValueKind.String);
        if (keyPath is null)
        {
            using RegistryKey? legacy = Registry.CurrentUser.OpenSubKey(LegacyTrafficKeyPath,
                writable: true);
            legacy?.DeleteValue("DailyTraffic", false);
        }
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

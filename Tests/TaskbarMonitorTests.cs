using System.Drawing;
using System.Drawing.Imaging;
using Microsoft.Win32;

namespace EcranLCD.Tests;

public class TaskbarMonitorTests
{
    private static readonly TaskbarFontSettings BaseFont = new(TemperatureTrayIcon.FontFamilyName, 9f);

    [Fact]
    public void LaPositionStableEstReutiliseeEtRecaleeQuandLaBarreChange()
    {
        var position = new TaskbarMonitorForm.TaskbarPosition(new IntPtr(1),
            new Rectangle(1300, 1032, 300, 48), 96);

        Assert.False(position.NeedsUpdate(position, visible: true));
        Assert.True(position.NeedsUpdate(position, visible: false));
        Assert.True(position.NeedsUpdate(null, visible: true));
        Assert.True(position.NeedsUpdate(position with { Dpi = 120 }, visible: true));
        Assert.True(position.NeedsUpdate(position with { Taskbar = new IntPtr(2) }, visible: true));
        Assert.True(position.NeedsUpdate(position with { Bounds = new Rectangle(1300, 0, 300, 48) }, visible: true));
        Assert.True(position.NeedsUpdate(position with { Bounds = new Rectangle(1200, 1032, 400, 48) }, visible: true));
    }

    [Fact]
    public void LeBandeauDetecteLaFenetrePasseeDevant()
    {
        using var band = new Form { TopMost = true, ShowInTaskbar = false };
        using var bar = new Form { TopMost = true, ShowInTaskbar = false };
        IntPtr bandHandle = band.Handle;
        IntPtr barHandle = bar.Handle;

        bar.TopMost = false;
        bar.TopMost = true;
        Assert.True(TaskbarMonitorForm.IsBehind(bandHandle, barHandle));
        Assert.False(TaskbarMonitorForm.IsBehind(barHandle, bandHandle));

        band.TopMost = false;
        band.TopMost = true;
        Assert.False(TaskbarMonitorForm.IsBehind(bandHandle, barHandle));
        Assert.False(TaskbarMonitorForm.IsBehind(bandHandle, IntPtr.Zero));
    }

    [Fact]
    public void LeBandeauOccupeLeVideDansLaBarrePrincipale()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(0, 1032, 1920, 48);
        var apps = new Rectangle(55, 1032, 132, 48);
        var tray = new Rectangle(1642, 1032, 278, 48);

        Assert.Equal(new Rectangle(191, 1032, 1447, 48),
            TaskbarMonitorForm.GetAvailableSpace(bar, apps, tray, screen));
    }

    [Theory]
    [InlineData(-1920)]
    [InlineData(1920)]
    public void LeBandeauNeSinstallePasDansUneBarreHorsDeLEcranPrincipal(int secondaryX)
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(secondaryX, 1032, 1920, 48);

        Assert.Equal(Rectangle.Empty, TaskbarMonitorForm.GetAvailableSpace(bar, null, null, screen));
    }

    [Fact]
    public void LeBandeauResteDansUneBarreEnHaut()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(0, 0, 1920, 48);
        var tray = new Rectangle(1642, 0, 278, 48);

        Assert.Equal(new Rectangle(4, 0, 1634, 48),
            TaskbarMonitorForm.GetAvailableSpace(bar, null, tray, screen));
    }

    [Fact]
    public void LeBandeauEstMasqueSiLaBarrePrincipaleEstSaturee()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(0, 1032, 1920, 48);
        var apps = new Rectangle(55, 1032, 1545, 48);
        var tray = new Rectangle(1642, 1032, 278, 48);

        var layouts = TaskbarMonitorForm.CreateLayouts(BaseFont, TaskbarDisplaySettings.Default);
        int available = TaskbarMonitorForm.GetAvailableSpace(bar, apps, tray, screen).Width;
        Assert.Null(TaskbarMonitorForm.SelectLayout(layouts, TaskbarDisplayMode.Automatic, available));
    }

    [Fact]
    public void LeBandeauResteDansLEcranPrincipalSiLaBarreDeborde()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(0, 1032, 3840, 48);
        var tray = new Rectangle(3562, 1032, 278, 48);

        Assert.Equal(new Rectangle(4, 1032, 1912, 48),
            TaskbarMonitorForm.GetAvailableSpace(bar, null, tray, screen));
    }

    [Fact]
    public void LeBandeauEstMasqueQuandLaBarreEstCachee()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var hiddenBar = new Rectangle(0, 1078, 1920, 48);

        Assert.Equal(Rectangle.Empty, TaskbarMonitorForm.GetAvailableSpace(hiddenBar, null, null, screen));
    }

    [Fact]
    public void LaDispositionParDefautConserveLesColonnesEtSuitLeDpi()
    {
        TaskbarDisplaySettings display = TaskbarDisplaySettings.Default;
        var standard = TaskbarMonitorForm.CreateLayouts(BaseFont, display).Normal;
        var scaled = TaskbarMonitorForm.CreateLayouts(BaseFont, display, dpi: 120).Normal;

        Assert.Collection(standard.Columns,
            column => Assert.Equal((TaskbarMeasure.Upload, (TaskbarMeasure?)TaskbarMeasure.Download),
                (column.Top, column.Bottom)),
            column => Assert.Equal((TaskbarMeasure.Cpu, (TaskbarMeasure?)TaskbarMeasure.Memory),
                (column.Top, column.Bottom)),
            column => Assert.Equal((TaskbarMeasure.Gpu, (TaskbarMeasure?)TaskbarMeasure.Disk),
                (column.Top, column.Bottom)),
            column => Assert.True(column.CenterTotal));
        Assert.True(scaled.Width > standard.Width);
        Assert.Equal(12f, TaskbarMonitorForm.GetFontSizePixels(BaseFont, 96));
        Assert.Equal(15f, TaskbarMonitorForm.GetFontSizePixels(BaseFont, 120));
        Assert.Equal(12f, TaskbarMonitorForm.GetFontSizePixels(BaseFont, 0));
    }

    [Fact]
    public void LeModeAutomatiquePasseEnCompactQuandLaPlaceManque()
    {
        TaskbarDisplaySettings display = TaskbarDisplaySettings.Default;
        var layouts = TaskbarMonitorForm.CreateLayouts(BaseFont, display);
        Assert.True(layouts.Compact.Width < layouts.Normal.Width);
        Assert.Same(layouts.Normal, TaskbarMonitorForm.SelectLayout(layouts,
            TaskbarDisplayMode.Automatic, layouts.Normal.Width));
        Assert.Same(layouts.Compact, TaskbarMonitorForm.SelectLayout(layouts,
            TaskbarDisplayMode.Automatic, layouts.Compact.Width));
        Assert.Null(TaskbarMonitorForm.SelectLayout(layouts, TaskbarDisplayMode.Normal, layouts.Compact.Width));
        Assert.Same(layouts.Compact, TaskbarMonitorForm.SelectLayout(layouts,
            TaskbarDisplayMode.Compact, layouts.Normal.Width));
        Assert.Null(TaskbarMonitorForm.SelectLayout(layouts, TaskbarDisplayMode.Automatic, layouts.Compact.Width - 1));
    }

    [Fact]
    public void LesPrioritesGardentLOrdreEtRetirentLesDernieresMesuresQuandLaPlaceManque()
    {
        var display = TaskbarDisplaySettings.Parse("Compact|*Gpu,Cpu,*Memory,!*Disk,*Upload,Download,DailyTraffic");
        var layouts = TaskbarMonitorForm.CreateLayouts(BaseFont, display);
        var priority = layouts.Priority[0];
        var smaller = layouts.Priority[1];
        Assert.Equal(3, priority.MeasureCount);
        Assert.Collection(priority.Columns,
            column => Assert.Equal((TaskbarMeasure.Gpu, (TaskbarMeasure?)TaskbarMeasure.Memory),
                (column.Top, column.Bottom)),
            column => Assert.Equal(TaskbarMeasure.Upload, column.Top));
        Assert.Equal(2, smaller.MeasureCount);
        Assert.True(smaller.Width < priority.Width);
        Assert.Same(layouts.Compact, TaskbarMonitorForm.SelectLayout(layouts,
            TaskbarDisplayMode.Compact, layouts.Compact.Width));
        Assert.Same(priority, TaskbarMonitorForm.SelectLayout(layouts, TaskbarDisplayMode.Compact, priority.Width));
        Assert.Same(smaller, TaskbarMonitorForm.SelectLayout(layouts, TaskbarDisplayMode.Automatic, smaller.Width));
        Assert.Null(TaskbarMonitorForm.SelectLayout(layouts, TaskbarDisplayMode.Normal, priority.Width));
        Assert.Null(TaskbarMonitorForm.SelectLayout(layouts, TaskbarDisplayMode.Compact, 0));
        Assert.Equal(display.ToString(), TaskbarDisplaySettings.Parse(display.ToString()).ToString());
    }

    [Fact]
    public void LaDispositionRespecteLOrdreEtRetireLesMesuresMasquees()
    {
        var display = TaskbarDisplaySettings.Parse("Compact|Gpu,!Cpu,DailyTraffic,!Memory,Disk,!Upload,!Download");
        var layout = TaskbarMonitorForm.CreateLayouts(BaseFont, display).Compact;
        Assert.Collection(layout.Columns,
            column =>
            {
                Assert.Equal(TaskbarMeasure.Gpu, column.Top);
                Assert.Equal(TaskbarMeasure.DailyTraffic, column.Bottom);
            },
            column =>
            {
                Assert.Equal(TaskbarMeasure.Disk, column.Top);
                Assert.Null(column.Bottom);
            });
        Assert.True(layout.Width < TaskbarMonitorForm.CreateLayouts(BaseFont,
            TaskbarDisplaySettings.Default).Compact.Width);
    }

    [Fact]
    public void LeDessinContientLesMesuresSurFondTransparent()
    {
        var sample = new TaskbarMetrics(Environment.TickCount64, 12_345, 67_890, 3, 1,
            7_645_354_291, 6, 23_579_213_971);
        var layout = TaskbarMonitorForm.CreateLayouts(BaseFont, TaskbarDisplaySettings.Default).Normal;
        using var bitmap = new Bitmap(layout.Width, 48, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
            TaskbarMonitorForm.DrawMetrics(graphics, bitmap.Height, sample, BaseFont.FamilyName, layout);

        int visiblePixels = 0;
        for (int x = 0; x < bitmap.Width; x++)
            for (int y = 0; y < bitmap.Height; y++)
            {
                Color pixel = bitmap.GetPixel(x, y);
                int spread = Math.Max(pixel.R, Math.Max(pixel.G, pixel.B))
                    - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B));
                if (spread > 25 || pixel.R > 90 || pixel.G > 90 || pixel.B > 90)
                    visiblePixels++;
            }

        Assert.True(visiblePixels > 500, $"Seulement {visiblePixels} pixels de texte ou de couleur.");
        Assert.Equal(0, bitmap.GetPixel(0, 0).A);
    }

    [Fact]
    public void LaPoliceParDefautEstSegoeUi9Points()
    {
        TaskbarFontSettings defaults = TaskbarFontSettings.Default;

        Assert.Equal(BaseFont, defaults);
        Assert.Equal(9f, defaults.SizePoints);
        Assert.Equal(TaskbarMonitorSettings.MaxFontSizePoints,
            TaskbarMonitorSettings.NormalizeFont("Arial", 99).SizePoints);
    }

    [Fact]
    public void LaDispositionPersisteEtRetombeSurLesMesuresParDefautSiNecessaire()
    {
        string path = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        try
        {
            TaskbarDisplaySettings defaults = TaskbarDisplaySettings.Default;
            Assert.Equal(defaults.ToString(), TaskbarMonitorSettings.LoadDisplay(path).ToString());

            var display = TaskbarDisplaySettings.Parse("Compact|*Gpu,!Cpu,Futur,Gpu,Download");
            TaskbarMonitorSettings.SaveDisplay(display, path);
            Assert.Equal(display.ToString(), TaskbarMonitorSettings.LoadDisplay(path).ToString());
            Assert.Equal(TaskbarDisplayMode.Compact, display.Mode);
            Assert.Equal(new[]
            {
                new TaskbarMeasureOption(TaskbarMeasure.Gpu, true, Priority: true),
                new TaskbarMeasureOption(TaskbarMeasure.Cpu, false),
                new TaskbarMeasureOption(TaskbarMeasure.Download, true),
            }, display.Measures.Take(3));
            Assert.Equal(defaults.Measures.Count, display.Measures.Count);

            const string previousLayout = "Compact|Gpu,Upload,Download,!Cpu,Memory,Disk,DailyTraffic";
            var migrated = TaskbarDisplaySettings.Parse(previousLayout);
            Assert.StartsWith(previousLayout + ",", migrated.ToString(), StringComparison.Ordinal);
            Assert.Equal(30, migrated.Measures.Count);
            Assert.All(migrated.Measures.Skip(7), option => Assert.False(option.Visible));

            var hidden = new TaskbarDisplaySettings(defaults.Measures
                .Select(option => option with { Visible = false }).ToArray(), TaskbarDisplayMode.Normal);
            var recovered = TaskbarDisplaySettings.Parse(hidden.ToString());
            Assert.Equal(defaults.Measures, recovered.Measures);
            Assert.Equal(7, recovered.Measures.Count(option => option.Visible));
            Assert.Equal(TaskbarDisplayMode.Normal, recovered.Mode);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
        }
    }

    [Theory]
    [InlineData((int)TaskbarMeasure.CpuTemperature, "52 °C")]
    [InlineData((int)TaskbarMeasure.GpuTemperature, "61 °C")]
    [InlineData((int)TaskbarMeasure.GpuHotspot, "72 °C")]
    [InlineData((int)TaskbarMeasure.SsdTemperature, "41 °C")]
    [InlineData((int)TaskbarMeasure.CpuClock, "4.70 GHz")]
    [InlineData((int)TaskbarMeasure.GpuClock, "2.60 GHz")]
    [InlineData((int)TaskbarMeasure.CpuPower, "78 W")]
    [InlineData((int)TaskbarMeasure.GpuPower, "122 W")]
    [InlineData((int)TaskbarMeasure.MemoryPercent, "50%")]
    [InlineData((int)TaskbarMeasure.VramBytes, "8.00 Go")]
    [InlineData((int)TaskbarMeasure.VramPercent, "50%")]
    [InlineData((int)TaskbarMeasure.DiskRead, "2.50 MB/s")]
    [InlineData((int)TaskbarMeasure.DiskWrite, "1.25 MB/s")]
    [InlineData((int)TaskbarMeasure.SystemDriveFreeBytes, "512.00 Go")]
    [InlineData((int)TaskbarMeasure.SystemDriveFreePercent, "25%")]
    [InlineData((int)TaskbarMeasure.PumpSpeed, "2700 tr/min")]
    [InlineData((int)TaskbarMeasure.CaseFanSpeed, "900 tr/min")]
    [InlineData((int)TaskbarMeasure.GpuFanSpeed, "0 tr/min")]
    [InlineData((int)TaskbarMeasure.Latency, "0.5 ms")]
    [InlineData((int)TaskbarMeasure.PacketLoss, "100%")]
    [InlineData((int)TaskbarMeasure.WifiSignal, "78%")]
    [InlineData((int)TaskbarMeasure.AudioVolume, "0%")]
    [InlineData((int)TaskbarMeasure.AudioMuted, "Oui")]
    public void LesNouvellesMesuresOntLeursUnitesEtSignalentLesValeursAbsentes(int measure, string expected)
    {
        const long mega = 1L << 20;
        const long giga = 1L << 30;
        var empty = new TaskbarMetrics(0, 0, 0, 0, 0, null, 0, 0);
        var sample = empty with
        {
            CpuPackageTemperature = 52,
            GpuCoreTemperature = 61,
            GpuHotspotTemperature = 72,
            SsdTemperature = 41,
            CpuClockMhz = 4700,
            GpuClockMhz = 2600,
            CpuWatts = 78,
            GpuWatts = 122,
            MemoryPercent = 50,
            VramBytes = 8 * giga,
            VramPercent = TaskbarMetrics.Percentage(8 * giga, 16 * giga),
            DiskReadRate = 2.5 * mega,
            DiskWriteRate = 1.25 * mega,
            SystemDriveFreeBytes = 512 * giga,
            SystemDriveFreePercent = TaskbarMetrics.Percentage(512 * giga, 2048 * giga),
            PumpRpm = 2700,
            CaseFanRpm = 900,
            GpuFanRpm = 0,
            LatencyMs = 0.5,
            PacketLossPercent = 100,
            WifiSignalPercent = 78,
            AudioVolumePercent = 0,
            AudioMuted = true,
        };
        Assert.Equal(expected, TaskbarMonitorForm.GetReading((TaskbarMeasure)measure, sample, compact: false).Value);
        Assert.Equal("—", TaskbarMonitorForm.GetReading((TaskbarMeasure)measure, empty, compact: true).Value);
    }

    [Fact]
    public void LaPoliceEtActivationSontPersisteesDansLeRegistre()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        string path = root + @"\TaskbarMonitor";
        try
        {
            var custom = new TaskbarFontSettings("Arial", 11.5f);
            TaskbarMonitorSettings.SaveFont(custom, path);
            TaskbarMonitorSettings.SaveVisible(true, path);

            TaskbarFontSettings loaded = TaskbarMonitorSettings.LoadFont(path);
            Assert.Equal(custom, loaded);
            Assert.True(TaskbarMonitorSettings.LoadVisible(path));

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(path, writable: true)!)
            {
                key.SetValue("FontFamily", "Police inexistante");
                key.SetValue("FontSizePoints", "11.5");
            }
            Assert.Equal(TaskbarFontSettings.Default, TaskbarMonitorSettings.LoadFont(path));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void LesTitresMemEtHddSontVioletsGpuBleuEtTotalJaune()
    {
        Assert.Equal(Color.FromArgb(216, 180, 254).ToArgb(), TaskbarMonitorForm.PastelPurple.ToArgb());
        Assert.Equal(Color.FromArgb(255, 230, 150).ToArgb(), TaskbarMonitorForm.TotalColor.ToArgb());
        Assert.Equal(TemperatureTrayIcon.GpuColor.ToArgb(), TaskbarMonitorForm.GpuColor.ToArgb());
        Assert.Equal("TOTAL TRAFFIC:", TaskbarMonitorForm.TotalTrafficLabel);
    }

    [Fact]
    public void LesFormatsReprennentCeuxDeTrafficMonitor()
    {
        const long kilo = 1024L;
        const long mega = kilo * 1024;
        const long giga = mega * 1024;

        Assert.Equal("6%", TaskbarMonitorForm.FormatPercent(6));
        Assert.Equal("0.00 MB/s", TaskbarMonitorForm.FormatRate(72));
        Assert.Equal("1.00 MB/s", TaskbarMonitorForm.FormatRate(mega));
        Assert.Equal("1.50 MB/s", TaskbarMonitorForm.FormatRate(1.5 * mega));
        Assert.Equal("1.5 MB/s", TaskbarMonitorForm.FormatRate(1.5 * mega, compact: true));
        Assert.Equal("7.12GB", TaskbarMonitorForm.FormatMemoryBytes((long)(7.12 * giga)));
        Assert.Equal("21.97 GB", TaskbarMonitorForm.FormatDailyBytes((long)(21.97 * giga)));
        Assert.Equal("74.29 MB", TaskbarMonitorForm.FormatDailyBytes((long)(74.29 * mega)));
        Assert.Equal("—", TaskbarMonitorForm.FormatMemoryBytes(null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0001-01-01 0")]
    [InlineData("2026-12-26 -1")]
    [InlineData("date illisible")]
    public void LeTotalDuJourIgnoreUneValeurInvalide(string? stored)
    {
        DailyTraffic traffic = DailyTraffic.Parse(stored);

        Assert.Equal(0, traffic.Bytes);
        traffic.Record(new DateOnly(2026, 12, 26), 10);
        Assert.Equal(10, traffic.Bytes);
    }

    [Fact]
    public void LeTraficAncienEstMigreVersLesStatistiquesCommunes()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        string legacyPath = root + @"\TaskbarMonitor";
        string statsPath = root + @"\Stats";
        try
        {
            using (RegistryKey legacy = Registry.CurrentUser.CreateSubKey(legacyPath))
            {
                legacy.SetValue("Visible", 1, RegistryValueKind.DWord);
                legacy.SetValue("DailyTraffic", "2026-12-27 4096", RegistryValueKind.String);
            }

            TaskbarMonitorSettings.MigrateLegacyTraffic(legacyPath, statsPath);

            using (RegistryKey legacy = Registry.CurrentUser.OpenSubKey(legacyPath)!)
                Assert.Null(legacy.GetValue("DailyTraffic"));
            using (RegistryKey stats = Registry.CurrentUser.OpenSubKey(statsPath)!)
                Assert.Equal("2026-12-27 4096", stats.GetValue("DailyTraffic"));
            Assert.Equal(4096, TaskbarMonitorSettings.LoadTraffic(statsPath).Bytes);
            Assert.True(TaskbarMonitorSettings.LoadVisible(legacyPath));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void LeTotalDuJourEstReprisEtChangeDeJourSansCumulerLaVeille()
    {
        var day = new DateOnly(2026, 12, 26);
        var traffic = DailyTraffic.Parse("2026-12-26 1024");
        traffic.Record(day, 2048);
        Assert.Equal(3072, traffic.Bytes);
        Assert.Equal("2026-12-26 3072", traffic.ToString());
        Assert.Equal(3072, DailyTraffic.Parse(traffic.ToString()).Bytes);

        traffic.Record(day.AddDays(1), 128);
        Assert.Equal(128, traffic.Bytes);
        Assert.Equal("2026-12-27 128", traffic.ToString());
    }
}

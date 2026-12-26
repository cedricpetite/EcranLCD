using System.Drawing;
using System.Drawing.Imaging;
using Microsoft.Win32;

namespace EcranLCD.Tests;

public class TaskbarMonitorTests
{
    private static readonly TaskbarFontSettings BaseFont = new(TemperatureTrayIcon.FontFamilyName, 9f);

    [Fact]
    public void LeBandeauOccupeLeVideDansLaBarrePrincipale()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(0, 1032, 1920, 48);
        var apps = new Rectangle(55, 1032, 132, 48);
        var tray = new Rectangle(1642, 1032, 278, 48);

        Assert.Equal(new Rectangle(1283, 1032, 355, 48),
            TaskbarMonitorForm.FindPlacement(bar, apps, tray, screen, new Size(355, 34)));
    }

    [Fact]
    public void LeBandeauOccupeLeBordDroitDeLaBarreSecondaire()
    {
        var screen = new Rectangle(-1920, 0, 1920, 1080);
        var bar = new Rectangle(-1920, 1032, 1920, 48);

        Assert.Equal(new Rectangle(-359, 1032, 355, 48),
            TaskbarMonitorForm.FindPlacement(bar, null, null, screen, new Size(355, 34)));
    }

    [Fact]
    public void LeBandeauResteDansUneBarreEnHaut()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(0, 0, 1920, 48);
        var tray = new Rectangle(1642, 0, 278, 48);

        Assert.Equal(new Rectangle(1283, 0, 355, 48),
            TaskbarMonitorForm.FindPlacement(bar, null, tray, screen, new Size(355, 34)));
    }

    [Fact]
    public void LeBandeauEstMasqueSiLaBarrePrincipaleEstSaturee()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var bar = new Rectangle(0, 1032, 1920, 48);
        var apps = new Rectangle(55, 1032, 1545, 48);
        var tray = new Rectangle(1642, 1032, 278, 48);

        Assert.Null(TaskbarMonitorForm.FindPlacement(bar, apps, tray, screen, new Size(355, 34)));
    }

    [Fact]
    public void LeBandeauChoisitLaBarreDeLEcranActif()
    {
        var taskbars = new[]
        {
            new Rectangle(0, 1032, 1920, 48),
            new Rectangle(-1920, 1032, 1920, 48),
        };

        Assert.Equal(1, TaskbarMonitorForm.SelectTaskbarIndex(taskbars,
            new Rectangle(-1920, 0, 1920, 1080)));
        Assert.Equal(0, TaskbarMonitorForm.SelectTaskbarIndex(taskbars,
            new Rectangle(0, 0, 1920, 1080)));
        Assert.Equal(-1, TaskbarMonitorForm.SelectTaskbarIndex(taskbars, Rectangle.Empty));
        Assert.Equal(0, TaskbarMonitorForm.SelectTaskbarIndex(taskbars, Rectangle.Empty, foregroundKnown: false));
    }

    [Fact]
    public void LeBandeauEstMasqueQuandLaBarreEstCachee()
    {
        var screen = new Rectangle(0, 0, 1920, 1080);
        var hiddenBar = new Rectangle(0, 1078, 1920, 48);

        Assert.Null(TaskbarMonitorForm.FindPlacement(hiddenBar, null, null, screen, new Size(355, 34)));
    }

    [Fact]
    public void LesColonnesSontFixesEtMisesAEchelles()
    {
        TaskbarMonitorForm.TaskbarColumns columns = TaskbarMonitorForm.ComputeColumns(355);

        Assert.Equal(20f, columns.NetworkValueX);
        Assert.Equal(100f, columns.SystemX);
        Assert.Equal(190f, columns.GpuX);
        Assert.Equal(310f, columns.TotalCenter);
        Assert.Equal(95f, columns.NetworkRight);
        Assert.Equal(185f, columns.SystemRight);
        Assert.Equal(265f, columns.GpuRight);

        TaskbarMonitorForm.TaskbarColumns half = TaskbarMonitorForm.ComputeColumns(177.5f);
        Assert.Equal(50f, half.SystemX);
        Assert.Equal(95f, half.GpuX);
        Assert.Equal(155f, half.TotalCenter);
        Assert.Equal(132.5f, half.GpuRight);
        Assert.Equal(144f, TaskbarMonitorForm.GetAlignedValueX(100, 30, 40, 4));
        Assert.Equal(12f, TaskbarMonitorForm.GetFontSizePixels(BaseFont, 96));
        Assert.Equal(15f, TaskbarMonitorForm.GetFontSizePixels(BaseFont, 120));
        Assert.Equal(12f, TaskbarMonitorForm.GetFontSizePixels(BaseFont, 0));
    }

    [Fact]
    public void LeDessinContientLesMesuresSurFondTransparent()
    {
        var sample = new TaskbarMetrics(Environment.TickCount64, 12_345, 67_890, 3, 1,
            7_645_354_291, 6, 23_579_213_971);
        using var bitmap = new Bitmap(355, 48, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
            TaskbarMonitorForm.DrawMetrics(graphics, bitmap.Size, sample, BaseFont);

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
        Assert.Equal(355, TaskbarMonitorForm.GetDesignSize(BaseFont).Width);
        Assert.Equal(355, TaskbarMonitorForm.GetDesignSize(defaults).Width);
        Assert.Equal(TaskbarMonitorSettings.MaxFontSizePoints,
            TaskbarMonitorSettings.NormalizeFont("Arial", 99).SizePoints);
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

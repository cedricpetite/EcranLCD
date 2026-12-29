using System.Globalization;

namespace EcranLCD.Tests;

[Collection("Layout")]
public class FrequencyGaugeTests
{
    [Theory]
    [InlineData(true, 5_000, 1)]
    [InlineData(true, 5_400, 1)]
    [InlineData(true, 2_500, 0.5)]
    [InlineData(false, 3_500, 1)]
    [InlineData(false, 3_750, 1)]
    [InlineData(false, 1_750, 0.5)]
    public void FillRatio_UsesEachDialRangeAndCapsTheNeedle(bool cpu, double mhz, double expected)
    {
        FrequencyGauge.Scale scale = cpu ? FrequencyGauge.Cpu : FrequencyGauge.Gpu;
        Assert.Equal(expected, FrequencyGauge.FillRatio(mhz, scale));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void MissingReading_ShowsDashInsteadOfZero(double mhz)
    {
        Assert.False(FrequencyGauge.HasReading(mhz));
        Assert.Equal(0, FrequencyGauge.FillRatio(mhz, FrequencyGauge.Cpu));
        Assert.Equal("— GHz", FrequencyGauge.FormatReading(mhz, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Display_UsesTrayColorsAndShowsTheActualFrequency()
    {
        Assert.Equal(TemperatureTrayIcon.CpuColor, FrequencyGauge.Cpu.Color);
        Assert.Equal(TemperatureTrayIcon.GpuColor, FrequencyGauge.Gpu.Color);
        Assert.Equal("5,40 GHz", FrequencyGauge.FormatReading(5_400, CultureInfo.GetCultureInfo("fr-FR")));
    }

    [Theory]
    [InlineData(70)]
    [InlineData(100)]
    public void Panel_RendersInsideTheSelectedLayout(int width)
    {
        var panel = Program.PanelKind.Frequencies;
        using var background = new Bitmap(Program.PanelWidth, Program.PanelHeight);
        using (Graphics graphics = Graphics.FromImage(background))
            graphics.Clear(Color.Black);
        var layout = new Program.PanelLayout([panel], panel, Program.PanelKind.None, 1,
            Program.PanelAlignment.Top, width, 0);
        using Bitmap frame = Program.ComposeFrameBitmap(background, 0, null, null, null, default, layout);

        Assert.NotEqual(Color.Black.ToArgb(), frame.GetPixel(125, 68).ToArgb());
        Assert.NotEqual(Color.Black.ToArgb(), frame.GetPixel(235, 68).ToArgb());
        Assert.Equal(Color.Black.ToArgb(), frame.GetPixel(180, 200).ToArgb());
    }
}

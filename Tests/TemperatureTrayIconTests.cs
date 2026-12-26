using System.Drawing;

namespace EcranLCD.Tests;

public class TemperatureTrayIconTests
{
    [Theory]
    [InlineData(45.4, 45)]
    [InlineData(45.5, 46)]
    [InlineData(46.5, 46)]
    [InlineData(100.2, 100)]
    [InlineData(double.NaN, null)]
    [InlineData(double.PositiveInfinity, null)]
    [InlineData(null, null)]
    public void RoundReading_AfficheUnNombreEntierUniquementSiLaMesureEstValide(double? value, int? expected)
    {
        Assert.Equal(expected, TemperatureTrayIcon.RoundReading(value));
    }

    [Theory]
    [InlineData(46, 16)]
    [InlineData(41, 24)]
    [InlineData(105, 16)]
    public void DrawIcon_GardeUnFondTransparentEtDesChiffresVisibles(int degrees, int pixels)
    {
        var size = new Size(pixels, pixels);
        using Icon icon = TemperatureTrayIcon.DrawIcon(degrees, Color.FromArgb(80, 245, 187), size);
        using Bitmap bitmap = icon.ToBitmap();

        Assert.Equal(size, bitmap.Size);
        Assert.Equal(0, bitmap.GetPixel(0, 0).A);
        Assert.Contains(
            from x in Enumerable.Range(0, pixels)
            from y in Enumerable.Range(0, pixels)
            select bitmap.GetPixel(x, y),
            pixel => pixel.A > 0 && pixel.G > pixel.R);
    }
}

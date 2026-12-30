using System.Drawing;

namespace EcranLCD.Tests;

public class AppearanceTests
{
    [Theory]
    [InlineData(0, 1, 255, 255, 0, 0)]
    [InlineData(60, 1, 255, 255, 255, 0)]
    [InlineData(120, 1, 255, 0, 255, 0)]
    [InlineData(180, 1, 255, 0, 255, 255)]
    [InlineData(240, 1, 255, 0, 0, 255)]
    [InlineData(300, 1, 255, 255, 0, 255)]
    [InlineData(30, 0.5f, 160, 160, 120, 80)]
    [InlineData(220, 0, 128, 128, 128, 128)]
    [InlineData(200, 1, 0, 0, 0, 0)]
    public void LaPaletteConserveLesCouleursEtLaLuminosite(float hue, float saturation, int value, int red, int green, int blue)
    {
        Assert.Equal(Color.FromArgb(red, green, blue), ColorPickerForm.FromPalette(hue, saturation, value));
    }

    [Theory]
    [InlineData(255, 0, 0, true)]
    [InlineData(0, 255, 0, true)]
    [InlineData(0, 0, 255, false)]
    [InlineData(31, 35, 44, false)]
    public void LesApercusColoresGardentUnTexteLisible(int red, int green, int blue, bool blackText)
    {
        Assert.Equal(blackText ? Color.Black : Color.White, Ui.TextOnColor(Color.FromArgb(red, green, blue)));
    }
}

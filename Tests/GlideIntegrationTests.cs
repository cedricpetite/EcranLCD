namespace EcranLCD.Tests;

public class GlideIntegrationTests
{
    [Fact]
    public void LesReglagesGlideConserventLesDernieresValeursValides()
    {
        string[] lines = ["on 1", "on 0", "size 75", "size -10", "focus 150", "material 2", "inconnu", "on incorrect"];

        Assert.Equal(new GlideIntegration.Settings(false, 75, 150), GlideIntegration.ParseSettings(lines));
        Assert.Equal(default, GlideIntegration.ParseSettings([]));
        Assert.Equal(new GlideIntegration.Settings(true, 300, 1),
            GlideIntegration.ParseSettings(["on 4", "size 400", "focus 0"]));
    }

    [Theory]
    [InlineData("1.3.0", true)]
    [InlineData("1.3.5", true)]
    [InlineData("1.3.5.0", true)]
    [InlineData("1.3.6", false)]
    [InlineData("1.4.0", false)]
    [InlineData("1.2.5", false)]
    [InlineData(null, false)]
    public void LesCommandesVisentUniquementLesVersionsGlideConnues(string? version, bool supported) =>
        Assert.Equal(supported, GlideIntegration.SupportsVersion(version));
}

namespace EcranLCD.Tests;

public class DiskActivityLightTests
{
    [Theory]
    [InlineData(false, false, "0000FF")]
    [InlineData(true, false, "FFFF00")]
    [InlineData(false, true, "FF0000")]
    [InlineData(true, true, "8000FF")]
    public void DiskLightColor_DistinguishLectureEcritureEtRepos(
        bool reading, bool writing, string expected)
    {
        Assert.Equal(expected, ArgbLighting.DiskLightColor(reading, writing, 0x0000FF).ToString());
    }

    [Theory]
    [InlineData(false, false, "112233")]
    [InlineData(true, false, "00FF00")]
    [InlineData(false, true, "0000FF")]
    [InlineData(true, true, "FF00FF")]
    public void DiskLightColor_UtiliseLesCouleursChoisies(
        bool reading, bool writing, string expected)
    {
        Assert.Equal(expected, ArgbLighting.DiskLightColor(reading, writing, 0x112233,
            0x00FF00, 0x0000FF, 0xFF00FF).ToString());
    }

    [Fact]
    public void DiskLight_ArretAvantDemarrage_EstImmediatEtIdempotent()
    {
        Assert.True(ArgbZone.TryParse(ArgbLighting.DiskLightZoneId, out ArgbZone zone));
        var light = new ArgbLighting.DiskLight(zone);
        var watch = System.Diagnostics.Stopwatch.StartNew();

        light.Stop(false);
        light.Dispose();
        light.Dispose();

        watch.Stop();
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1),
            "Arrêt avant démarrage trop long : " + watch.Elapsed);
    }
}

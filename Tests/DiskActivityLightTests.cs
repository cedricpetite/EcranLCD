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
    public void PaletteDisque_UtiliseTroisTeintesDistinctesDuReposSiPossible()
    {
        int[] palette = [0x0000FF, 0x1500F0, 0xFF0000, 0x00FF00, 0xFFFF00];
        var (read, write, both) = ArgbImagePalette.AssignToDiskLight(palette, idleColor: 0x0000FF);

        Assert.Equal(0xFFFF00, read);
        Assert.Equal(3, new[] { read, write, both }.Distinct().Count());
        Assert.All(new[] { read, write, both }, color => Assert.Contains(color, palette.Skip(2)));
        Assert.Equal(read.ToString("X6"), ArgbLighting.DiskLightColor(true, false, 0x0000FF, read, write, both).ToString());
        Assert.Equal(write.ToString("X6"), ArgbLighting.DiskLightColor(false, true, 0x0000FF, read, write, both).ToString());
        Assert.Equal(both.ToString("X6"), ArgbLighting.DiskLightColor(true, true, 0x0000FF, read, write, both).ToString());
    }

    [Fact]
    public void PaletteDisque_ReutiliseLesTeintesApresLesAvoirToutesAttribuees()
    {
        var (read, write, both) = ArgbImagePalette.AssignToDiskLight([0xFF0000, 0x00FF00, 0x0000FF], idleColor: 0xFF0000);

        Assert.Equal(0x00FF00, read);
        Assert.Equal(0x0000FF, write);
        Assert.Equal(read, both);
    }

    [Fact]
    public void PaletteDisque_PreserveLaVisibiliteSiUneSeuleTeinteDiffereDuRepos()
    {
        Assert.Equal((0x00FF00, 0x00FF00, 0x00FF00),
            ArgbImagePalette.AssignToDiskLight([0xFF0000, 0x00FF00], idleColor: 0xFF0000));
        Assert.Equal((0x123456, 0x123456, 0x123456),
            ArgbImagePalette.AssignToDiskLight([0x123456], idleColor: 0x123456));
    }

    [Fact]
    public void PaletteDisque_UtiliseToutesLesTeintesDisponiblesSansCouleurDeRepos()
    {
        Assert.Equal((0xFF0000, 0x00FF00, 0x0000FF),
            ArgbImagePalette.AssignToDiskLight([0xFF0000, 0x00FF00, 0x0000FF], idleColor: null));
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

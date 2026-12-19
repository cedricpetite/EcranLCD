namespace EcranLCD.Tests;

public class ArgbPolychromeTests
{
    private static RgbDevice Polychrome()
    {
        var device = new RgbDevice
        {
            Index = 1,
            Type = 0,
            Name = "ASRock B660 Steel Legend",
            Vendor = "ASRock",
            ActiveMode = 1,
        };
        device.Modes.Add(new RgbMode { Index = 0, Name = "Off" });
        device.Modes.Add(new RgbMode { Index = 1, Name = "Static", Flags = 32 });
        device.Modes.Add(new RgbMode { Index = 2, Name = "Direct", Flags = 32 });
        device.Zones.Add(new RgbZone { Name = "Addressable Header 1", LedMin = 0, LedCount = 80 });
        device.Zones.Add(new RgbZone { Name = "PCH", LedMin = 5, LedCount = 5 });
        device.Zones.Add(new RgbZone { Name = "PCB", LedMin = 11, LedCount = 11 });
        return device;
    }

    [Fact]
    public void IsAsrockPolychromeUsb_ReconnaitLeControleurParSesZones()
    {
        Assert.True(ArgbLighting.IsAsrockPolychromeUsb(Polychrome()));
    }

    [Fact]
    public void IsAsrockPolychromeUsb_IgnoreLaGpuEtLesAutresCartesMeres()
    {
        RgbDevice gpu = Polychrome();
        gpu.Type = 2;
        Assert.False(ArgbLighting.IsAsrockPolychromeUsb(gpu));

        RgbDevice other = Polychrome();
        other.Zones.Clear();
        Assert.False(ArgbLighting.IsAsrockPolychromeUsb(other));
    }

    [Fact]
    public void DeviceColor_NAjoutePasUneSecondeInversionSurPolychrome()
    {
        var wanted = new RgbColor(255, 0, 0);

        RgbColor actual = ArgbLighting.DeviceColor(Polychrome(), wanted, swap: true);

        Assert.Equal("FF0000", actual.ToString());
    }

    [Fact]
    public void DeviceColor_ConserveLaCorrectionPourUneAutreCarteMere()
    {
        RgbDevice other = Polychrome();
        other.Zones.Clear();
        var wanted = new RgbColor(255, 0, 0);

        RgbColor actual = ArgbLighting.DeviceColor(other, wanted, swap: true);

        Assert.Equal("00FF00", actual.ToString());
    }

    [Fact]
    public void LooksOff_ReconnaitLeModeOffMemeSiLesCouleursReluesSontAnciennes()
    {
        RgbDevice device = Polychrome();
        device.ActiveMode = 0;
        device.Colors.Add(new RgbColor(255, 0, 0));

        Assert.True(ArgbLighting.LooksOff(device));
    }

    [Theory]
    [InlineData(0, 0, 0, true)]
    [InlineData(255, 0, 0, false)]
    public void LooksOff_EnDirectVerifieQueToutesLesLedSontNoires(
        byte r, byte g, byte b, bool expected)
    {
        RgbDevice device = Polychrome();
        device.ActiveMode = 2;
        device.Colors.Add(new RgbColor(r, g, b));

        Assert.Equal(expected, ArgbLighting.LooksOff(device));
    }
}

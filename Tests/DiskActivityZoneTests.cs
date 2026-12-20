namespace EcranLCD.Tests;

public class DiskActivityZoneTests
{
    [Theory]
    [InlineData(null, (int)Program.DiskActivityZone.GpuTopSide)]
    [InlineData("", (int)Program.DiskActivityZone.GpuTopSide)]
    [InlineData("inconnu", (int)Program.DiskActivityZone.GpuTopSide)]
    [InlineData("GpuTopSide", (int)Program.DiskActivityZone.GpuTopSide)]
    [InlineData("MotherboardPcb", (int)Program.DiskActivityZone.MotherboardPcb)]
    [InlineData("motherboardpch", (int)Program.DiskActivityZone.MotherboardPch)]
    public void ParseDiskActivityZone_ValideLaZoneMémorisée(string? value, int expected)
    {
        Assert.Equal((Program.DiskActivityZone)expected, Program.ParseDiskActivityZone(value));
    }

    [Theory]
    [InlineData((int)Program.DiskActivityZone.GpuTopSide, "Top Side")]
    [InlineData((int)Program.DiskActivityZone.MotherboardPcb, "PCB")]
    [InlineData((int)Program.DiskActivityZone.MotherboardPch, "PCH")]
    public void DiskLightZoneName_AssocieLaZoneOpenRgb(int zone, string expected)
    {
        Assert.Equal(expected, ArgbLighting.DiskLightZoneName((Program.DiskActivityZone)zone));
    }

    [Fact]
    public void BuildUpdateZoneLedsPayload_EcritLaZoneLeNombreEtLesCouleurs()
    {
        var colors = new[] { new RgbColor(255, 255, 0), new RgbColor(255, 0, 0) };

        byte[] payload = OpenRgbClient.BuildUpdateZoneLedsPayload(4, colors);

        Assert.Equal(18, payload.Length);
        Assert.Equal(18u, BitConverter.ToUInt32(payload, 0));
        Assert.Equal(4u, BitConverter.ToUInt32(payload, 4));
        Assert.Equal((ushort)2, BitConverter.ToUInt16(payload, 8));
        Assert.Equal(new byte[] { 255, 255, 0, 0 }, payload[10..14]);
        Assert.Equal(new byte[] { 255, 0, 0, 0 }, payload[14..18]);
    }
}

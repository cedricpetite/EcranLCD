namespace EcranLCD.Tests;

public class OpenRgbZoneUpdateTests
{
    [Fact]
    public void BuildUpdateZoneLedsPayload_EcritLaZoneLeNombreEtLesCouleurs()
    {
        var colors = new[] { new RgbColor(255, 255, 0), new RgbColor(255, 0, 0) };

        byte[] payload = OpenRgbClient.BuildUpdateZoneLedsPayload(1, colors);

        Assert.Equal(18, payload.Length);
        Assert.Equal(18u, BitConverter.ToUInt32(payload, 0));
        Assert.Equal(1u, BitConverter.ToUInt32(payload, 4));
        Assert.Equal((ushort)2, BitConverter.ToUInt16(payload, 8));
        Assert.Equal(new byte[] { 255, 255, 0, 0 }, payload[10..14]);
        Assert.Equal(new byte[] { 255, 0, 0, 0 }, payload[14..18]);
    }
}

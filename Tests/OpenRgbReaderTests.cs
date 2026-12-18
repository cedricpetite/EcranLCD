namespace EcranLCD.Tests;

// Lecture des blocs binaires du protocole OpenRGB (petit-boutiste).
public class OpenRgbReaderTests
{
    [Fact]
    public void LitLesTypesDeBase()
    {
        var reader = new OpenRgbReader(new byte[] { 0x2A, 0x34, 0x12, 0x78, 0x56, 0x34, 0x12 });
        Assert.Equal(0x2A, reader.Byte());
        Assert.Equal(0x1234, reader.UInt16());
        Assert.Equal(0x12345678, reader.Int32());
    }

    [Fact]
    public void LitUnTexteTermineParZero()
    {
        var reader = new OpenRgbReader(new byte[] { 5, 0, (byte)'A', (byte)'B', (byte)'C', 0, 0 });
        Assert.Equal("ABC", reader.Text());
    }

    [Fact]
    public void LitUnTexteVide()
    {
        var reader = new OpenRgbReader(new byte[] { 0, 0 });
        Assert.Equal("", reader.Text());
    }

    [Fact]
    public void LitUneCouleurSurQuatreOctets()
    {
        var reader = new OpenRgbReader(new byte[] { 10, 20, 30, 0 });
        RgbColor color = reader.Color();
        Assert.Equal(10, color.R);
        Assert.Equal(20, color.G);
        Assert.Equal(30, color.B);
        Assert.Equal("0A141E", color.ToString());
    }

    [Fact]
    public void RefuseUneDonneeTronquee()
    {
        var reader = new OpenRgbReader(new byte[] { 1 });
        Assert.Throws<OpenRgbException>(() => reader.UInt16());
    }

    [Fact]
    public void RefuseUnTextePlusLongQueLesDonnees()
    {
        var reader = new OpenRgbReader(new byte[] { 10, 0, (byte)'A' });
        Assert.Throws<OpenRgbException>(() => reader.Text());
    }
}

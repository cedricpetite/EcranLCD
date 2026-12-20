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
}

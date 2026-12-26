using System.Diagnostics;

namespace EcranLCD.Tests;

public class BuildInfoTests
{
    [Fact]
    public void VersionProjet_EstRenseigneeDansLesBinaires()
    {
        var assembly = typeof(Program).Assembly;
        Assert.Equal(new Version(1, 6, 4, 0), assembly.GetName().Version);

        FileVersionInfo info = FileVersionInfo.GetVersionInfo(assembly.Location);
        Assert.Equal("1.6.4.0", info.FileVersion);
        Assert.StartsWith("1.6.4", info.ProductVersion);
    }
}

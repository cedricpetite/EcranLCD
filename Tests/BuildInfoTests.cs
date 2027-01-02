using System.Diagnostics;

namespace EcranLCD.Tests;

public class BuildInfoTests
{
    [Fact]
    public void VersionProjet_EstRenseigneeDansLesBinaires()
    {
        var expected = new Version(1, 22, 0, 0);
        var assembly = typeof(Program).Assembly;
        Assert.Equal(expected, assembly.GetName().Version);

        FileVersionInfo info = FileVersionInfo.GetVersionInfo(assembly.Location);
        Assert.Equal(expected.ToString(), info.FileVersion);
        Assert.StartsWith(expected.ToString(3), info.ProductVersion);
    }
}

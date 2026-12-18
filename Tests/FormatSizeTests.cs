namespace EcranLCD.Tests;

// Tailles de disques affichées : Mo, Go puis To.
public class FormatSizeTests
{
    [Theory]
    [InlineData(0, "0 Mo")]
    [InlineData(500L * 1024 * 1024, "500 Mo")]
    [InlineData(2L * 1024 * 1024 * 1024, "2 Go")]
    [InlineData(3L * 1024 * 1024 * 1024 * 1024, "3,0 To")]
    public void FormateEnUnitesLisibles(long bytes, string expected)
    {
        Assert.Equal(expected, Program.FormatSize(bytes));
    }
}

using Xunit;

namespace EcranLCD.Tests;

public class AutoHeightPanelsTests
{
    [Fact]
    public void Parse_ValeurAbsente_ActiveReseauEtSysteme()
    {
        Assert.Equal(Program.PanelKind.Network | Program.PanelKind.System,
            Program.ParseAutoHeightPanels(null));
    }

    [Fact]
    public void Parse_ValeurVide_DesactiveTout()
    {
        Assert.Equal(Program.PanelKind.None, Program.ParseAutoHeightPanels(string.Empty));
    }

    [Theory]
    [InlineData("Network", (int)Program.PanelKind.Network)]
    [InlineData("System", (int)Program.PanelKind.System)]
    [InlineData("Network,System", (int)(Program.PanelKind.Network | Program.PanelKind.System))]
    [InlineData("Fps,Clock,Network", (int)Program.PanelKind.Network)]
    public void Parse_RetientUniquementLesTableauxConcernes(string value, int expected)
    {
        Assert.Equal((Program.PanelKind)expected, Program.ParseAutoHeightPanels(value));
    }

    [Fact]
    public void Parse_IgnoreLaCasse()
    {
        Assert.Equal(Program.PanelKind.System, Program.ParseAutoHeightPanels("system"));
    }
}

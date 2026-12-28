using Microsoft.Win32;

namespace EcranLCD.Tests;

public class GameDetectionTests
{
    [Fact]
    public void LaZoneUtileDoitCouvrirLeMoniteurMemeHorsDeLEcranPrincipal()
    {
        var secondary = new Rectangle(-1920, -180, 1920, 1080);

        Assert.True(GameDetection.CoversMonitor(secondary, secondary));
        Assert.False(GameDetection.CoversMonitor(new Rectangle(-1920, -148, 1920, 1048), secondary));
        Assert.False(GameDetection.CoversMonitor(new Rectangle(0, 0, 1920, 1080), secondary));
    }

    [Fact]
    public void LesExclusionsPersonnaliseesSuiventLeProfilActif()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        try
        {
            Assert.Empty(GameDetection.LoadIgnoredApplications(root));
            string[] names = GameDetection.SaveIgnoredApplications([" LecteurPerso.EXE ", "lecteurperso", " "], root);
            Assert.Equal("LecteurPerso", Assert.Single(names));
            Assert.True(GameDetection.IsIgnored("lecteurperso", names));
            Assert.True(GameDetection.IsIgnored("POWERPNT", []));
            Assert.False(GameDetection.IsIgnored("JeuSansBordure", names));

            Program.SnapshotActiveToProfile("Bureau", root);
            GameDetection.SaveIgnoredApplications([], root);
            Assert.False(GameDetection.IsIgnored("lecteurperso", GameDetection.LoadIgnoredApplications(root)));
            Assert.True(Program.LoadProfileIntoActive("Bureau", root));
            Assert.True(GameDetection.IsIgnored("lecteurperso", GameDetection.LoadIgnoredApplications(root)));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }
}

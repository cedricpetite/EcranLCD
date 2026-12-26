using Microsoft.Win32;

namespace EcranLCD.Tests;

// Profils : validation des noms, copie complète des réglages et bascule.
public class ProfileTests
{
    private static string NewRoot() =>
        @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ValidateProfileName_RefuseUnNomVide(string? name)
    {
        Assert.NotNull(Program.ValidateProfileName(name));
    }

    [Theory]
    [InlineData("Jeu")]
    [InlineData("Bureau - travail")]
    [InlineData("Films 2026")]
    [InlineData("Été")]
    public void ValidateProfileName_AccepteUnNomSimple(string name)
    {
        Assert.Null(Program.ValidateProfileName(name));
    }

    [Fact]
    public void ValidateProfileName_RefuseBarreObliqueEtPointFinal()
    {
        Assert.NotNull(Program.ValidateProfileName(@"a\b"));
        Assert.NotNull(Program.ValidateProfileName("profil."));
        Assert.NotNull(Program.ValidateProfileName(new string('x', 61)));
    }

    [Fact]
    public void ListProfiles_InclutLeProfilActifEtParDefaut()
    {
        string root = NewRoot();
        try
        {
            Assert.Equal(new[] { Program.DefaultProfileName }, Program.ListProfiles(root));

            Program.SaveProfileName("Jeu", root);
            Assert.Equal(new[] { Program.DefaultProfileName, "Jeu" }, Program.ListProfiles(root));

            Program.SnapshotActiveToProfile("Bureau", root);
            Assert.Equal(new[] { Program.DefaultProfileName, "Bureau", "Jeu" },
                Program.ListProfiles(root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\EcranLCD-Tests", false);
        }
    }

    [Fact]
    public void SnapshotEtChargement_CopientToutesLesValeursSansProfileName()
    {
        string root = NewRoot();
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(root))
            {
                key.SetValue("Theme", "Néon", RegistryValueKind.String);
                key.SetValue("RefreshInterval", "1.5", RegistryValueKind.String);
                key.SetValue("Enabled", 0, RegistryValueKind.DWord);
                key.SetValue("ArgbMode", "Off", RegistryValueKind.String);
                key.SetValue("ArgbColor", 0xFF8040, RegistryValueKind.DWord);
                key.SetValue("ArgbZones", "board:3=008080", RegistryValueKind.String);
                key.SetValue("ProfileName", "Jeu", RegistryValueKind.String);
            }

            Program.SnapshotActiveToProfile("Jeu", root);

            using (RegistryKey snapshot = Registry.CurrentUser.OpenSubKey(
                root + @"\Profiles\Jeu")!)
            {
                Assert.Equal("Néon", snapshot.GetValue("Theme"));
                Assert.Equal("1.5", snapshot.GetValue("RefreshInterval"));
                Assert.Equal(0, snapshot.GetValue("Enabled"));
                Assert.Equal("Off", snapshot.GetValue("ArgbMode"));
                Assert.Equal(0xFF8040, snapshot.GetValue("ArgbColor"));
                Assert.Equal("board:3=008080", snapshot.GetValue("ArgbZones"));
                Assert.Null(snapshot.GetValue("ProfileName"));
            }

            // Modifie les réglages actifs puis crée un autre profil.
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(root))
            {
                key.SetValue("Theme", "Classique");
                key.SetValue("Extra", "temporaire");
                key.SetValue("ProfileName", "Bureau");
            }
            Program.SnapshotActiveToProfile("Bureau", root);

            // Retour au profil « Jeu » : les valeurs actives sont remplacées.
            Assert.True(Program.LoadProfileIntoActive("Jeu", root));
            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
            {
                Assert.Equal("Néon", active.GetValue("Theme"));
                Assert.Equal("1.5", active.GetValue("RefreshInterval"));
                Assert.Equal(0, active.GetValue("Enabled"));
                Assert.Null(active.GetValue("Extra"));
                Assert.Equal("Bureau", active.GetValue("ProfileName"));
            }

            Assert.False(Program.LoadProfileIntoActive("Inconnu", root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\EcranLCD-Tests", false);
        }
    }

    [Fact]
    public void DeleteProfile_RetireLeProfil()
    {
        string root = NewRoot();
        try
        {
            Program.SaveProfileName("Jeu", root);
            Program.SnapshotActiveToProfile("Jeu", root);
            Program.SnapshotActiveToProfile("Bureau", root);

            Assert.True(Program.ProfileExists("Bureau", root));
            Program.DeleteProfile("Bureau", root);
            Assert.False(Program.ProfileExists("Bureau", root));
            Assert.True(Program.ProfileExists("Jeu", root));
            Assert.DoesNotContain("Bureau", Program.ListProfiles(root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\EcranLCD-Tests", false);
        }
    }

    [Fact]
    public void ResetSettingsToDefaults_ConserveLesProfils()
    {
        string root = NewRoot();
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(root))
            {
                key.SetValue("Theme", "Néon");
                key.SetValue("ProfileName", "Jeu");
            }
            Program.SnapshotActiveToProfile("Jeu", root);
            Program.SnapshotActiveToProfile("Bureau", root);
            Assert.True(Program.ProfileExists("Jeu", root));

            Program.ResetSettingsToDefaults(root);

            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
            {
                Assert.Null(active.GetValue("Theme"));
                Assert.Equal(Program.DefaultProfileName, active.GetValue("ProfileName"));
            }

            // Les profils restent intacts, contenu compris.
            Assert.True(Program.ProfileExists("Jeu", root));
            Assert.True(Program.ProfileExists("Bureau", root));
            using (RegistryKey jeu = Registry.CurrentUser.OpenSubKey(root + @"\Profiles\Jeu")!)
                Assert.Equal("Néon", jeu.GetValue("Theme"));
            Assert.Equal(new[] { Program.DefaultProfileName, "Bureau", "Jeu" },
                Program.ListProfiles(root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\EcranLCD-Tests", false);
        }
    }

    [Fact]
    public void SnapshotDeSortie_IgnoreApresReinitialisation()
    {
        string root = NewRoot();
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(root))
            {
                key.SetValue("Theme", "Néon");
                key.SetValue("ProfileName", Program.DefaultProfileName,
                    RegistryValueKind.String);
            }
            Program.SnapshotActiveToProfile(Program.DefaultProfileName, root);

            Program.ResetSettingsToDefaults(root);

            // La sortie qui suit la réinitialisation ne doit pas écraser le profil enregistré.
            Assert.False(Program.SnapshotActiveProfileOnExit(true, root));
            using (RegistryKey profile = Registry.CurrentUser.OpenSubKey(
                root + @"\Profiles\" + Program.DefaultProfileName)!)
                Assert.Equal("Néon", profile.GetValue("Theme"));

            // Sans le drapeau, la sortie normale remplace bien le profil par les valeurs actives.
            Assert.True(Program.SnapshotActiveProfileOnExit(false, root));
            using (RegistryKey profile = Registry.CurrentUser.OpenSubKey(
                root + @"\Profiles\" + Program.DefaultProfileName)!)
                Assert.Null(profile.GetValue("Theme"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\EcranLCD-Tests", false);
        }
    }
}

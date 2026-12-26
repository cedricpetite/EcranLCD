using Microsoft.Win32;

namespace EcranLCD.Tests;

// Profils : validation des noms, copie complète des réglages et bascule.
public class ProfileTests
{
    private static string NewRoot() =>
        @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");

    [Fact]
    public void ProfileRestart_PreserveLePortEtLaQualite()
    {
        var start = TrayContext.CreateProfileRestartInfo("EcranLCD.exe", "COM17", 85);

        Assert.Equal("EcranLCD.exe", start.FileName);
        Assert.Equal(new[] { "--after-restart", "--port", "COM17", "--quality", "85" }, start.ArgumentList);
        Assert.Equal(new[] { "--after-restart", "--quality", "92" },
            TrayContext.CreateProfileRestartInfo("EcranLCD.exe", null, 92).ArgumentList);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ValidateProfileName_RefuseUnNomVide(string? name)
    {
        Assert.NotNull(Program.ValidateProfileName(name));
    }

    [Theory]
    [InlineData("Par défaut")]
    [InlineData(" PAR DÉFAUT ")]
    public void ValidateProfileName_ReserveLeProfilDOrigine(string name)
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
        }
    }

    [Fact]
    public void SnapshotActiveToProfile_PreserveLesVariablesEtRemplaceLaDestination()
    {
        string root = NewRoot();
        try
        {
            using (RegistryKey active = Registry.CurrentUser.CreateSubKey(root))
            {
                active.SetValue("Theme", "Néon");
                active.SetValue("ImagePath", @"%TEMP%\fond.png", RegistryValueKind.ExpandString);
                active.SetValue("ProfileName", "Bureau");
            }
            using (RegistryKey profile = Registry.CurrentUser.CreateSubKey(root + @"\Profiles\Copie"))
            {
                profile.SetValue("AncienneValeur", "à supprimer");
                profile.SetValue("ProfileName", "Ancien nom");
            }

            Program.SnapshotActiveToProfile("Copie", root);

            using RegistryKey snapshot = Registry.CurrentUser.OpenSubKey(root + @"\Profiles\Copie")!;
            Assert.Equal("Néon", snapshot.GetValue("Theme"));
            Assert.Equal(@"%TEMP%\fond.png",
                snapshot.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames));
            Assert.Equal(RegistryValueKind.ExpandString, snapshot.GetValueKind("ImagePath"));
            Assert.Null(snapshot.GetValue("AncienneValeur"));
            Assert.Null(snapshot.GetValue("ProfileName"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void ChargementDeProfil_EchecEnCours_RestaureLesValeursActives()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("Theme", "Néon");
            active.SetValue("ProfileName", "Bureau");
            active.SetValue("Image", @"%TEMP%\fond.jpg", RegistryValueKind.ExpandString);
            active.SetValue("Enabled", 0);

            var values = new Dictionary<string, (object, RegistryValueKind)>(StringComparer.OrdinalIgnoreCase)
            {
                ["Theme"] = ("Classique", RegistryValueKind.String),
                ["ProfileName"] = ("Jeu", RegistryValueKind.String),
                ["RefreshInterval"] = ("1.5", RegistryValueKind.String),
                ["Image"] = ("autre.jpg", RegistryValueKind.String),
                ["Invalid"] = ("non numérique", RegistryValueKind.DWord),
            };

            Assert.Throws<ArgumentException>(() => Program.ReplaceActiveProfileValues(active, values));
            Assert.Equal("Néon", active.GetValue("Theme"));
            Assert.Equal("Bureau", active.GetValue("ProfileName"));
            Assert.Equal(0, active.GetValue("Enabled"));
            Assert.Equal(RegistryValueKind.ExpandString, active.GetValueKind("Image"));
            Assert.Equal(@"%TEMP%\fond.jpg",
                active.GetValue("Image", null, RegistryValueOptions.DoNotExpandEnvironmentNames));
            Assert.Null(active.GetValue("RefreshInterval"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void ChargementDeProfil_AvecActivation_EnregistreLeNomEtLesValeurs()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("ProfileName", "Bureau");
            active.SetValue("Enabled", 0);
            using RegistryKey profile = active.CreateSubKey(@"Profiles\Jeu");
            profile.SetValue("ProfileName", "Ancien nom");
            profile.SetValue("Image", @"%TEMP%\fond.jpg", RegistryValueKind.ExpandString);

            Assert.True(Program.LoadProfileIntoActive("Jeu", root, activate: true));
            Assert.Equal("Jeu", active.GetValue("ProfileName"));
            Assert.Equal(RegistryValueKind.ExpandString, active.GetValueKind("Image"));
            Assert.Equal(@"%TEMP%\fond.jpg",
                active.GetValue("Image", null, RegistryValueOptions.DoNotExpandEnvironmentNames));
            Assert.Null(active.GetValue("Enabled"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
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
                key.SetValue("ArgbColor", 0x00FFFF);
                key.SetValue("ArgbMode", "Off");
                key.SetValue("ArgbOff", 1);
                key.SetValue("ArgbZones", "board:7=FF80C0");
                key.SetValue("DiskActivityLight", 1);
            }
            Program.SnapshotActiveToProfile("Jeu", root);
            Program.SnapshotActiveToProfile("Bureau", root);
            Assert.True(Program.ProfileExists("Jeu", root));

            Program.ResetSettingsToDefaults(root);

            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
            {
                Assert.Null(active.GetValue("Theme"));
                Assert.Equal(Program.DefaultProfileName, active.GetValue("ProfileName"));
                Assert.Equal(0xFF0000, active.GetValue("ArgbColor"));
                Assert.Equal("On", active.GetValue("ArgbMode"));
                Assert.Null(active.GetValue("ArgbOff"));
                Assert.Null(active.GetValue("ArgbZones"));
                Assert.Null(active.GetValue("DiskActivityLight"));
            }

            // Les profils restent intacts, contenu compris.
            Assert.True(Program.ProfileExists("Jeu", root));
            Assert.True(Program.ProfileExists("Bureau", root));
            using (RegistryKey jeu = Registry.CurrentUser.OpenSubKey(root + @"\Profiles\Jeu")!)
            {
                Assert.Equal("Néon", jeu.GetValue("Theme"));
                Assert.Equal(0x00FFFF, jeu.GetValue("ArgbColor"));
                Assert.Equal("board:7=FF80C0", jeu.GetValue("ArgbZones"));
            }
            Assert.Equal(new[] { Program.DefaultProfileName, "Bureau", "Jeu" },
                Program.ListProfiles(root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void ProfilParDefaut_IgnoreEtConserveLaCopieHeritee()
    {
        string root = NewRoot();
        try
        {
            using (RegistryKey profile = Registry.CurrentUser.CreateSubKey(
                root + @"\Profiles\" + Program.DefaultProfileName))
            {
                profile.SetValue("Theme", "Néon");
                profile.SetValue("ImagePath", @"C:\Ancienne.png");
                profile.SetValue("ArgbColor", 0x0080FF);
            }
            Program.SaveProfileName("Jeu", root);

            Assert.True(Program.LoadProfileIntoActive("PAR DÉFAUT", root, activate: true));
            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
            {
                Assert.Equal(Program.DefaultProfileName, active.GetValue("ProfileName"));
                Assert.Equal(0xFF0000, active.GetValue("ArgbColor"));
                Assert.Null(active.GetValue("Theme"));
                Assert.Null(active.GetValue("ImagePath"));
            }

            Assert.False(Program.SnapshotActiveProfileOnExit(root));
            Program.SnapshotActiveToProfile("PAR DÉFAUT", root);
            Program.DeleteProfile("PAR DÉFAUT", root);
            using RegistryKey legacy = Registry.CurrentUser.OpenSubKey(
                root + @"\Profiles\" + Program.DefaultProfileName)!;
            Assert.Equal("Néon", legacy.GetValue("Theme"));
            Assert.Equal(@"C:\Ancienne.png", legacy.GetValue("ImagePath"));
            Assert.Equal(0x0080FF, legacy.GetValue("ArgbColor"));

            Program.SaveProfileName("Jeu", root);
            Assert.True(Program.SnapshotActiveProfileOnExit(root));
            Assert.True(Program.ProfileExists("Jeu", root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void ProfilParDefaut_ExisteSansCopieDansLeRegistre()
    {
        string root = NewRoot();
        try
        {
            Assert.True(Program.ProfileExists(Program.DefaultProfileName, root));
            Assert.True(Program.LoadProfileIntoActive(Program.DefaultProfileName, root, activate: true));
            Assert.False(Program.SnapshotActiveProfileOnExit(root));
            using RegistryKey? profile = Registry.CurrentUser.OpenSubKey(
                root + @"\Profiles\" + Program.DefaultProfileName);
            Assert.Null(profile);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void ResolveDefaultImage_PrefereLePngALAncienJpeg()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("EcranLCD-");
        try
        {
            string png = Path.Combine(directory.FullName, "defaut.png");
            string jpeg = Path.Combine(directory.FullName, "image.jpg");
            Assert.Equal(png, Program.ResolveDefaultImage(directory.FullName));
            File.WriteAllBytes(jpeg, []);
            Assert.Equal(jpeg, Program.ResolveDefaultImage(directory.FullName));
            File.WriteAllBytes(png, []);
            Assert.Equal(png, Program.ResolveDefaultImage(directory.FullName));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}

using Microsoft.Win32;

namespace EcranLCD.Tests;

// Profils : validation des noms, copie complète des réglages et bascule.
public class ProfileTests
{
    private static string NewRoot() =>
        @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");

    [Fact]
    public void LesEcransPersonnalisesSuiventLeProfil()
    {
        string root = NewRoot();
        try
        {
            ScreenRotation.Screen[] screens = Program.DefaultScreens(Program.DesktopLayout);
            screens[1] = screens[1] with
            {
                Enabled = true,
                Seconds = 30,
                Layout = screens[1].Layout with { WidthPercent = 70 },
            };
            screens[2] = screens[2] with { Enabled = false, Seconds = 45 };
            Program.SaveScreens(screens, root);
            Program.SnapshotActiveToProfile("Rotation", root);
            Program.ResetSettingsToDefaults(root);

            ScreenRotation.Screen[] defaults = Program.LoadScreens(Program.DesktopLayout, root);
            Assert.Equal(1, defaults.Count(screen => screen.Enabled));
            Assert.Equal(15, defaults[0].Seconds);

            Assert.True(Program.LoadProfileIntoActive("Rotation", root));
            ScreenRotation.Screen[] custom = Program.LoadScreens(Program.DesktopLayout, root);
            Assert.Equal(2, custom.Count(screen => screen.Enabled));
            Assert.Equal(30, custom[1].Seconds);
            Assert.Equal(70, custom[1].Layout.WidthPercent);
            Assert.False(custom[2].Enabled);
            Assert.Equal(45, custom[2].Seconds);
            using RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!;
            Assert.Null(active.GetValue("SceneRotationEnabled"));
            Assert.Null(active.GetValue("SceneRotationSeconds"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void LaDispositionEnJeuSuitLeProfilSansModifierLeBureau()
    {
        string root = NewRoot();
        try
        {
            Assert.Null(Program.LoadGameLayout(root));
            const Program.PanelKind fps = Program.PanelKind.Fps;
            const Program.PanelKind gpu = Program.PanelKind.GpuAdvanced;
            var layout = new Program.PanelLayout([gpu, fps, gpu], fps | gpu, Program.PanelKind.None,
                2, Program.PanelAlignment.Bottom, 70, 20);
            Program.SaveGameLayout(layout, root);
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(root))
                key.SetValue("PanelWidthPercent", 90, RegistryValueKind.DWord);
            Program.SnapshotActiveToProfile("Jeu", root);

            Program.ResetSettingsToDefaults(root);
            Assert.Null(Program.LoadGameLayout(root));
            Assert.True(Program.LoadProfileIntoActive("Jeu", root));

            Program.PanelLayout? loaded = Program.LoadGameLayout(root);
            Assert.NotNull(loaded);
            Assert.Equal(70, loaded.WidthPercent);
            Assert.Equal(20, loaded.Transparency);
            Assert.Equal(fps | gpu, loaded.Visible);
            Assert.Equal(Program.PanelAlignment.Bottom, loaded.Alignment);
            Assert.True(Array.IndexOf(loaded.Order, gpu) < Array.IndexOf(loaded.Order, fps));
            Assert.Single(loaded.Order, kind => kind == gpu);
            using RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!;
            Assert.Equal(90, active.GetValue("PanelWidthPercent"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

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
                key.SetValue("PanelWidthPercent", 75, RegistryValueKind.DWord);
                key.SetValue("PanelTransparency", 35, RegistryValueKind.DWord);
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
                Assert.Equal(75, snapshot.GetValue("PanelWidthPercent"));
                Assert.Equal(35, snapshot.GetValue("PanelTransparency"));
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
                Assert.Equal(75, active.GetValue("PanelWidthPercent"));
                Assert.Equal(35, active.GetValue("PanelTransparency"));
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
    public void SnapshotEtChargement_CopientLesSousClesDeReglagesEtPreserventLesStats()
    {
        string root = NewRoot();
        try
        {
            using (RegistryKey active = Registry.CurrentUser.CreateSubKey(root))
            {
                active.SetValue("ProfileName", "Jeu", RegistryValueKind.String);
                using (RegistryKey taskbar = active.CreateSubKey("TaskbarMonitor"))
                {
                    taskbar.SetValue("Visible", 1, RegistryValueKind.DWord);
                    taskbar.SetValue("FontFamily", "Arial", RegistryValueKind.String);
                    taskbar.SetValue("DisplayLayout", "Compact|Gpu", RegistryValueKind.String);
                    taskbar.SetValue("DailyTraffic", "2026-12-27 1111", RegistryValueKind.String);
                }
                using (RegistryKey animation = active.CreateSubKey("StartupAnimation"))
                {
                    animation.SetValue("Enabled", 0, RegistryValueKind.DWord);
                    animation.SetValue("Style", "DarkNode", RegistryValueKind.String);
                }
                using (RegistryKey stats = active.CreateSubKey("Stats"))
                    stats.SetValue("DailyTraffic", "2026-12-27 2048", RegistryValueKind.String);
            }

            Program.SnapshotActiveToProfile("Jeu", root);

            using (RegistryKey snapshot = Registry.CurrentUser.OpenSubKey(root + @"\Profiles\Jeu")!)
            {
                using RegistryKey taskbar = snapshot.OpenSubKey("TaskbarMonitor")!;
                Assert.Equal(1, taskbar.GetValue("Visible"));
                Assert.Equal("Arial", taskbar.GetValue("FontFamily"));
                Assert.Equal("Compact|Gpu", taskbar.GetValue("DisplayLayout"));
                Assert.Null(taskbar.GetValue("DailyTraffic"));
                using RegistryKey animation = snapshot.OpenSubKey("StartupAnimation")!;
                Assert.Equal(0, animation.GetValue("Enabled"));
                Assert.Equal("DarkNode", animation.GetValue("Style"));
                Assert.Null(snapshot.OpenSubKey("Stats"));
            }

            using (RegistryKey active = Registry.CurrentUser.CreateSubKey(root))
            {
                using (RegistryKey taskbar = active.CreateSubKey("TaskbarMonitor"))
                {
                    taskbar.SetValue("Visible", 0, RegistryValueKind.DWord);
                    taskbar.SetValue("Extra", "à supprimer", RegistryValueKind.String);
                    taskbar.SetValue("DailyTraffic", "2026-12-27 3333", RegistryValueKind.String);
                }
                using (RegistryKey animation = active.CreateSubKey("StartupAnimation"))
                    animation.SetValue("Style", "LiquidSkull", RegistryValueKind.String);
                using (RegistryKey stats = active.CreateSubKey("Stats"))
                    stats.SetValue("DailyTraffic", "2026-12-27 9999", RegistryValueKind.String);
            }

            Assert.True(Program.LoadProfileIntoActive("Jeu", root));
            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
            {
                using RegistryKey taskbar = active.OpenSubKey("TaskbarMonitor")!;
                Assert.Equal(1, taskbar.GetValue("Visible"));
                Assert.Equal("Arial", taskbar.GetValue("FontFamily"));
                Assert.Null(taskbar.GetValue("Extra"));
                Assert.Null(taskbar.GetValue("DailyTraffic"));
                using RegistryKey animation = active.OpenSubKey("StartupAnimation")!;
                Assert.Equal(0, animation.GetValue("Enabled"));
                Assert.Equal("DarkNode", animation.GetValue("Style"));
                using RegistryKey stats = active.OpenSubKey("Stats")!;
                Assert.Equal("2026-12-27 9999", stats.GetValue("DailyTraffic"));
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void DemarrageWindows_ResteGlobalEtNEstPasCopieDansLesProfils()
    {
        string root = NewRoot();
        try
        {
            using (RegistryKey active = Registry.CurrentUser.CreateSubKey(root))
            {
                active.SetValue("ProfileName", "Jeu", RegistryValueKind.String);
                active.SetValue("Theme", "Néon");
                active.SetValue("StartupEnabled", 1, RegistryValueKind.DWord);
            }

            Program.SnapshotActiveToProfile("Jeu", root);
            using (RegistryKey stored = Registry.CurrentUser.OpenSubKey(root + @"\Profiles\Jeu")!)
            {
                Assert.Equal("Néon", stored.GetValue("Theme"));
                Assert.Null(stored.GetValue("StartupEnabled"));
            }

            // Une ancienne copie du réglage dans le profil est ignorée, et le
            // réglage global actif reste intact lors du chargement.
            using (RegistryKey stored = Registry.CurrentUser.OpenSubKey(
                root + @"\Profiles\Jeu", writable: true)!)
            {
                stored.SetValue("StartupEnabled", 0, RegistryValueKind.DWord);
            }
            using (RegistryKey active = Registry.CurrentUser.CreateSubKey(root))
                active.SetValue("StartupEnabled", 1, RegistryValueKind.DWord);

            Assert.True(Program.LoadProfileIntoActive("Jeu", root));
            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
                Assert.Equal(1, active.GetValue("StartupEnabled"));

            // La réinitialisation du profil « Par défaut » ne touche pas non plus
            // au réglage global.
            Program.ResetSettingsToDefaults(root);
            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
                Assert.Equal(1, active.GetValue("StartupEnabled"));

            // Un nouvel enregistrement du profil retire l'ancienne copie.
            using (RegistryKey active = Registry.CurrentUser.CreateSubKey(root))
            {
                active.SetValue("ProfileName", "Jeu", RegistryValueKind.String);
                active.SetValue("StartupEnabled", 0, RegistryValueKind.DWord);
            }
            Assert.True(Program.LoadProfileIntoActive("Jeu", root, activate: true));
            Program.SnapshotActiveToProfile("Jeu", root);
            using (RegistryKey stored = Registry.CurrentUser.OpenSubKey(root + @"\Profiles\Jeu")!)
                Assert.Null(stored.GetValue("StartupEnabled"));
            using (RegistryKey active = Registry.CurrentUser.OpenSubKey(root)!)
                Assert.Equal(0, active.GetValue("StartupEnabled"));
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChargementDeProfil_EchecEnCours_RestaureLesValeursActives(bool echecSousCles)
    {
        string root = NewRoot();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("Theme", "Néon");
            active.SetValue("ProfileName", "Bureau");
            active.SetValue("Image", @"%TEMP%\fond.jpg", RegistryValueKind.ExpandString);
            active.SetValue("Enabled", 0);
            active.SetValue("StartupEnabled", 1);

            var values = new Dictionary<string, (object, RegistryValueKind)>(StringComparer.OrdinalIgnoreCase)
            {
                ["Theme"] = ("Classique", RegistryValueKind.String),
                ["ProfileName"] = ("Jeu", RegistryValueKind.String),
                ["RefreshInterval"] = ("1.5", RegistryValueKind.String),
                ["Image"] = ("autre.jpg", RegistryValueKind.String),
            };

            if (echecSousCles)
            {
                Assert.Throws<IOException>(() => Program.ReplaceActiveProfileValues(active, values,
                    preserveStartup: true, replaceSubKeys: () =>
                    {
                        Assert.Equal("Jeu", active.GetValue("ProfileName"));
                        Assert.Null(active.GetValue("Enabled"));
                        throw new IOException("Échec des sous-clés.");
                    }));
            }
            else
            {
                values["Invalid"] = ("non numérique", RegistryValueKind.DWord);
                Assert.Throws<ArgumentException>(() => Program.ReplaceActiveProfileValues(active, values,
                    preserveStartup: true));
            }
            Assert.Equal("Néon", active.GetValue("Theme"));
            Assert.Equal("Bureau", active.GetValue("ProfileName"));
            Assert.Equal(0, active.GetValue("Enabled"));
            Assert.Equal(1, active.GetValue("StartupEnabled"));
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
    public void UnNouveauProfilActiveLesReglagesParDefautSansEcraserLeProfilSortant()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("ProfileName", "Bureau");
            active.SetValue("ImagePath", @"C:\Images\bureau.png");
            active.SetValue("ArgbColor", 0x00FF00);
            active.SetValue("StartupEnabled", 1);
            using (RegistryKey monitor = active.CreateSubKey("TaskbarMonitor"))
                monitor.SetValue("Visible", 1);
            using (RegistryKey stats = active.CreateSubKey("Stats"))
                stats.SetValue("DailyTraffic", "2026-12-28 123");

            Program.CreateAndActivateProfile("Jeu", root);

            Assert.Equal("Jeu", Program.LoadProfileName(root));
            Assert.Equal("On", active.GetValue("ArgbMode"));
            Assert.Equal(0xFF0000, active.GetValue("ArgbColor"));
            Assert.Null(active.GetValue("ImagePath"));
            Assert.Null(active.OpenSubKey("TaskbarMonitor"));
            Assert.Equal(1, active.GetValue("StartupEnabled"));
            using RegistryKey statsAfter = active.OpenSubKey("Stats")!;
            Assert.Equal("2026-12-28 123", statsAfter.GetValue("DailyTraffic"));

            using RegistryKey nouveau = active.OpenSubKey(@"Profiles\Jeu")!;
            Assert.Equal(0xFF0000, nouveau.GetValue("ArgbColor"));
            Assert.Null(nouveau.GetValue("StartupEnabled"));
            Assert.Null(nouveau.OpenSubKey("Stats"));
            using RegistryKey bureau = active.OpenSubKey(@"Profiles\Bureau")!;
            Assert.Equal(@"C:\Images\bureau.png", bureau.GetValue("ImagePath"));
            Assert.Equal(0x00FF00, bureau.GetValue("ArgbColor"));
            using RegistryKey monitorBureau = bureau.OpenSubKey("TaskbarMonitor")!;
            Assert.Equal(1, monitorBureau.GetValue("Visible"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void RenommerLeProfilRefuseUnNomDejaUtilise()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("ProfileName", "Bureau");
            using RegistryKey jeu = active.CreateSubKey(@"Profiles\Jeu");
            jeu.SetValue("Theme", "Pastel");

            Assert.Throws<IOException>(() => Program.RenameCurrentProfile("jeu", root));
            Assert.Equal("Bureau", Program.LoadProfileName(root));
            Assert.Equal("Pastel", jeu.GetValue("Theme"));

            Program.SaveProfileName(Program.DefaultProfileName, root);
            Assert.Throws<InvalidOperationException>(() => Program.RenameCurrentProfile("Personnalisé", root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Theory]
    [InlineData("Soir")]
    [InlineData("BUREAU")]
    public void RenommerLeProfilConserveSesReglagesActifs(string nom)
    {
        string root = NewRoot();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("ProfileName", "Bureau");
            active.SetValue("PanelWidthPercent", 80);
            active.SetValue("StartupEnabled", 1);
            using (RegistryKey monitor = active.CreateSubKey("TaskbarMonitor"))
                monitor.SetValue("Visible", 1);
            using (RegistryKey saved = active.CreateSubKey(@"Profiles\Bureau"))
                saved.SetValue("PanelWidthPercent", 100);

            Program.RenameCurrentProfile(nom, root);
            Program.SnapshotActiveProfileOnExit(root);

            Assert.Equal(nom, Program.LoadProfileName(root));
            Assert.Equal(80, active.GetValue("PanelWidthPercent"));
            Assert.Equal(1, active.GetValue("StartupEnabled"));
            using RegistryKey profiles = active.OpenSubKey("Profiles")!;
            Assert.Equal(nom, Assert.Single(profiles.GetSubKeyNames()));
            using RegistryKey renamed = profiles.OpenSubKey(nom)!;
            Assert.Equal(80, renamed.GetValue("PanelWidthPercent"));
            Assert.Null(renamed.GetValue("StartupEnabled"));
            using RegistryKey renamedMonitor = renamed.OpenSubKey("TaskbarMonitor")!;
            Assert.Equal(1, renamedMonitor.GetValue("Visible"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void DupliquerLeProfilCopieLesReglagesActifsEtActiveLaCopie()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("ProfileName", "Bureau");
            active.SetValue("PanelWidthPercent", 80);
            active.SetValue("StartupEnabled", 1);
            using (RegistryKey monitor = active.CreateSubKey("TaskbarMonitor"))
            {
                monitor.SetValue("Visible", 1);
                monitor.SetValue("DailyTraffic", "2026-12-28 123");
            }
            using (RegistryKey saved = active.CreateSubKey(@"Profiles\Bureau"))
                saved.SetValue("PanelWidthPercent", 90);

            Assert.Throws<ArgumentException>(() =>
                Program.CreateAndActivateProfile("bureau", root, duplicateCurrent: true));
            Program.CreateAndActivateProfile("Copie", root, duplicateCurrent: true);

            Assert.Equal("Copie", Program.LoadProfileName(root));
            Assert.Equal(80, active.GetValue("PanelWidthPercent"));
            Assert.Equal(1, active.GetValue("StartupEnabled"));
            using RegistryKey original = active.OpenSubKey(@"Profiles\Bureau")!;
            Assert.Equal(80, original.GetValue("PanelWidthPercent"));
            using RegistryKey copy = active.OpenSubKey(@"Profiles\Copie")!;
            Assert.Equal(80, copy.GetValue("PanelWidthPercent"));
            Assert.Null(copy.GetValue("StartupEnabled"));
            using RegistryKey copyMonitor = copy.OpenSubKey("TaskbarMonitor")!;
            Assert.Equal(1, copyMonitor.GetValue("Visible"));
            Assert.Null(copyMonitor.GetValue("DailyTraffic"));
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
                key.SetValue("PanelWidthPercent", 60, RegistryValueKind.DWord);
                key.SetValue("PanelTransparency", 65, RegistryValueKind.DWord);
                key.SetValue("StartupEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("CoolingPumpSpeed", 65, RegistryValueKind.DWord);
                using (RegistryKey taskbar = key.CreateSubKey("TaskbarMonitor"))
                    taskbar.SetValue("Visible", 1, RegistryValueKind.DWord);
                using (RegistryKey animation = key.CreateSubKey("StartupAnimation"))
                    animation.SetValue("Enabled", 0, RegistryValueKind.DWord);
                using (RegistryKey stats = key.CreateSubKey("Stats"))
                    stats.SetValue("DailyTraffic", "2026-12-27 2048", RegistryValueKind.String);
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
                Assert.Null(active.GetValue("PanelWidthPercent"));
                Assert.Null(active.GetValue("PanelTransparency"));
                Assert.Equal(0, active.GetValue("StartupEnabled"));
                Assert.Null(active.GetValue("CoolingPumpSpeed"));
                Assert.Null(active.OpenSubKey("TaskbarMonitor"));
                Assert.Null(active.OpenSubKey("StartupAnimation"));
                using RegistryKey stats = active.OpenSubKey("Stats")!;
                Assert.Equal("2026-12-27 2048", stats.GetValue("DailyTraffic"));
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

using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace EcranLCD.Tests;

public class ProfileBackupTests
{
    [Fact]
    public void LaSauvegardeRestaureLesProfilsEtLesCadragesSansImporterLeTrafic()
    {
        string id = Guid.NewGuid().ToString("N");
        string source = @"Software\EcranLCD-Tests\" + id + @"\Source";
        string target = @"Software\EcranLCD-Tests\" + id + @"\Cible";
        string folder = Path.Combine(Path.GetTempPath(), "EcranLCD-Sauvegarde-" + id);
        string oldInstall = Path.Combine(folder, "Ancien");
        string newInstall = Path.Combine(folder, "Nouveau");
        string images = Path.Combine(newInstall, "Diaporama");
        Directory.CreateDirectory(images);
        try
        {
            string json = Path.Combine(folder, Program.BackupFileName);
            string oldImage = Path.Combine(oldInstall, "Diaporama", "photo.png");
            string newImage = Path.Combine(images, "photo.png");
            string oldSlide = Path.Combine(oldInstall, "Diaporama", "autre.png");
            string newSlide = Path.Combine(images, "autre.png");
            File.WriteAllText(newSlide, "");
            var crop = new ImageCrop(0.1, 0.2, 0.8, 0.9);
            using (RegistryKey active = Registry.CurrentUser.CreateSubKey(source))
            {
                active.SetValue("ProfileName", "Bureau");
                active.SetValue("ImagePath", oldImage);
                active.SetValue("SlideshowFolder", Path.GetDirectoryName(oldImage)!);
                active.SetValue("PanelWidthPercent", 80);
                active.SetValue("StartupEnabled", 1);
                using RegistryKey bureau = active.CreateSubKey(@"Profiles\Bureau");
                bureau.SetValue("PanelWidthPercent", 100);
                using RegistryKey jeu = active.CreateSubKey(@"Profiles\Jeu");
                jeu.SetValue("Expand", @"%TEMP%\image.png", RegistryValueKind.ExpandString);
                jeu.SetValue("Octets", new byte[] { 1, 2 }, RegistryValueKind.Binary);
                jeu.SetValue("Liste", new[] { "a", "b" }, RegistryValueKind.MultiString);
                jeu.SetValue("Grand", 8_000_000_000L, RegistryValueKind.QWord);
                using RegistryKey monitor = active.CreateSubKey("TaskbarMonitor");
                monitor.SetValue("Visible", 1);
                monitor.SetValue("DailyTraffic", "trafic historique");
                using RegistryKey stats = active.CreateSubKey("Stats");
                stats.SetValue("DailyTraffic", "trafic global source");
            }
            Program.SaveImageCrop(oldImage, crop, source);
            Program.SaveImageCrop(oldSlide, crop, source);
            ColorFavorite favorite = ColorFavorite.Create("Néon", 0x1B9BFF);
            ColorFavorites.Save([favorite], source);
            Program.ExportProfileBackup(json, source, oldInstall);
            Assert.DoesNotContain("DailyTraffic", File.ReadAllText(json));

            using RegistryKey restored = Registry.CurrentUser.CreateSubKey(target);
            restored.SetValue("ProfileName", "Local");
            restored.SetValue("Theme", "Pastel");
            using (RegistryKey stats = restored.CreateSubKey("Stats"))
                stats.SetValue("DailyTraffic", "trafic local");
            using (RegistryKey oldBureau = restored.CreateSubKey(@"Profiles\Bureau"))
                oldBureau.SetValue("AncienReglage", 1);

            Program.ImportProfileBackup(json, target, newInstall);

            Assert.Equal("Bureau", Program.LoadProfileName(target));
            Assert.Equal(true, Program.LoadStartupEnabled(target));
            Assert.Equal(80, restored.GetValue("PanelWidthPercent"));
            Assert.Equal(newImage, restored.GetValue("ImagePath"));
            Assert.Equal(images, restored.GetValue("SlideshowFolder"));
            Assert.Equal(crop, Program.LoadImageCrop(newImage, target));
            Assert.Equal(crop, Program.LoadImageCrop(newSlide, target));
            Assert.Equal(new[] { favorite }, ColorFavorites.Load(target));
            using RegistryKey restoredMonitor = restored.OpenSubKey("TaskbarMonitor")!;
            Assert.Equal(1, restoredMonitor.GetValue("Visible"));
            using RegistryKey restoredStats = restored.OpenSubKey("Stats")!;
            Assert.Equal("trafic local", restoredStats.GetValue("DailyTraffic"));
            using RegistryKey savedLocal = restored.OpenSubKey(@"Profiles\Local")!;
            Assert.Equal("Pastel", savedLocal.GetValue("Theme"));
            using RegistryKey savedBureau = restored.OpenSubKey(@"Profiles\Bureau")!;
            Assert.Null(savedBureau.GetValue("AncienReglage"));
            Assert.Null(savedBureau.GetValue("StartupEnabled"));
            using RegistryKey savedJeu = restored.OpenSubKey(@"Profiles\Jeu")!;
            Assert.Equal(@"%TEMP%\image.png", savedJeu.GetValue("Expand", null, RegistryValueOptions.DoNotExpandEnvironmentNames));
            Assert.Equal(RegistryValueKind.ExpandString, savedJeu.GetValueKind("Expand"));
            Assert.Equal(new byte[] { 1, 2 }, (byte[])savedJeu.GetValue("Octets")!);
            Assert.Equal(new[] { "a", "b" }, (string[])savedJeu.GetValue("Liste")!);
            Assert.Equal(8_000_000_000L, savedJeu.GetValue("Grand"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\EcranLCD-Tests\" + id, false);
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void LImportRelogeLesCadragesDesFondsImplicitesEtHistoriques()
    {
        string id = Guid.NewGuid().ToString("N");
        string root = @"Software\EcranLCD-Tests\" + id;
        string source = root + @"\Source";
        string target = root + @"\Cible";
        string folder = Path.Combine(Path.GetTempPath(), "EcranLCD-Sauvegarde-" + id);
        string oldInstall = Path.Combine(folder, "Ancien");
        string newInstall = Path.Combine(folder, "Nouveau");
        Directory.CreateDirectory(newInstall);
        try
        {
            var modernCrop = new ImageCrop(0.1, 0.1, 0.8, 0.9);
            var legacyCrop = new ImageCrop(0.2, 0.1, 0.8, 0.9);
            Program.SaveProfileName("Bureau", source);
            Program.SaveImageCrop(Path.Combine(oldInstall, "defaut.png"), modernCrop, source);
            Program.SaveImageCrop(Path.Combine(oldInstall, "image.jpg"), legacyCrop, source);
            string json = Path.Combine(folder, Program.BackupFileName);
            Program.ExportProfileBackup(json, source, oldInstall);

            Program.ImportProfileBackup(json, target, newInstall);

            using RegistryKey active = Registry.CurrentUser.OpenSubKey(target)!;
            Assert.Null(active.GetValue("ImagePath"));
            Assert.Equal(modernCrop, Program.LoadImageCrop(Path.Combine(newInstall, "defaut.png"), target));
            Assert.Equal(legacyCrop, Program.LoadImageCrop(Path.Combine(newInstall, "image.jpg"), target));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void UnImportInvalideNeModifiePasLesReglages()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        string file = Path.GetTempFileName();
        try
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(root);
            active.SetValue("ProfileName", "Bureau");
            active.SetValue("PanelWidthPercent", 90);
            Program.ExportProfileBackup(file, root);
            JsonNode backup = JsonNode.Parse(File.ReadAllText(file))!;
            backup["ActiveProfile"] = "Absent";
            File.WriteAllText(file, backup.ToJsonString());

            Assert.Throws<InvalidDataException>(() => Program.ImportProfileBackup(file, root));
            Assert.Equal("Bureau", Program.LoadProfileName(root));
            Assert.Equal(90, active.GetValue("PanelWidthPercent"));
            Assert.Null(active.OpenSubKey("Profiles"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
            File.Delete(file);
        }
    }
}

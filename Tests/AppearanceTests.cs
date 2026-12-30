using System.Drawing;
using Microsoft.Win32;

namespace EcranLCD.Tests;

public class AppearanceTests
{
    [Fact]
    public void LesFavorisSontModifiablesEtRestentDansLeurProfil()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        try
        {
            Program.SaveProfileName("Bureau", root);
            Assert.Empty(ColorFavorites.Load(root));
            ColorFavorite blue = ColorFavorite.Create("Bleu nuit", 0x1144FF);
            ColorFavorite lime = ColorFavorite.Create(" ", 0x8EFF19);
            ColorFavorites.Save([blue, lime], root);
            Assert.Equal(new[] { blue, lime }, ColorFavorites.Load(root));
            Assert.Equal("#8EFF19", lime.Name);

            Program.CreateAndActivateProfile("Jeu", root);
            Assert.Empty(ColorFavorites.Load(root));
            ColorFavorite red = ColorFavorite.Create("Alerte", 0xFF2030);
            ColorFavorites.Save([red], root);
            Program.SnapshotActiveToProfile("Jeu", root);

            Assert.True(Program.LoadProfileIntoActive("Bureau", root, activate: true));
            Assert.Equal(new[] { blue, lime }, ColorFavorites.Load(root));
            ColorFavorite edited = ColorFavorite.Create("Bleu | électrique", 0x2288FF);
            ColorFavorites.Save([edited, lime], root);
            Assert.Equal(new[] { edited, lime }, ColorFavorites.Load(root));
            ColorFavorites.Save([edited], root);
            Assert.Equal(new[] { edited }, ColorFavorites.Load(root));
            ColorFavorites.Save([], root);
            Assert.Empty(ColorFavorites.Load(root));

            Assert.True(Program.LoadProfileIntoActive("Jeu", root, activate: true));
            Assert.Equal(new[] { red }, ColorFavorites.Load(root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void LaListeDeFavorisIgnoreLesEntreesInvalidesEtLesDoublons()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(root))
            {
                string[] entries = ["incorrect", "FF0040|Rose", "ff0040|Doublon", "000000|"];
                key.SetValue("ColorFavorites", entries, RegistryValueKind.MultiString);
            }

            Assert.Equal(new[] { new ColorFavorite("Rose", 0xFF0040), new ColorFavorite("#000000", 0) },
                ColorFavorites.Load(root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Theory]
    [InlineData(0, 1, 255, 255, 0, 0)]
    [InlineData(60, 1, 255, 255, 255, 0)]
    [InlineData(120, 1, 255, 0, 255, 0)]
    [InlineData(180, 1, 255, 0, 255, 255)]
    [InlineData(240, 1, 255, 0, 0, 255)]
    [InlineData(300, 1, 255, 255, 0, 255)]
    [InlineData(30, 0.5f, 160, 160, 120, 80)]
    [InlineData(220, 0, 128, 128, 128, 128)]
    [InlineData(200, 1, 0, 0, 0, 0)]
    public void LaPaletteConserveLesCouleursEtLaLuminosite(float hue, float saturation, int value, int red, int green, int blue)
    {
        Assert.Equal(Color.FromArgb(red, green, blue), ColorPickerForm.FromPalette(hue, saturation, value));
    }

    [Theory]
    [InlineData(255, 0, 0, true)]
    [InlineData(0, 255, 0, true)]
    [InlineData(0, 0, 255, false)]
    [InlineData(31, 35, 44, false)]
    public void LesApercusColoresGardentUnTexteLisible(int red, int green, int blue, bool blackText)
    {
        Assert.Equal(blackText ? Color.Black : Color.White, Ui.TextOnColor(Color.FromArgb(red, green, blue)));
    }
}

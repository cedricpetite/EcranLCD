using Microsoft.Win32;

namespace EcranLCD.Tests;

// Zone de l'image affichée : lecture mémorisée (registre), bornage et validation.
public class ImageCropTests
{
    [Fact]
    public void TryParse_LitUnRectangleValide()
    {
        Assert.True(ImageCrop.TryParse("0.1;0.2;0.8;0.9", out ImageCrop crop));
        Assert.Equal(0.1, crop.Left, 6);
        Assert.Equal(0.2, crop.Top, 6);
        Assert.Equal(0.8, crop.Right, 6);
        Assert.Equal(0.9, crop.Bottom, 6);
        Assert.True(crop.IsValid);
    }

    [Fact]
    public void TryParse_BorneLesValeursHorsLimites()
    {
        Assert.True(ImageCrop.TryParse("-1;-2;3;4", out ImageCrop crop));
        Assert.Equal(new ImageCrop(0, 0, 1, 1), crop);
    }

    [Theory]
    [InlineData("0.8;0.9;0.1;0.2")] // rectangle inversé
    [InlineData("0.5;0.5;0.5005;0.9")] // trop petit
    [InlineData("NaN;0;1;1")]
    [InlineData("0;0;Infinity;1")]
    [InlineData("0.1;0.2;0.8")] // pas assez de valeurs
    [InlineData("a;b;c;d")]
    [InlineData("")]
    public void TryParse_RefuseLesValeursInvalides(string text)
    {
        Assert.False(ImageCrop.TryParse(text, out _));
    }

    [Fact]
    public void ToString_FaitUnAllerRetour()
    {
        var crop = new ImageCrop(0.125, 0.25, 0.75, 0.875);
        Assert.True(ImageCrop.TryParse(crop.ToString(), out ImageCrop parsed));
        Assert.Equal(crop, parsed);
    }

    [Fact]
    public void SaveImageCrop_ConserveLesCadragesIndependantsDansUnProfil()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        string first = Path.Combine(Path.GetTempPath(), "Galerie", "image.png");
        string second = Path.Combine(Path.GetTempPath(), "Autre galerie", "image.png");
        var firstCrop = new ImageCrop(0.1, 0.1, 0.9, 0.9);
        var secondCrop = new ImageCrop(0.2, 0.2, 0.8, 0.8);
        try
        {
            Program.SaveImageCrop(first, firstCrop, root);
            Program.SaveImageCrop(second, secondCrop, root);
            Program.SnapshotActiveToProfile("Galerie", root);

            Program.SaveImageCrop(second, null, root);
            Assert.Equal(firstCrop, Program.LoadImageCrop(first, root));
            Assert.Null(Program.LoadImageCrop(second, root));

            Assert.True(Program.LoadProfileIntoActive("Galerie", root: root));
            Assert.Equal(firstCrop, Program.LoadImageCrop(first, root));
            Assert.Equal(secondCrop, Program.LoadImageCrop(second, root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void LoadImageCrop_PreserveLeCadrageLegacyEnModifiantUneAutreImage()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        string legacy = Path.Combine(Path.GetTempPath(), "ancienne.png");
        string other = Path.Combine(Path.GetTempPath(), "nouvelle.png");
        var crop = new ImageCrop(0.1, 0.2, 0.8, 0.9);
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(root))
            {
                key.SetValue("CropPath", legacy);
                key.SetValue("CropRect", crop.ToString());
            }

            Program.SaveImageCrop(other, crop, root);
            Assert.Equal(crop, Program.LoadImageCrop(legacy.ToUpperInvariant(), root));

            Program.SaveImageCrop(legacy, null, root);
            Assert.Null(Program.LoadImageCrop(legacy, root));
            Assert.Equal(crop, Program.LoadImageCrop(other, root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }
}

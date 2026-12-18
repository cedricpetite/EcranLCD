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
}

namespace EcranLCD.Tests;

// Sélection du thème d'affichage par son nom mémorisé.
public class ThemeTests
{
    [Fact]
    public void Find_TrouveParNom()
    {
        Assert.Same(Theme.Neon, Theme.Find("Néon"));
        Assert.Same(Theme.NeonRose, Theme.Find("Néon rose"));
        Assert.Same(Theme.Hologramme, Theme.Find("Hologramme"));
    }

    [Fact]
    public void Find_IgnoreLaCasse()
    {
        Assert.Same(Theme.Neon, Theme.Find("nÉON"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Inconnu")]
    public void Find_RetombeSurClassique(string? name)
    {
        Assert.Same(Theme.Classique, Theme.Find(name));
    }
}

namespace EcranLCD.Tests;

// ARGB par zone : identifiants, couleurs mémorisées et couleur effective.
public class ArgbZoneTests
{
    [Theory]
    [InlineData("board:2", true, 2)]
    [InlineData("GPU:6", false, 6)]
    [InlineData("gpu:3", false, 3)]
    public void TryParse_ReconnaitCarteMereEtGpu(string id, bool isBoard, int index)
    {
        Assert.True(ArgbZone.TryParse(id, out ArgbZone zone));
        Assert.Equal(isBoard, zone.IsBoard);
        Assert.Equal(index, zone.Index);
        Assert.Equal((isBoard ? "board:" : "gpu:") + index, zone.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("board")]
    [InlineData("board:")]
    [InlineData("board:x")]
    [InlineData("board:-1")]
    [InlineData("écran:1")]
    public void TryParse_RefuseLesIdentifiantsInvalides(string id)
    {
        Assert.False(ArgbZone.TryParse(id, out _));
    }

    [Fact]
    public void Labels_CorrespondentAuMateriel()
    {
        Assert.Equal("En-tête ARGB 1", ArgbZone.BoardLabel(2));
        Assert.Equal("Top Side", ArgbZone.GpuLabel(6));
        Assert.Equal("En-tête ARGB", ArgbZone.GpuLabel(3));
        Assert.Equal("Zone 9", ArgbZone.BoardLabel(9));
    }

    [Fact]
    public void Catalog_ProposeLesZonesCarteMereEtGpu()
    {
        var catalog = ArgbZone.Catalog.ToList();

        Assert.Equal(11, catalog.Count);
        Assert.Contains(new ArgbZone(true, 0), catalog);
        Assert.Contains(new ArgbZone(true, 7), catalog);
        Assert.Contains(new ArgbZone(false, 3), catalog);
        Assert.Contains(new ArgbZone(false, 6), catalog);
        Assert.Equal(11, catalog.Select(zone => zone.Id).Distinct().Count());
    }

    [Fact]
    public void UiCatalog_MasqueLesZonesInutiles()
    {
        var zones = ArgbZone.UiCatalog.Select(zone => zone.Id).ToArray();

        Assert.Equal(8, zones.Length);
        Assert.DoesNotContain("board:0", zones);
        Assert.DoesNotContain("board:1", zones);
        Assert.DoesNotContain("board:5", zones);
        Assert.Contains("board:2", zones);
        Assert.Contains("gpu:6", zones);
    }

    [Fact]
    public void ParseZoneColors_LitLesEntreesValidesEtIgnoreLesAutres()
    {
        var colors = ArgbLighting.ParseZoneColors(
            "board:2=FF0000; gpu:6=00ff00;mal;board:x=123456;gpu:3=ZZZZZZ;board:4=112233");

        Assert.Equal(3, colors.Count);
        Assert.Equal(0xFF0000, colors["board:2"]);
        Assert.Equal(0x00FF00, colors["gpu:6"]);
        Assert.Equal(0x112233, colors["board:4"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseZoneColors_ValeurVide_RetourneAucuneCouleur(string? text)
    {
        Assert.Empty(ArgbLighting.ParseZoneColors(text));
    }

    [Fact]
    public void FormatZoneColors_TrieEtNormaliseEnMajuscules()
    {
        var text = ArgbLighting.FormatZoneColors(new Dictionary<string, int>
        {
            ["gpu:6"] = 0x00ff00,
            ["board:2"] = 0xff0000,
            ["invalide"] = 0x123456,
        });

        Assert.Equal("board:2=FF0000;gpu:6=00FF00", text);
    }

    [Fact]
    public void FormatPuisParse_ConserveLesCouleurs()
    {
        var colors = new Dictionary<string, int>
        {
            ["board:7"] = 0x102030,
            ["gpu:3"] = 0xABCDEF,
        };

        var parsed = ArgbLighting.ParseZoneColors(ArgbLighting.FormatZoneColors(colors));

        Assert.Equal(colors.Count, parsed.Count);
        foreach ((string id, int value) in colors)
            Assert.Equal(value, parsed[id]);
    }

    [Fact]
    public void EffectivePacked_PrioriteALaCouleurDeZonePuisALaGenerale()
    {
        var zones = new Dictionary<string, int> { ["gpu:6"] = 0x00FF00 };

        Assert.Equal(0x00FF00, ArgbLighting.EffectivePacked(0xFF0000, zones, "gpu:6"));
        Assert.Equal(0xFF0000, ArgbLighting.EffectivePacked(0xFF0000, zones, "gpu:3"));
        Assert.Null(ArgbLighting.EffectivePacked(null, zones, "gpu:3"));
    }

    [Fact]
    public void VoyantDisque_UtiliseLaZoneTopSide()
    {
        Assert.Equal("gpu:6", ArgbLighting.DiskLightZoneId);
        Assert.True(ArgbZone.TryParse(ArgbLighting.DiskLightZoneId, out ArgbZone zone));
        Assert.Equal(AsrockGpuProtocol.TopSideChannel, zone.Index);
    }
}

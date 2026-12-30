using System.Drawing;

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
        Assert.Equal("Cpu", ArgbZone.BoardLabel(2));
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
    public void Palette_RetientLesHuitNuancesLesPlusRepresenteesSansAccentVif()
    {
        int[] colors = [0x000000, 0x202020, 0x404040, 0x606060, 0x808080, 0xA0A0A0, 0xC0C0C0, 0xE0E0E0, 0xC0A0E0];
        using var image = new Bitmap(45, 10);
        using (Graphics graphics = Graphics.FromImage(image))
        {
            int x = 0;
            for (int i = 0; i < colors.Length; i++)
            {
                int width = colors.Length - i;
                using var brush = new SolidBrush(Color.FromArgb(unchecked((int)0xFF000000) | colors[i]));
                graphics.FillRectangle(brush, x, 0, width, image.Height);
                x += width;
            }
        }

        Assert.Equal(colors.Take(8), ArgbImagePalette.Extract(image));
    }

    [Fact]
    public void Palette_IgnoreLaTransparenceEtRegroupeLesNuancesProches()
    {
        using var image = new Bitmap(4, 1);
        image.SetPixel(0, 0, Color.FromArgb(0, 0, 0, 255));
        image.SetPixel(1, 0, Color.FromArgb(255, 110, 25, 30));
        image.SetPixel(2, 0, Color.FromArgb(255, 130, 25, 30));
        image.SetPixel(3, 0, Color.FromArgb(255, 0, 140, 30));

        Assert.Equal(new[] { 0x78191E, 0x008C1E }, ArgbImagePalette.Extract(image));
    }

    [Fact]
    public void Palette_GardeLeRougeLeVertEtLeBleuVifsDevantLesOmbresDominantes()
    {
        using var image = new Bitmap(320, 60);
        using (Graphics graphics = Graphics.FromImage(image))
        {
            graphics.Clear(Color.FromArgb(1, 1, 2));
            using var shade = new SolidBrush(Color.FromArgb(5, 23, 70));
            using var blue = new SolidBrush(Color.FromArgb(14, 58, 240));
            using var red = new SolidBrush(Color.FromArgb(245, 42, 34));
            using var green = new SolidBrush(Color.FromArgb(43, 230, 34));
            graphics.FillRectangle(shade, 90, 8, 140, 44);
            graphics.FillRectangle(blue, 145, 15, 30, 30);
            graphics.FillRectangle(red, 35, 25, 10, 10);
            graphics.FillRectangle(green, 275, 25, 8, 8);
        }

        Assert.Equal(new[] { 0x0E3AF0, 0xF52A22, 0x2BE622 }, ArgbImagePalette.Extract(image));
    }

    [Fact]
    public void Palette_UnPixelVifIsoleNePrendPasLaPlaceDesCouleursVisibles()
    {
        using var image = new Bitmap(80, 80);
        using (Graphics graphics = Graphics.FromImage(image))
            graphics.Clear(Color.FromArgb(180, 160, 155));
        image.SetPixel(0, 0, Color.Magenta);

        Assert.Equal(new[] { 0xB4A09B }, ArgbImagePalette.Extract(image));
    }

    [Fact]
    public void Palette_UnAccentPresqueTransparentNePrendPasLaPlaceDesCouleursVisibles()
    {
        using var image = new Bitmap(40, 40);
        using (Graphics graphics = Graphics.FromImage(image))
            graphics.Clear(Color.FromArgb(180, 160, 155));
        for (int x = 0; x < 40; x++)
            image.SetPixel(x, 0, Color.FromArgb(4, 255, 0, 255));

        Assert.Equal(new[] { 0xB4A09B }, ArgbImagePalette.Extract(image));
    }

    [Fact]
    public void Palette_RefuseUneImageSansPixelVisible()
    {
        using var image = new Bitmap(2, 2);

        Assert.Throws<InvalidDataException>(() => ArgbImagePalette.Extract(image));
    }

    [Fact]
    public void Palette_RepartitToutesLesCouleursSurLesZonesVisiblesSansDoublonSiPossible()
    {
        int[] palette = [0, 1, 2, 3, 4, 5, 6, 7];
        var first = ArgbImagePalette.AssignToZones(palette, new Random(12));
        var second = ArgbImagePalette.AssignToZones(palette, new Random(31));

        Assert.Equal(ArgbZone.UiCatalog.Select(zone => zone.Id), first.Keys);
        Assert.Equal(palette, first.Values.Order());
        Assert.Equal(palette, second.Values.Order());
        Assert.False(first.Values.SequenceEqual(second.Values));

        var twoColors = ArgbImagePalette.AssignToZones([0x00FF00, 0x0000FF], new Random(12));
        Assert.Equal(4, twoColors.Values.Count(value => value == 0x00FF00));
        Assert.Equal(4, twoColors.Values.Count(value => value == 0x0000FF));
        Assert.All(ArgbImagePalette.AssignToZones([0x123456], new Random(12)).Values,
            value => Assert.Equal(0x123456, value));
    }

    [Fact]
    public void Palette_MelangeChangeToutesLesZonesEtConserveLesCouleurs()
    {
        int[] palette = [0x101010, 0x202020, 0x303030, 0x404040, 0x505050, 0x606060, 0x707070, 0x808080];
        var current = ArgbImagePalette.AssignToZones(palette, new Random(5));
        var mixed = ArgbImagePalette.ShuffleZones(palette, current, new Random(9));

        Assert.Equal(current.Keys, mixed.Keys);
        Assert.Equal(palette.Order(), mixed.Values.Order());
        Assert.All(mixed, pair => Assert.NotEqual(current[pair.Key], pair.Value));

        int[] twoColors = [0x00FF00, 0x0000FF];
        var alternating = ArgbImagePalette.AssignToZones(twoColors, new Random(3));
        var mixedTwo = ArgbImagePalette.ShuffleZones(twoColors, alternating, new Random(4));
        Assert.Equal(4, mixedTwo.Values.Count(value => value == 0x00FF00));
        Assert.All(mixedTwo, pair => Assert.NotEqual(alternating[pair.Key], pair.Value));

        var single = ArgbImagePalette.ShuffleZones([0x123456], new Dictionary<string, int>(), new Random(4));
        Assert.All(single.Values, value => Assert.Equal(0x123456, value));
    }

    [Fact]
    public void Palette_FormatPuisParse_ConserveLOrdreEtElimineLesDoublons()
    {
        int[] palette = [0xFF0000, 0x00FF00, 0x0000FF, 0x123456];
        string text = ArgbImagePalette.FormatPalette([.. palette, 0xFF0000, unchecked((int)0xABCDEF01)]);

        Assert.Equal("FF0000;00FF00;0000FF;123456;CDEF01", text);
        Assert.Equal(new[] { 0xFF0000, 0x00FF00, 0x0000FF, 0x123456, 0xCDEF01 },
            ArgbImagePalette.ParsePalette(text));
        Assert.Equal(new[] { 0x00FF00, 0xFF0000 },
            ArgbImagePalette.ParsePalette("00ff00;invalide;FF0000;00FF00"));
        Assert.Empty(ArgbImagePalette.ParsePalette(null));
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

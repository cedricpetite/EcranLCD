namespace EcranLCD.Tests;

// Trames et décodage des pilotes ARGB natifs (carte mère HID et GPU I2C).
public class ArgbNativeTests
{
    [Fact]
    public void Polychrome_ParseZones_DetecteLesZonesDisponiblesEtRgSwap()
    {
        var counts = new byte[64];
        byte[] table = { 1, 1, 80, 80, 5, 30, 11, 80 };
        Array.Copy(table, 0, counts, 0x04, table.Length);

        var (zones, mask) = PolychromeUsbController.ParseZones(counts, 0xDD, 0xDD);

        Assert.Equal(new[] { 0, 2, 3, 4, 6, 7 }, zones.Select(z => z.Type));
        Assert.Equal(257, zones.Sum(z => z.LedCount));
        Assert.Equal((byte)0xDD, mask);
        Assert.All(zones, z => Assert.True(z.RgSwap));
        Assert.Equal("Addressable Header 3/Audio", zones[^1].Name);
    }

    [Fact]
    public void Polychrome_ParseZones_IgnoreLesZonesIndisponiblesEtGardePchPcb()
    {
        var counts = new byte[64];
        Array.Fill(counts, (byte)0x1E, 0x04, 8);
        counts[0x04 + 0] = 1;
        counts[0x04 + 2] = 80;
        counts[0x04 + 4] = 5;
        counts[0x04 + 6] = 11;

        var (zones, mask) = PolychromeUsbController.ParseZones(counts, 0x00, 0b0101_0101);

        Assert.Equal(new[] { 0, 2, 4, 6 }, zones.Select(z => z.Type));
        Assert.Equal(new[] { false, false, true, true }, zones.Select(z => z.RgSwap));
        Assert.Equal((byte)0x50, mask);
    }

    [Fact]
    public void Polychrome_ZonePacket_RespecteModeCouleurEtRgSwap()
    {
        var color = new RgbColor(0x11, 0x22, 0x33);
        byte[] normal = PolychromeProtocol.BuildZonePacket(3, PolychromeProtocol.ModeStatic, 0x40, color, false);

        Assert.Equal(65, normal.Length);
        Assert.Equal(0x10, normal[1]);
        Assert.Equal(3, normal[3]);
        Assert.Equal(1, normal[4]);
        Assert.Equal(0x22, normal[5]);
        Assert.Equal(0x11, normal[6]);
        Assert.Equal(0x33, normal[7]);
        Assert.Equal(0x40, normal[8]);
        Assert.Equal(0xFF, normal[9]);

        byte[] swapped = PolychromeProtocol.BuildZonePacket(7, PolychromeProtocol.ModeOff, 0, color, true);
        Assert.Equal(0, swapped[4]);
        Assert.Equal(0x11, swapped[5]);
        Assert.Equal(0x22, swapped[6]);
    }

    [Fact]
    public void Polychrome_HeaderPackets_PortentLaConfigEtLesDonnees()
    {
        byte[] write = PolychromeProtocol.BuildHeaderPacket(PolychromeProtocol.RgSwapConfig, new byte[] { 0xDD });
        Assert.Equal(0x15, write[1]);
        Assert.Equal(0x03, write[3]);
        Assert.Equal(0xDD, write[4]);

        byte[] read = PolychromeProtocol.BuildReadHeaderPacket(PolychromeProtocol.LedCountConfig);
        Assert.Equal(0x14, read[1]);
        Assert.Equal(0x02, read[3]);
        Assert.Equal(65, read.Length);
    }

    [Fact]
    public void Polychrome_DecodeZoneColor_RespecteRgSwap()
    {
        var payload = new byte[64];
        payload[0x05] = 0x11;
        payload[0x06] = 0x22;
        payload[0x07] = 0x33;

        Assert.Equal("112233", PolychromeProtocol.DecodeZoneColor(payload, true).ToString());
        Assert.Equal("221133", PolychromeProtocol.DecodeZoneColor(payload, false).ToString());
    }

    [Fact]
    public void Gpu_WriteBlock_EncodeCommandeSousCommandeEtDonnees()
    {
        byte[] data = AsrockGpuProtocol.BuildChannelModeData(
            AsrockGpuProtocol.ModeStatic, 0x80, 0xFF, new RgbColor(1, 2, 3));
        Assert.Equal(new byte[] { 0x01, 1, 2, 3, 0x80, 0xFF, 0x00, 0x1A }, data);

        byte[] packet = AsrockGpuProtocol.BuildWriteBlock(0x10, 6, data);
        Assert.Equal(12, packet.Length);
        Assert.Equal(0x10, packet[0]);
        Assert.Equal(0x00, packet[1]);
        Assert.Equal(6, packet[2]);
        Assert.Equal(data, packet[3..11]);
        Assert.Equal(0, packet[11]);
    }

    [Theory]
    [InlineData(3, "ARGB Header")]
    [InlineData(6, "Top Side")]
    [InlineData(7, "Fan")]
    [InlineData(9, "Channel 9")]
    public void Gpu_ChannelName_CorrespondAuMateriel(int channel, string expected) =>
        Assert.Equal(expected, AsrockGpuProtocol.ChannelName(channel));

    [Fact]
    public void ArgbLighting_PackedColor_FaitUnAllerRetour()
    {
        var color = new RgbColor(0x12, 0x34, 0x56);
        int packed = ArgbLighting.ToPacked(color);

        Assert.Equal(0x123456, packed);
        Assert.Equal("123456", ArgbLighting.FromPacked(packed).ToString());
    }

    [Fact]
    public void BuildArgbResult_SuccesComplet_RetourneLesAppareils()
    {
        string result = ArgbLighting.BuildArgbResult(2,
            new[] { "Carte mère", "GPU" }, Array.Empty<string>(), "piloté");

        Assert.Equal("2 appareil(s) sur 2 (Carte mère, GPU)", result);
    }

    [Fact]
    public void BuildArgbResult_SuccesPartiel_LeveUneErreurDetaillée()
    {
        var error = Assert.Throws<ArgbException>(() => ArgbLighting.BuildArgbResult(1,
            new[] { "Carte mère" }, new[] { "GPU : panne" }, "piloté"));

        Assert.Contains("1/2 appareils", error.Message);
        Assert.Contains("GPU : panne", error.Message);
    }

    [Fact]
    public void BuildArgbResult_AucunAppareil_LeveUneErreur()
    {
        var error = Assert.Throws<ArgbException>(() => ArgbLighting.BuildArgbResult(0,
            Array.Empty<string>(), new[] { "carte mère : panne" }, "éteint"));

        Assert.Contains("Aucun appareil ARGB", error.Message);
        Assert.Contains("éteint", error.Message);
        Assert.Contains("carte mère : panne", error.Message);
    }

    [Fact]
    public void GetArgbGeneralColor_DistingueAbsenceEtCouleur()
    {
        Assert.Null(TrayContext.GetArgbGeneralColor(null));

        Color color = TrayContext.GetArgbGeneralColor(0xFF8040)!.Value;
        Assert.Equal(255, color.R);
        Assert.Equal(128, color.G);
        Assert.Equal(64, color.B);
    }

    // Après un changement de profil, la couleur mémorisée est réappliquée même en mode « Allumé ».
    [Theory]
    [InlineData("On", false, false, false)]
    [InlineData("On", false, true, true)]
    [InlineData("On", true, false, true)]
    [InlineData("Off", false, false, true)]
    [InlineData("Auto", false, false, true)]
    public void ShouldReapplyArgbAtStartup_RespecteModeExtinctionEtProfil(
        string mode, bool off, bool afterRestart, bool expected) =>
        Assert.Equal(expected, TrayContext.ShouldReapplyArgbAtStartup(mode, off, afterRestart));

    // Nom affiché à côté de chaque zone de la fenêtre ARGB.
    [Theory]
    [InlineData(0xFF0000, "Rouge")]
    [InlineData(0x00FF00, "Vert")]
    [InlineData(0x00FFFF, "Cyan")]
    [InlineData(0xFFFFFF, "Blanc")]
    [InlineData(0xF00000, "≈ Rouge")]
    public void ArgbColorName_NommeLaCouleur(int packed, string expected) =>
        Assert.Equal(expected, ArgbForm.ArgbColorName(packed));

    // Zone du voyant disque : identifiant connu conservé, sinon Top Side du GPU.
    [Theory]
    [InlineData("gpu:6", "gpu:6")]
    [InlineData("gpu:3", "gpu:3")]
    [InlineData("board:2", "board:2")]
    [InlineData("gpu:9", "gpu:6")]
    [InlineData("", "gpu:6")]
    [InlineData(null, "gpu:6")]
    public void NormalizeDiskLightZone_GardeUneZoneConnue(string? id, string expected) =>
        Assert.Equal(expected, ArgbLighting.NormalizeDiskLightZone(id));
}

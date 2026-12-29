namespace EcranLCD.Tests;

// Tableaux de capteurs avancés : sélection, étiquettes et calculs sans matériel.
[Collection("NetworkAdvanced")]
public class SensorPanelsTests
{
    private static readonly Program.PanelKind[] NewPanels =
    {
        Program.PanelKind.Fans, Program.PanelKind.Power, Program.PanelKind.GpuAdvanced,
        Program.PanelKind.Storage, Program.PanelKind.Memory, Program.PanelKind.NetworkAdvanced,
        Program.PanelKind.Audio, Program.PanelKind.Frequencies,
    };

    [Fact]
    public void TableauxParDefaut_ExcluentLesCapteursAvancesEtFps()
    {
        foreach (Program.PanelKind kind in NewPanels)
            Assert.Equal(0, (int)(Program.DefaultVisiblePanels & kind));
        Assert.Equal(0, (int)(Program.DefaultVisiblePanels & Program.PanelKind.Fps));
        Assert.Equal(0, (int)(Program.DefaultVisiblePanels & Program.PanelKind.CpuCores));
    }

    [Fact]
    public void TableauxParDefaut_GardentLesTableauxExistants()
    {
        Assert.NotEqual(0, (int)(Program.DefaultVisiblePanels & Program.PanelKind.Clock));
        Assert.NotEqual(0, (int)(Program.DefaultVisiblePanels & Program.PanelKind.Hardware));
        Assert.NotEqual(0, (int)(Program.DefaultVisiblePanels & Program.PanelKind.Processes));
        Assert.Equal(0, (int)(Program.DefaultVisiblePanels & Program.PanelKind.Performance));
    }

    [Fact]
    public void EditablePanelOrder_ContientTousLesTableauxPersonnalisables()
    {
        var editable = Program.EditablePanelOrder.ToList();
        Assert.Equal(18, editable.Count);
        foreach (Program.PanelKind kind in NewPanels)
            Assert.Contains(kind, editable);
        Assert.Contains(Program.PanelKind.DailyTraffic, editable);
    }

    [Theory]
    [InlineData(1, "CPU")]
    [InlineData(2, "Boîtier 1")]
    [InlineData(3, "Pompe")]
    [InlineData(7, "Boîtier 5")]
    [InlineData(9, "Ventilateur 9")]
    public void FanLabel_CorrespondAuxEnTetesDeLaCarteMere(int index, string expected)
    {
        Assert.Equal(expected, ThermalInfo.FanLabel(index));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(40, 0, 100)]
    [InlineData(40, 20, 120)]
    public void PowerEstimate_AjouteLaBaseFixe(double cpu, double gpu, double expected)
    {
        Assert.Equal(expected, ThermalInfo.PowerEstimate(cpu, gpu));
    }

    [Theory]
    [InlineData(26, "DDR4")]
    [InlineData(34, "DDR5")]
    [InlineData(0, "RAM")]
    public void DdrTypeName_ReconnaitLesTypesSmbios(int type, string expected)
    {
        Assert.Equal(expected, MemoryInfo.DdrTypeName(type));
    }

    [Fact]
    public void ComputeStats_SansEchantillon_RetourneZero()
    {
        Assert.Equal((0.0, 0.0, 0.0), NetworkAdvancedInfo.ComputeStats(Array.Empty<double?>()));
    }

    [Fact]
    public void ComputeStats_CalculeLatenceGigueEtPertes()
    {
        double?[] samples = { 10, 20, null, 30, 40, 50, 60, 20 };

        var (latency, jitter, loss) = NetworkAdvancedInfo.ComputeStats(samples);

        Assert.Equal(40, latency, 3);          // moyenne des 5 dernières réponses : 30, 40, 50, 60, 20
        Assert.Equal(15, jitter, 3);           // écarts : 10, 10, 10, 10, 10, 40
        Assert.Equal(12.5, loss, 3);           // 1 perte sur 8 mesures
    }

    [Fact]
    public void ComputeStats_ToutesLesMesuresPerdues_RetournePerteTotale()
    {
        var (latency, jitter, loss) = NetworkAdvancedInfo.ComputeStats(new double?[] { null, null });

        Assert.Equal(0, latency);
        Assert.Equal(0, jitter);
        Assert.Equal(100, loss);
    }

    [Fact]
    public void ClearInterface_InvalideLaPasserelleEtSuspendLesMesures()
    {
        try
        {
            NetworkAdvancedInfo.SetInterface("Ethernet", "Ethernet", "192.0.2.100",
                "192.0.2.1", 1000, "", -1);
            NetworkAdvancedInfo.PingGateway(_ => 10);
            Assert.Equal(1, NetworkAdvancedInfo.Current.Samples);

            NetworkAdvancedInfo.ClearInterface();

            Assert.False(NetworkAdvancedInfo.Current.Available);
            Assert.Equal("", NetworkAdvancedInfo.Current.Gateway);
            Assert.Equal(0, NetworkAdvancedInfo.Current.Samples);
            NetworkAdvancedInfo.PingGateway(_ => 20);
            Assert.Equal(0, NetworkAdvancedInfo.Current.Samples);
        }
        finally
        {
            NetworkAdvancedInfo.ClearInterface();
        }
    }

    [Theory]
    [InlineData(false, 80)]
    [InlineData(true, null)]
    public void PingGateway_IgnoreUnReleveTardifApresChangementDeReseau(
        bool returnToPreviousGateway, int? lateLatency)
    {
        const string firstGateway = "192.0.2.1";
        const string secondGateway = "192.0.2.2";
        NetworkAdvancedInfo.SetInterface("Ethernet", "Ethernet", "192.0.2.100",
            firstGateway, 1000, "", -1);
        try
        {
            NetworkAdvancedInfo.PingGateway(gateway =>
            {
                Assert.Equal(firstGateway, gateway);
                NetworkAdvancedInfo.SetInterface("Wi-Fi", "Wi-Fi", "192.0.2.101",
                    secondGateway, 300, "Réseau", 80);
                if (returnToPreviousGateway)
                {
                    NetworkAdvancedInfo.SetInterface("Ethernet", "Ethernet", "192.0.2.100",
                        firstGateway, 1000, "", -1);
                }
                return lateLatency;
            });

            string expectedGateway = returnToPreviousGateway ? firstGateway : secondGateway;
            Assert.Equal(expectedGateway, NetworkAdvancedInfo.Current.Gateway);
            Assert.Equal(0, NetworkAdvancedInfo.Current.Samples);
            NetworkAdvancedInfo.PingGateway(_ => 15);
            Assert.Equal(1, NetworkAdvancedInfo.Current.Samples);
            Assert.Equal(15, NetworkAdvancedInfo.Current.LatencyMs);
            Assert.Equal(0, NetworkAdvancedInfo.Current.LossPercent);
        }
        finally
        {
            NetworkAdvancedInfo.SetInterface("", "", "", "", 0, "", -1);
        }
    }
}

namespace EcranLCD.Tests;

// Historique des débits réseau (sans matériel : seule l'ajout de points est testé).
public class TrafficSamplerTests
{
    [Fact]
    public void Push_ConserveLesValeurs()
    {
        var sampler = new TrafficSampler();
        sampler.Push(1000, 500);
        sampler.Push(2000, 600);

        Assert.Equal(2, sampler.Count);
        Assert.Equal(2000, sampler.DownNow);
        Assert.Equal(600, sampler.UpNow);
        Assert.Equal((1000.0, 500.0), sampler.At(0));
        Assert.Equal((2000.0, 600.0), sampler.At(1));
    }

    [Fact]
    public void AccumulateInterface_EchecLecture_PurgeLaReferenceEtRepartDeZero()
    {
        var seen = new HashSet<string>();
        var interfaces = new Dictionary<string, (long Rx, long Tx)> { ["MAC"] = (100L, 100L) };
        long rx = 0;
        long tx = 0;

        Assert.Throws<IOException>(() => TrafficSampler.AccumulateInterface("MAC",
            () => throw new IOException("interface retirée"), seen, interfaces, ref rx, ref tx));
        Assert.Empty(interfaces);
        Assert.Empty(seen);

        TrafficSampler.AccumulateInterface("MAC", () => (150L, 160L),
            seen, interfaces, ref rx, ref tx);
        Assert.Equal(0L, rx);
        Assert.Equal(0L, tx);

        // Chaque relevé utilise un nouveau HashSet, comme dans Sample().
        seen.Clear();
        TrafficSampler.AccumulateInterface("MAC", () => (200L, 260L),
            seen, interfaces, ref rx, ref tx);
        Assert.Equal(50L, rx);
        Assert.Equal(100L, tx);
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(1, 30000)]
    [InlineData(5, 30000)]
    public void Enumeration_RetesteRapidementUnResultatVide(int count, long expected)
    {
        Assert.Equal(expected, TrafficSampler.GetNetworkEnumerationInterval(count));
    }

    [Fact]
    public void Push_BorneLesValeursNegatives()
    {
        var sampler = new TrafficSampler();
        sampler.Push(-5, -10);

        Assert.Equal(0, sampler.DownNow);
        Assert.Equal(0, sampler.UpNow);
    }
}

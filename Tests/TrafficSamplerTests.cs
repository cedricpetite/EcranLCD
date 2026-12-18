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
    public void Push_BorneLesValeursNegatives()
    {
        var sampler = new TrafficSampler();
        sampler.Push(-5, -10);

        Assert.Equal(0, sampler.DownNow);
        Assert.Equal(0, sampler.UpNow);
    }
}

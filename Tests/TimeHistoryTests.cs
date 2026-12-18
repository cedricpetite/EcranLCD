namespace EcranLCD.Tests;

// Anneau d'horodatages limité aux 60 dernières secondes.
public class TimeHistoryTests
{
    [Fact]
    public void ConserveLOrdreDesEchantillons()
    {
        var history = new TimeHistory();
        for (int i = 0; i < 5; i++)
            history.Add(i * 100);

        Assert.Equal(5, history.Count);
        Assert.Equal(0, history.Index(0));
        Assert.Equal(4, history.Index(4));
    }

    [Fact]
    public void OublieLesEchantillonsDePlusDe60Secondes()
    {
        var history = new TimeHistory();
        history.Add(0);
        history.Add(30_000);
        history.Add(61_000); // les deux premiers sont sortis de la fenêtre de 60 s

        Assert.Equal(2, history.Count);
    }

    [Fact]
    public void Clear_Reinitialise()
    {
        var history = new TimeHistory();
        history.Add(1);
        history.Add(2);
        history.Clear();
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void NeDepassePasLaCapacite()
    {
        var history = new TimeHistory();
        for (int i = 0; i < TimeHistory.Capacity + 50; i++)
            history.Add(i); // horodatages rapprochés : rien n'est élagué

        Assert.Equal(TimeHistory.Capacity, history.Count);
    }
}

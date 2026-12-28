using Microsoft.Win32;

namespace EcranLCD.Tests;

public class CoolingControlTests
{
    [Fact]
    public void LaConsigneManuelleEstPersisteeParCanal()
    {
        string root = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        try
        {
            Assert.Null(Program.LoadCoolingSpeed("Pump", root));
            Program.SaveCoolingSpeed("Pump", 55, root);
            Assert.Equal(55, Program.LoadCoolingSpeed("Pump", root));
            Assert.Null(Program.LoadCoolingSpeed("General", root));

            Program.SaveCoolingSpeed("Pump", null, root);
            Assert.Null(Program.LoadCoolingSpeed("Pump", root));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void LeCanalNEstDisponiblePourUneConsigneQuApresUnReleve()
    {
        var channel = new CoolingControl("Pompe", 40, 85);
        var fan = new FakeFan();

        Assert.False(channel.Current.Sampled);
        channel.Update(null, fanControlRunning: false, now: 1000);
        Assert.False(channel.Current.Sampled);

        channel.Update(new CoolingControl.Reading(fan, 45, 2200, 50),
            fanControlRunning: false, now: 2000);
        Assert.True(channel.Current.Sampled);
    }

    [Fact]
    public void LaPompeDemarreEnAutomatiqueEtSaConsigneRespecteLeMinimum()
    {
        var channel = new CoolingControl("Pompe", 40, 85);
        var fan = new FakeFan();
        var reading = new CoolingControl.Reading(fan, 45, 2200, 50);

        channel.Update(reading, fanControlRunning: false, now: 1000);
        Assert.Null(channel.Current.ManualSpeed);
        Assert.Empty(fan.Commands);

        channel.Request(15);
        channel.Update(reading, fanControlRunning: false, now: 2000);
        Assert.Equal(40, channel.Current.ManualSpeed);
        Assert.False(channel.Current.Confirmed);

        channel.Update(reading with { Duty = 40 }, fanControlRunning: false, now: 3000);
        Assert.True(channel.Current.Confirmed);

        channel.Request(null);
        channel.Update(reading, fanControlRunning: false, now: 4000);
        Assert.Null(channel.Current.ManualSpeed);
        Assert.Equal(new int?[] { 40, null }, fan.Commands);
    }

    [Fact]
    public void FanControlActifEmpecheUnePriseDeControle()
    {
        var channel = new CoolingControl("Ventilateur", 30, 85);
        var fan = new FakeFan();
        var reading = new CoolingControl.Reading(fan, 40, 700, 50);

        channel.Request(60);
        channel.Update(reading, fanControlRunning: true, now: 1000);

        Assert.Empty(fan.Commands);
        Assert.Null(channel.Current.ManualSpeed);
        Assert.Contains("FanControl", channel.Current.UnavailableReason);
    }

    [Theory]
    [InlineData(true, 50, 1800, 60)]  // FanControl reprend la main.
    [InlineData(false, 85, 1800, 60)] // Limite thermique atteinte.
    [InlineData(false, 0, 1800, 60)]  // Température indisponible.
    [InlineData(false, 50, 0, 60)]    // Le ventilateur ne tourne pas.
    [InlineData(false, 50, 1800, 40)]  // Le pilote n'applique pas la consigne.
    public void RetourEnAutomatiqueEnCasDeDefaut(bool blocked, double temperature, float rpm, float duty)
    {
        var channel = new CoolingControl("Pompe", 40, 85);
        var fan = new FakeFan();
        channel.Request(60);
        channel.Update(new CoolingControl.Reading(fan, 45, 2200, 50), fanControlRunning: false, now: 1000);

        channel.Update(new CoolingControl.Reading(fan, duty, rpm, temperature), blocked, now: 6000);

        Assert.Equal(new int?[] { 60, null }, fan.Commands);
        Assert.Null(channel.Current.ManualSpeed);
        Assert.Contains("automatique", channel.TakeWarning());
    }

    [Fact]
    public async Task LeRetourEnAutomatiqueAttendLeControleurEtSignaleUnEchec()
    {
        using var release = new ManualResetEventSlim();
        var restoring = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var failingFan = new FakeFan
        {
            Restore = () =>
            {
                restoring.SetResult();
                if (!release.Wait(TimeSpan.FromSeconds(10)))
                    throw new TimeoutException();
                throw new IOException("Pilote indisponible.");
            },
        };
        var workingFan = new FakeFan();
        var pump = new CoolingControl("Pompe", 40, 85);
        var caseFan = new CoolingControl("Boîtier", 30, 85);
        pump.Request(60);
        caseFan.Request(55);
        pump.Update(new CoolingControl.Reading(failingFan, 60, 2000, 50), false, 1000);
        caseFan.Update(new CoolingControl.Reading(workingFan, 55, 1200, 50), false, 1000);

        Task<bool> shutdown = Task.Run(() => CoolingHardware.RestoreAutomatic([pump, caseFan]));
        try
        {
            await restoring.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(shutdown.IsCompleted);
        }
        finally
        {
            release.Set();
        }
        Assert.False(await shutdown.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(new int?[] { 55, null }, workingFan.Commands);
        Assert.Contains("Impossible de rendre la main", pump.TakeWarning());
    }

    [Fact]
    public void LePilotePeutRestreindreLaPlageManuelle()
    {
        var channel = new CoolingControl("Radeon", 30, 80);
        var fan = new FakeFan { Minimum = 35, Maximum = 90 };
        var reading = new CoolingControl.Reading(fan, 0, 0, 45);

        channel.Request(100);
        channel.Update(reading, fanControlRunning: false, now: 1000);

        Assert.Equal(35, channel.Current.Minimum);
        Assert.Equal(90, channel.Current.Maximum);
        Assert.Equal(new int?[] { 90 }, fan.Commands);
    }

    private sealed class FakeFan : ICoolingFan
    {
        public float Minimum { get; init; }
        public float Maximum { get; init; } = 100;
        public bool CanRetryAutomatic => true;
        internal Action? Restore { get; init; }
        internal List<int?> Commands { get; } = new();
        public void SetManual(int percent) => Commands.Add(percent);
        public void SetAutomatic()
        {
            Commands.Add(null);
            Restore?.Invoke();
        }
    }
}

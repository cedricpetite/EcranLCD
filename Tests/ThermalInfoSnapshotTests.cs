namespace EcranLCD.Tests;

// Instantanés capteurs : mapping complet, isolation multi-GPU et retry LHM.
[Collection("ThermalInfo")]
public class ThermalInfoSnapshotTests
{
    private static ThermalInfo.GpuSnapshot FullGpu(double coreTemp = 72) => new()
    {
        CoreTemp = coreTemp,
        HotSpotTemp = 91,
        MemoryTemp = 68,
        VrmTemp = 55,
        MemoryBytes = 16_000_000_000,
        MemoryUsedBytes = 4_000_000_000,
        LoadPercent = 87,
        PowerWatts = 240,
        CoreVoltage = 1.15,
        CoreClockMhz = 2_500,
        MemoryClockMhz = 10_000,
        FanRpm = 1_400,
        FanFound = true,
        HasReadings = true,
    };

    [Fact]
    public void ApplyGpuSnapshot_AffecteToutesLesProprietesDontCoreTemp()
    {
        try
        {
            ThermalInfo.ApplyGpuSnapshot(FullGpu());

            Assert.Equal(72, ThermalInfo.GpuCoreTemp);
            Assert.Equal(91, ThermalInfo.GpuHotSpotTemp);
            Assert.Equal(68, ThermalInfo.GpuMemoryTemp);
            Assert.Equal(55, ThermalInfo.GpuVrmTemp);
            Assert.Equal(16_000_000_000, ThermalInfo.GpuMemoryBytes);
            Assert.Equal(4_000_000_000, ThermalInfo.GpuMemoryUsedBytes);
            Assert.Equal(87, ThermalInfo.GpuLoadPercent);
            Assert.Equal(240, ThermalInfo.GpuPowerWatts);
            Assert.Equal(1.15, ThermalInfo.GpuCoreVoltage);
            Assert.Equal(2_500, ThermalInfo.GpuCoreClockMhz);
            Assert.Equal(10_000, ThermalInfo.GpuMemoryClockMhz);
            Assert.Equal(1_400, ThermalInfo.GpuFanRpm);
        }
        finally
        {
            ThermalInfo.InvalidateMeasurements();
        }
    }

    [Fact]
    public void ApplySystemMeasurements_AffecteCpuEtCarteMere()
    {
        try
        {
            ThermalInfo.ApplySystemMeasurements(4_500, 125, 1.25, 3.3, 3.2, 5.1, 12.1);

            Assert.Equal(4_500, ThermalInfo.CpuClockMhz);
            Assert.Equal(125, ThermalInfo.CpuPowerWatts);
            Assert.Equal(1.25, ThermalInfo.CpuCoreVoltage);
            Assert.Equal(3.3, ThermalInfo.Board3V3);
            Assert.Equal(3.2, ThermalInfo.Board3VStandby);
            Assert.Equal(5.1, ThermalInfo.Board5V);
            Assert.Equal(12.1, ThermalInfo.Board12V);
        }
        finally
        {
            ThermalInfo.InvalidateMeasurements();
        }
    }

    [Fact]
    public void SelectGpuSnapshot_RetientLeCoreLePlusChaudSansReprendreLesValeurs()
    {
        var cold = new ThermalInfo.GpuSnapshot
        {
            CoreTemp = 45,
            MemoryBytes = 1_000,
            HasReadings = true,
        };
        var hot = new ThermalInfo.GpuSnapshot
        {
            CoreTemp = 90,
            MemoryBytes = 2_000,
            HasReadings = true,
        };
        var empty = new ThermalInfo.GpuSnapshot
        {
            CoreTemp = 999,
            MemoryBytes = 9_999,
            HasReadings = false,
        };

        Assert.Same(hot, ThermalInfo.SelectGpuSnapshot(cold, hot));
        Assert.Same(hot, ThermalInfo.SelectGpuSnapshot(hot, cold));
        Assert.Same(hot, ThermalInfo.SelectGpuSnapshot(hot, empty));
        Assert.Null(ThermalInfo.SelectGpuSnapshot(null, empty));
    }

    [Fact]
    public void SelectGpuSnapshot_UnReleveValideRemplaceUnInstantanéVide()
    {
        var empty = new ThermalInfo.GpuSnapshot { HasReadings = false };
        var valid = new ThermalInfo.GpuSnapshot
        {
            MemoryBytes = 123,
            HasReadings = true,
        };

        Assert.Same(valid, ThermalInfo.SelectGpuSnapshot(empty, valid));
    }

    [Fact]
    public void InvalidateMeasurements_EffaceToutesLesProprietesCapteur()
    {
        ThermalInfo.ApplySystemMeasurements(4_500, 125, 1.25, 3.3, 3.2, 5.1, 12.1);
        ThermalInfo.ApplyGpuSnapshot(FullGpu());

        ThermalInfo.InvalidateMeasurements();

        Assert.Equal(0, ThermalInfo.CpuClockMhz);
        Assert.Equal(0, ThermalInfo.CpuPowerWatts);
        Assert.Equal(0, ThermalInfo.CpuCoreVoltage);
        Assert.Null(ThermalInfo.Board3V3);
        Assert.Null(ThermalInfo.Board3VStandby);
        Assert.Null(ThermalInfo.Board5V);
        Assert.Null(ThermalInfo.Board12V);
        Assert.Equal(0, ThermalInfo.GpuCoreTemp);
        Assert.Equal(0, ThermalInfo.GpuHotSpotTemp);
        Assert.Equal(0, ThermalInfo.GpuMemoryTemp);
        Assert.Equal(0, ThermalInfo.GpuVrmTemp);
        Assert.Equal(0, ThermalInfo.GpuMemoryBytes);
        Assert.Equal(0, ThermalInfo.GpuMemoryUsedBytes);
        Assert.Equal(0, ThermalInfo.GpuLoadPercent);
        Assert.Equal(0, ThermalInfo.GpuPowerWatts);
        Assert.Equal(0, ThermalInfo.GpuCoreVoltage);
        Assert.Equal(0, ThermalInfo.GpuCoreClockMhz);
        Assert.Equal(0, ThermalInfo.GpuMemoryClockMhz);
        Assert.Equal(0, ThermalInfo.GpuFanRpm);
    }

    [Fact]
    public void OpenRetry_AppliqueLeBackoffSansBloquerLesAppelsPrematures()
    {
        const long start = 1_000;
        long next = ThermalInfo.ComputeNextOpenAttempt(start);

        Assert.Equal(start + ThermalInfo.OpenRetryIntervalMs, next);
        Assert.False(ThermalInfo.IsOpenRetryDue(next - 1, next));
        Assert.True(ThermalInfo.IsOpenRetryDue(next, next));
        Assert.True(ThermalInfo.IsOpenRetryDue(next + 1, next));
    }
}

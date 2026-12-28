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
    public void Health_SignaleUnReleveVideOuPerimeEtRecupereAuReleveSuivant()
    {
        const long start = 10_000;
        try
        {
            ThermalInfo.InvalidateMeasurements();
            Assert.True(ThermalInfo.GetHealth(start).IsUnavailable);

            ThermalInfo.ApplyMeasurements(start, 0, double.PositiveInfinity, double.NaN);
            Assert.True(ThermalInfo.GetHealth(start).IsUnavailable);

            ThermalInfo.ApplyMeasurements(start + 1_000, 50, 0, 0);
            Assert.False(ThermalInfo.GetHealth(start + 1_000).IsUnavailable);
            Assert.True(ThermalInfo.GetHealth(start + 6_001).IsUnavailable);

            ThermalInfo.ApplyMeasurements(start + 7_000, 50, 0, 0);
            Assert.False(ThermalInfo.GetHealth(start + 7_000).IsUnavailable);
        }
        finally
        {
            ThermalInfo.InvalidateMeasurements();
        }
    }

    [Fact]
    public void LesCapteursGpuAbsentsNeReprennentPasLaTemperatureDuCoeur()
    {
        var readings = ThermalInfo.ReadGpuTemperatures(
            [("GPU Core", 67), ("GPU Hot Spot", double.NaN), ("GPU Memory", 0), ("GPU VRM", 140)]);

        Assert.Equal((67d, 0d, 0d, 0d, 67d), readings);
        Assert.Equal((0d, 90d, 75d, 45d, 90d), ThermalInfo.ReadGpuTemperatures(
            [("GPU Hotspot", 90), ("GPU Memory Junction", 75), ("GPU VRM Temperature", 45)]));
    }

    [Fact]
    public void UnCapteurGpuDeSecoursAlimenteLAlarmeSansImiterLeCoeur()
    {
        try
        {
            ThermalInfo.InvalidateMeasurements();
            ThermalInfo.ConfigureAlarm(true, 95, 85, 70);
            var readings = ThermalInfo.ReadGpuTemperatures([("GPU Hotspot", 92)]);
            var gpu = new ThermalInfo.GpuSnapshot
            {
                CoreTemp = readings.Core,
                HotSpotTemp = readings.HotSpot,
                FallbackTemperature = readings.Fallback,
                HasReadings = true,
            };
            ThermalInfo.ApplyGpuSnapshot(gpu);
            ThermalInfo.ApplyMeasurements(10_000, 0, gpu.AlarmTemperature, 0, gpuCoreTemperature: gpu.CoreTemp);
            ThermalInfo.ApplyMeasurements(15_000, 0, gpu.AlarmTemperature, 0, gpuCoreTemperature: gpu.CoreTemp);

            Assert.Equal(0, ThermalInfo.GpuCoreTemp);
            Assert.Equal(92, ThermalInfo.GpuHotSpotTemp);
            Assert.Empty(ThermalInfo.Rows);
            Assert.Equal(new ThermalInfo.OverheatInfo("GPU", 92, 85), ThermalInfo.GetHealth(15_000).Overheat);
        }
        finally
        {
            ThermalInfo.InvalidateMeasurements();
            ThermalInfo.ConfigureAlarm(true, ThermalInfo.DefaultCpuThreshold, ThermalInfo.DefaultGpuThreshold,
                ThermalInfo.DefaultSsdThreshold);
        }
    }

    [Fact]
    public void TemperaturesDeNotification_UtilisentLesCapteursExacts()
    {
        (string Name, double Value)[] readings =
        [
            ("CPU Package", 51), ("Core Max", 46), ("CPU Package", double.NaN),
            ("GPU Core", 41), ("GPU Hot Spot", 65), ("GPU Memory", 55),
        ];

        Assert.Equal(51, ThermalInfo.FindExactTemperature(readings, ThermalInfo.CpuPackageSensor));
        Assert.Null(ThermalInfo.FindExactTemperature([("Core Max", 46)], ThermalInfo.CpuPackageSensor));
        Assert.Equal(41, ThermalInfo.FindExactTemperature(readings, "GPU Core"));
        Assert.Null(ThermalInfo.FindExactTemperature(readings, "Core Average"));
    }

    [Fact]
    public void TemperaturesDeNotification_SontEffaceesAuReleveManquantOuPerime()
    {
        const long start = 10_000;
        try
        {
            var tray = new ThermalInfo.TrayTemperatures(46, 41);
            ThermalInfo.ApplyMeasurements(start, 51, 41, 30, tray);
            Assert.Equal(tray, ThermalInfo.GetHealth(start + 5_000).Tray);
            Assert.Equal(default, ThermalInfo.GetHealth(start + 5_001).Tray);

            var gpuOnly = new ThermalInfo.TrayTemperatures(null, 40);
            ThermalInfo.ApplyMeasurements(start + 6_000, 52, 40, 30, gpuOnly);
            Assert.Equal(gpuOnly, ThermalInfo.GetHealth(start + 6_000).Tray);

            ThermalInfo.InvalidateMeasurements();
            Assert.Equal(default, ThermalInfo.GetHealth(start + 6_000).Tray);
        }
        finally
        {
            ThermalInfo.InvalidateMeasurements();
        }
    }

    [Fact]
    public void Tableau_AfficheLesMemesTemperaturesQueLaZoneDeNotification()
    {
        const long start = 10_000;
        try
        {
            ThermalInfo.ApplyMeasurements(start, cpuTemp: 51, gpuTemp: 64, ssdTemp: 30,
                tray: new ThermalInfo.TrayTemperatures(46, 41));
            ThermalInfo.TrayTemperatures tray = ThermalInfo.GetHealth(start).Tray;

            Assert.Collection(ThermalInfo.Rows,
                cpu => Assert.Equal(new ThermalInfo.Row("CPU", tray.CpuPackage!.Value), cpu),
                gpu => Assert.Equal(new ThermalInfo.Row("GPU", tray.RadeonCore!.Value), gpu),
                ssd => Assert.Equal(new ThermalInfo.Row("SSD", 30), ssd));

            ThermalInfo.ApplyMeasurements(start + 1_000, cpuTemp: 52, gpuTemp: 42, ssdTemp: 30);
            Assert.Equal(new ThermalInfo.Row("CPU", 52), ThermalInfo.Rows[0]);
            Assert.Equal(new ThermalInfo.Row("GPU", 42), ThermalInfo.Rows[1]);
            Assert.Equal(default, ThermalInfo.GetHealth(start + 1_000).Tray);
        }
        finally
        {
            ThermalInfo.InvalidateMeasurements();
        }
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

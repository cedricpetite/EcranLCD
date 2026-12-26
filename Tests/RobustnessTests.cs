namespace EcranLCD.Tests;

[Collection("Robustness")]
public class RobustnessTests
{
    [Fact]
    public void RunCleanup_IsoleLesExceptionsEtContinue()
    {
        bool continued = false;

        Program.RunCleanup(() => throw new IOException("échec volontairement simulé"), "test");
        Program.RunCleanup(() => continued = true, "test");

        Assert.True(continued);
    }

    [Fact]
    public void WriteLogToFile_EcrituresConcurrentes_SansLignePerdue()
    {
        string directory = Path.Combine(Path.GetTempPath(), "EcranLCD-log-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, "test.log");
        try
        {
            Parallel.For(0, 80, i => Program.WriteLogToFile(file, "message-" + i));

            string[] lines = File.ReadAllLines(file);
            Assert.Equal(80, lines.Length);
            Assert.Equal(80, lines.Select(line => line[(line.IndexOf("message-", StringComparison.Ordinal))..])
                .Distinct().Count());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void NormalizeRefreshInterval_BorneLesValeursInvalidesEtExcessives()
    {
        var cases = new (double Input, double Expected)[]
        {
            (double.NaN, 0.5),
            (double.PositiveInfinity, 0.5),
            (double.NegativeInfinity, 0.5),
            (-1, 0.1),
            (0, 0.1),
            (0.05, 0.1),
            (0.1, 0.1),
            (0.5, 0.5),
            (60, 60),
            (120, 60),
        };

        foreach ((double input, double expected) in cases)
            Assert.Equal(expected, Program.NormalizeRefreshInterval(input), 12);

        Assert.Equal(100, Program.RefreshIntervalMilliseconds(0.1));
        Assert.Equal(60_000, Program.RefreshIntervalMilliseconds(60));
        Assert.Equal(500, Program.RefreshIntervalMilliseconds(double.NaN));
    }

    [Fact]
    public void NormalizeSleepMinutes_EviteLesDebordements()
    {
        var cases = new (int Input, int Expected)[]
        {
            (int.MinValue, 0),
            (-1, 0),
            (0, 0),
            (60, 60),
            (Program.MaxSleepMinutes, Program.MaxSleepMinutes),
            (Program.MaxSleepMinutes + 1, Program.MaxSleepMinutes),
            (int.MaxValue, Program.MaxSleepMinutes),
        };

        foreach ((int input, int expected) in cases)
            Assert.Equal(expected, Program.NormalizeSleepMinutes(input));

        var status = Program.BuildSleepStatus(Program.MaxSleepMinutes,
            Program.SleepTarget.Both, Program.SleepWindow.Always, false);
        Assert.Equal(Program.MaxSleepMinutes * 60, status.TotalSeconds);
    }
}

[Collection("GlobalHook")]
public class HookCallbackTests
{
    [Fact]
    public void TrackCallback_ConserveLeDelegateJusquaSonRetrait()
    {
        int initial = GlobalKeyHook.ActiveCallbackCount;
        Action callback = () => { };
        try
        {
            GlobalKeyHook.TrackCallback(callback);
            GlobalKeyHook.TrackCallback(callback);
            Assert.Equal(initial + 1, GlobalKeyHook.ActiveCallbackCount);
        }
        finally
        {
            GlobalKeyHook.UntrackCallback(callback);
        }
        Assert.Equal(initial, GlobalKeyHook.ActiveCallbackCount);
    }
}

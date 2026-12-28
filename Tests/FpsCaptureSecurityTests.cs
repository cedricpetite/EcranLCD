using System.Diagnostics;
using System.IO.Pipes;
using System.Reflection;

namespace EcranLCD.Tests;

[Collection("FpsCapture")]
public class FpsCaptureSecurityTests
{
    private const string GuidN = "0123456789abcdef0123456789abcdef";
    private const string ValidPipe = "EcranLCD-fps-123-" + GuidN;

    [Fact]
    public void LeGraphiqueGardeUnInstantaneCoherentApresUnChangementDeJeu()
    {
        try
        {
            var first = new GameDetection.Game(123, "Premier", DateTime.UnixEpoch);
            FpsSampler.UpdateGame(first);
            FpsSampler.Push(80);
            FpsSampler.Push(140);
            double[] previousValues = new double[TimeHistory.Capacity];
            var previous = FpsSampler.ReadChart(previousValues);

            Assert.True(FpsSampler.UpdateGame(new GameDetection.Game(123, "Second", DateTime.UnixEpoch.AddSeconds(1))));
            double[] currentValues = new double[TimeHistory.Capacity];
            var current = FpsSampler.ReadChart(currentValues);

            Assert.Equal("Premier", previous.GameName);
            Assert.Equal(140, previous.Fps);
            Assert.Equal(new double[] { 80, 140 }, previousValues[..previous.Count]);
            Assert.Equal("Second", current.GameName);
            Assert.Equal(0, current.Fps);
            Assert.Equal(0, current.Count);
            Assert.Equal(default, current.Stats);
            FpsSampler.UpdateGame(null);
            Assert.False(FpsSampler.ReadChart(currentValues).Playing);
        }
        finally
        {
            FpsSampler.UpdateGame(null);
        }
    }

    [Fact]
    public void CapturePipeName_AccepteUniquementLeFormatGenere()
    {
        Assert.True(FpsCapture.IsValidCapturePipeName(ValidPipe));
        Assert.True(FpsCapture.IsValidCapturePipeName(
            "EcranLCD-fps-999-0123456789ABCDEF0123456789ABCDEF"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("EcranLCD-fps-0-0123456789abcdef0123456789abcdef")]
    [InlineData("EcranLCD-fps-123-abc")]
    [InlineData("EcranLCD-fps-123-0123456789abcdef0123456789abcdef-extra")]
    [InlineData("ecranlcd-fps-123-0123456789abcdef0123456789abcdef")]
    [InlineData("EcranLCD-fps-123-0123456789abcdef0123456789abcdef --stop_existing_session")]
    public void CapturePipeName_RefuseLesValeursInvalidesOuInjectees(string? pipeName)
    {
        Assert.False(FpsCapture.IsValidCapturePipeName(pipeName));
    }

    [Fact]
    public void PresentMonStartInfo_UtiliseUneSessionUniqueSansStopGlobal()
    {
        ProcessStartInfo start = FpsCapture.CreatePresentMonStartInfo("PresentMon.exe", ValidPipe);

        Assert.Equal("PresentMon.exe", start.FileName);
        Assert.Equal(new[]
        {
            "--session_name", ValidPipe, "--output_stdout", "--no_console_stats",
        }, start.ArgumentList);
        Assert.DoesNotContain("--stop_existing_session", start.ArgumentList);
    }

    [Fact]
    public void ParentAlive_ExigeLePidEtLaMemeHeureDeDemarrage()
    {
        using Process current = Process.GetCurrentProcess();

        Assert.True(FpsCapture.IsParentAlive(current.Id, current.StartTime.Ticks));
        Assert.False(FpsCapture.IsParentAlive(current.Id, current.StartTime.Ticks + 1));
        Assert.False(FpsCapture.IsParentAlive(current.Id, 0));
        Assert.False(FpsCapture.IsParentAlive(0, current.StartTime.Ticks));
        Assert.False(FpsCapture.IsParentAlive(int.MaxValue, 1));
    }

    [Fact]
    public void Run_RefuseLesParentsInvalidesSansAttendreUnPipe()
    {
        Assert.Equal(1, FpsCapture.Run("", 0, 0));
        Assert.Equal(1, FpsCapture.Run(ValidPipe, 0, 0));
        Assert.Equal(1, FpsCapture.Run(ValidPipe, 123, 0));
        Assert.Equal(0, FpsCapture.Run(ValidPipe, int.MaxValue, 1));
    }

    [Fact]
    public async Task StartCaptureAsync_LaisseArreterUneElevationEnCoursSansDeuxiemeDemande()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task start = FpsSampler.StartCaptureAsync(_ =>
        {
            entered.SetResult();
            release.Task.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            return null;
        });

        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(start.IsCompleted);

            FpsSampler.StopCapture();
            int launches = 0;
            await FpsSampler.StartCaptureAsync(_ =>
            {
                launches++;
                return null;
            }).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal(0, launches);
        }
        finally
        {
            FpsSampler.StopCapture();
            release.TrySetResult();
            await start.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.Null(FpsSampler.ConsumeError());
    }

    [Fact]
    public void CaptureOnce_TransmetLesDernieresLignesApresLaSortieDuProcessus()
    {
        using var writer = new StringWriter();
        ProcessStartInfo start = TestCapture("echo ligne-1&echo ligne-2&echo ligne-3");

        FpsCapture.CaptureResult result = FpsCapture.CaptureOnce(writer, start, () => true);

        Assert.True(result.StreamDrained);
        Assert.Equal(0, result.ExitCode);
        Assert.Equal(3, result.Lines);
        Assert.Equal($"ligne-1{Environment.NewLine}ligne-2{Environment.NewLine}ligne-3{Environment.NewLine}",
            writer.ToString());
    }

    [Fact]
    public void CaptureOnce_UnCanalFermeNeComptePasLaLigneEchouee()
    {
        using var writer = new BrokenWriter();
        FpsCapture.CaptureResult result = FpsCapture.CaptureOnce(writer, TestCapture("echo ligne"), () => true);

        Assert.False(result.StreamDrained);
        Assert.Equal(-1, result.ExitCode);
        Assert.Equal(0, result.Lines);
    }

    [Fact]
    public void CaptureOnce_SarreteQuandLeParentDisparaitSansAttendreUneLigne()
    {
        using var writer = new StringWriter();
        var start = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"Start-Sleep -Seconds 15\"")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        };
        int checks = 0;

        FpsCapture.CaptureResult result = FpsCapture.CaptureOnce(writer, start, () => ++checks == 1);

        Assert.True(result.StoppedByParent);
        Assert.False(result.StreamDrained);
        Assert.Equal(0, result.Lines);
        Assert.InRange(result.ElapsedMs, 0, 5_000);
    }

    private static ProcessStartInfo TestCapture(string command) => new("cmd.exe", "/d /c " + command)
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        CreateNoWindow = true,
    };

    private sealed class BrokenWriter : StringWriter
    {
        public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
            => Task.FromException(new IOException("Canal fermé."));
    }

    [Fact]
    public void ParseCsvLine_LitUneVirguleEtDesGuillemetsDansUnChamp()
    {
        Assert.Equal(new[] { "jeu,\"beta\".exe", "42", "16", "" },
            FpsSampler.ParseCsvLine("\"jeu,\"\"beta\"\".exe\",42,16,"));
        Assert.Empty(FpsSampler.ParseCsvLine("\"jeu,42,16"));
    }

    [Theory]
    [InlineData("Infinity")]
    [InlineData("NaN")]
    [InlineData("1e400")]
    [InlineData("-16")]
    [InlineData("0")]
    public void TryParseFrameTime_IgnoreLesMesuresInvalides(string text)
    {
        Assert.False(FpsSampler.TryParseFrameTime(text, out double milliseconds));
        Assert.Equal(0, milliseconds);
        Assert.True(FpsSampler.TryParseFrameTime("16.5", out milliseconds));
        Assert.Equal(16.5, milliseconds);
    }

    [Fact]
    public async Task StopCapture_FermeLeCanalPourQueLEnfantNettoieSaSession()
    {
        Type sampler = typeof(FpsSampler);
        FieldInfo pipeField = sampler.GetField("_pipe", BindingFlags.Static | BindingFlags.NonPublic)!;
        FieldInfo childField = sampler.GetField("_captureChild", BindingFlags.Static | BindingFlags.NonPublic)!;
        FieldInfo stoppingField = sampler.GetField("_captureStopping", BindingFlags.Static | BindingFlags.NonPublic)!;
        MethodInfo finish = sampler.GetMethod("FinishCapture", BindingFlags.Static | BindingFlags.NonPublic)!;
        string pipeName = $"EcranLCD-fps-{Environment.ProcessId}-{Guid.NewGuid():N}";
        using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        string command = $"$pipe = [IO.Pipes.NamedPipeClientStream]::new('.', '{pipeName}', 'InOut');"
            + " $pipe.Connect(5000); $null = $pipe.ReadByte(); $pipe.Dispose(); exit 42";
        Process? child = null;
        try
        {
            child = Process.Start(new ProcessStartInfo("powershell.exe",
                $"-NoProfile -NonInteractive -Command \"{command}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            Assert.NotNull(child);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await pipe.WaitForConnectionAsync(timeout.Token);
            pipeField.SetValue(null, pipe);
            childField.SetValue(null, child);
            stoppingField.SetValue(null, false);

            FpsSampler.StopCapture();

            await child.WaitForExitAsync(timeout.Token);
            Assert.Equal(42, child.ExitCode);
            finish.Invoke(null, new object?[] { pipe, false, null });
            Assert.Null(pipeField.GetValue(null));
            Assert.Null(childField.GetValue(null));
            Assert.False((bool)stoppingField.GetValue(null)!);
        }
        finally
        {
            if (child is not null)
            {
                try { if (!child.HasExited) child.Kill(entireProcessTree: true); } catch { }
                child.Dispose();
            }
            pipeField.SetValue(null, null);
            childField.SetValue(null, null);
            stoppingField.SetValue(null, false);
        }
    }
}

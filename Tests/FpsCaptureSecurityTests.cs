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
    public void StopCapture_TueLeProcessusEnfantSuiviEtNettoieLETat()
    {
        Type sampler = typeof(FpsSampler);
        FieldInfo pipeField = sampler.GetField("_pipe", BindingFlags.Static | BindingFlags.NonPublic)!;
        FieldInfo childField = sampler.GetField("_captureChild", BindingFlags.Static | BindingFlags.NonPublic)!;
        FieldInfo stoppingField = sampler.GetField("_captureStopping", BindingFlags.Static | BindingFlags.NonPublic)!;
        MethodInfo finish = sampler.GetMethod("FinishCapture", BindingFlags.Static | BindingFlags.NonPublic)!;
        string pipeName = $"EcranLCD-fps-{Environment.ProcessId}-{Guid.NewGuid():N}";
        using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        Process? child = null;
        try
        {
            child = Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 30 /nobreak >nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            Assert.NotNull(child);
            pipeField.SetValue(null, pipe);
            childField.SetValue(null, child);
            stoppingField.SetValue(null, false);

            FpsSampler.StopCapture();

            Assert.True(child.WaitForExit(5000), "Le processus enfant n'a pas été arrêté.");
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

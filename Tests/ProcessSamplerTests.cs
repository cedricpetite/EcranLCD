using System.Diagnostics;
using System.Reflection;

namespace EcranLCD.Tests;

[Collection("ProcessSampler")]
public class ProcessSamplerTests
{
    private static readonly FieldInfo Busy = typeof(ProcessSampler).GetField(
        "_busy", BindingFlags.Static | BindingFlags.NonPublic)!;
    private static readonly FieldInfo LastSample = typeof(ProcessSampler).GetField(
        "_lastSample", BindingFlags.Static | BindingFlags.NonPublic)!;

    private static void ResetScheduler()
    {
        Busy.SetValue(null, 0);
        LastSample.SetValue(null, 0L);
    }

    [Fact]
    public void ScheduleSample_NeBloquePasAppelantEtEmpecheLeChevauchement()
    {
        ResetScheduler();
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        using var secondStarted = new ManualResetEventSlim();
        try
        {
            var watch = Stopwatch.StartNew();
            ProcessSampler.ScheduleSample(() =>
            {
                started.Set();
                release.Wait(TimeSpan.FromSeconds(5));
                finished.Set();
            });
            watch.Stop();

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1),
                "L'appelant a attendu la fin du relevé.");
            Assert.True(started.Wait(TimeSpan.FromSeconds(2)));

            // L'intervalle est écoulé : seul _busy peut maintenant bloquer ce second appel.
            LastSample.SetValue(null, Environment.TickCount64 - 2000);
            ProcessSampler.ScheduleSample(() => secondStarted.Set());
            Assert.False(secondStarted.Wait(TimeSpan.FromMilliseconds(200)));

            release.Set();
            Assert.True(finished.Wait(TimeSpan.FromSeconds(2)));
            Assert.False(secondStarted.Wait(TimeSpan.FromMilliseconds(200)));
        }
        finally
        {
            release.Set();
            finished.Wait(TimeSpan.FromSeconds(2));
            ResetScheduler();
        }
    }
}

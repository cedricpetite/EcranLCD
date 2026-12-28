using System.Runtime.InteropServices;

namespace EcranLCD.Tests;

public class SessionEndTests
{
    private const int QueryEndSession = 0x0011;

    [Fact]
    public void FinDeSession_RendLaMainAuRefroidissementAvantDeRepondreAWindows()
    {
        var fan = new FakeFan();
        var control = new CoolingControl("Pompe", 40, 85);
        control.Request(60);
        control.Update(new CoolingControl.Reading(fan, 60, 1200, 45), false, 1);
        Assert.Equal(60, fan.Speed);

        bool restored = false;
        using var window = new SessionEndWindow(() =>
            restored = SessionEndWindow.WaitForRestoration(Task.Run(() =>
            {
                Thread.Sleep(100);
                return control.RestoreAutomatic();
            }), TimeSpan.FromSeconds(3)));

        SendMessage(window.Handle, SessionEndWindow.EndSessionMessage, 1, 0);

        Assert.True(restored);
        Assert.Null(fan.Speed);
    }

    [Fact]
    public void FermetureDemandeeOuAnnulee_NeDeclencheRien()
    {
        int calls = 0;
        using var window = new SessionEndWindow(() => calls++);

        Assert.NotEqual(IntPtr.Zero, SendMessage(window.Handle, QueryEndSession, 0, 0));
        SendMessage(window.Handle, SessionEndWindow.EndSessionMessage, 0, 0);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void PiloteBloque_NAttendPasIndefiniment()
    {
        var blocked = new TaskCompletionSource<bool>();
        Assert.False(SessionEndWindow.WaitForRestoration(blocked.Task, TimeSpan.FromMilliseconds(50)));
        Assert.False(SessionEndWindow.WaitForRestoration(Task.FromResult(false), TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void LeJournalDesTestsNEstPasCeluiDeLUtilisateur()
    {
        string message = "journal de test " + Guid.NewGuid().ToString("N");
        Program.WriteLog(message);

        Assert.Equal(TestLog.Folder, Program.LogDirectory);
        Assert.Contains(message, File.ReadAllText(Path.Combine(TestLog.Folder, "ecranlcd.log")));
    }

    private sealed class FakeFan : ICoolingFan
    {
        internal int? Speed { get; private set; }
        public float Minimum => 0;
        public float Maximum => 100;
        public bool CanRetryAutomatic => true;
        public void SetManual(int percent) => Speed = percent;
        public void SetAutomatic() => Speed = null;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
}

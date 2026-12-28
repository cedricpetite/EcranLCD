namespace EcranLCD;

// Fenêtre invisible de premier niveau : Windows n'envoie pas la fin de session
// aux fenêtres de messages ni aux contrôles sans parent.
internal sealed class SessionEndWindow : NativeWindow, IDisposable
{
    internal const int EndSessionMessage = 0x0016;
    private readonly Action _ended;

    internal SessionEndWindow(Action ended)
    {
        _ended = ended;
        CreateHandle(new CreateParams { Caption = "EcranLCD - fin de session" });
    }

    internal static bool WaitForRestoration(Task<bool> restoration, TimeSpan timeout) =>
        restoration.Wait(timeout) && restoration.Result;

    protected override void WndProc(ref Message m)
    {
        // wParam est nul si une autre application a annulé la fermeture.
        if (m.Msg == EndSessionMessage && m.WParam != IntPtr.Zero)
        {
            m.Result = IntPtr.Zero;
            _ended();
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose() => DestroyHandle();
}

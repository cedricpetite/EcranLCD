namespace EcranLCD;

internal sealed class ScreenRotation
{
    internal sealed record Screen(Program.PanelLayout Layout, bool Enabled, int Seconds);

    internal const int ScreenCount = 3;
    internal const int DefaultSeconds = 15;
    internal const int MinSeconds = 5;
    internal const int MaxSeconds = 120;

    private Screen[] _enabled = [];
    private int _index;
    private long? _lastTick;
    private long _remaining;

    internal ScreenRotation(Screen[] screens) => SetScreens(screens);

    internal IReadOnlyList<Screen> Screens { get; private set; } = [];
    internal int EnabledCount => _enabled.Length;
    internal Program.PanelLayout Current => _enabled.Length == 0 ? Screens[0].Layout : _enabled[_index].Layout;

    internal void SetScreens(Screen[] screens)
    {
        if (screens.Length != ScreenCount)
            throw new ArgumentException("Il faut exactement trois écrans.", nameof(screens));

        Screens = Array.AsReadOnly(screens);
        _enabled = screens.Where(screen => screen.Enabled).ToArray();
        _index = 0;
        _lastTick = null;
        _remaining = CurrentSeconds * 1000L;
    }

    internal void Update(long now, bool paused)
    {
        if (paused || _enabled.Length <= 1)
        {
            _lastTick = null;
            return;
        }

        if (_lastTick is long previous)
            _remaining -= now - previous;
        if (_remaining <= 0)
        {
            _index = (_index + 1) % _enabled.Length;
            _remaining = CurrentSeconds * 1000L;
        }
        _lastTick = now;
    }

    private int CurrentSeconds => _enabled.Length == 0 ? Screens[0].Seconds : _enabled[_index].Seconds;
}

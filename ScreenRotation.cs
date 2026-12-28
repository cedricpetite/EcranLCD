namespace EcranLCD;

internal sealed class ScreenRotation
{
    internal sealed record Screen(Program.PanelLayout Layout, bool Enabled, int Seconds);

    internal const int ScreenCount = 3;
    internal const int DefaultSeconds = 15;
    internal const int MinSeconds = 5;
    internal const int MaxSeconds = 120;

    private int[] _enabled = [];
    private int _index;
    private long? _lastTick;
    private long _remaining;

    internal ScreenRotation(Screen[] screens) => SetScreens(screens);

    internal IReadOnlyList<Screen> Screens { get; private set; } = [];
    internal int EnabledCount => _enabled.Length;
    internal Program.PanelLayout Current => CurrentScreen.Layout;

    private Screen CurrentScreen => Screens[_enabled.Length == 0 ? 0 : _enabled[_index]];

    internal void SetScreens(Screen[] screens)
    {
        if (screens.Length != ScreenCount)
            throw new ArgumentException("Il faut exactement trois écrans.", nameof(screens));

        int previousSlot = _enabled.Length == 0 ? -1 : _enabled[_index];
        bool wasRotating = _enabled.Length > 1;
        Screens = Array.AsReadOnly(screens);
        _enabled = Enumerable.Range(0, screens.Length).Where(slot => screens[slot].Enabled).ToArray();
        int previousIndex = Array.IndexOf(_enabled, previousSlot);
        _index = Math.Max(0, previousIndex);
        long duration = CurrentScreen.Seconds * 1000L;
        if (previousIndex >= 0 && wasRotating && _enabled.Length > 1)
        {
            _remaining = Math.Min(_remaining, duration);
        }
        else
        {
            _lastTick = null;
            _remaining = duration;
        }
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
            _remaining = CurrentScreen.Seconds * 1000L;
        }
        _lastTick = now;
    }
}

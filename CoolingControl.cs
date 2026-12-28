using System.Diagnostics;
using System.Runtime.CompilerServices;
using LibreHardwareMonitor.Hardware;

namespace EcranLCD;

internal interface ICoolingFan
{
    float Minimum { get; }
    float Maximum { get; }
    bool CanRetryAutomatic { get; }
    void SetManual(int percent);
    void SetAutomatic();
}

internal sealed class CoolingControl(string label, int minimum, double temperatureLimit, string? key = null)
{
    internal readonly record struct Reading(ICoolingFan? Control, float? Duty, float? Rpm, double Temperature);

    internal string Key => key ?? label;

    internal readonly record struct Status(float? Duty, float? Rpm, int Minimum, int Maximum,
        int? ManualSpeed, bool Confirmed, string? UnavailableReason, bool Sampled);

    private const long FeedbackTimeoutMs = 5_000;
    private readonly object _gate = new();
    private Status _status = new(null, null, minimum, 100, null, false, "Détection du canal en cours.", false);
    private (int? Speed, bool Pending) _request;
    private string? _warning;
    private bool _sampled;

    // Seul le thread de relevé des capteurs lit ou modifie ce contrôleur.
    private ICoolingFan? _owner;
    private int _target;
    private bool _confirmed;
    private bool _restorePending;
    private long _lastFeedback;

    internal string Label => label;

    internal Status Current
    {
        get { lock (_gate) return _status; }
    }

    internal void Request(int? percent)
    {
        lock (_gate)
            _request = (percent, true);
    }

    internal string? TakeWarning()
    {
        lock (_gate)
        {
            string? warning = _warning;
            _warning = null;
            return warning;
        }
    }

    internal void Update(Reading? reading, bool fanControlRunning, long now)
    {
        (int? Speed, bool Pending) request;
        lock (_gate)
        {
            request = _request;
            _request = default;
        }

        int lower = minimum;
        int upper = 100;
        string? reason = GetUnavailableReason(reading, fanControlRunning, ref lower, ref upper);
        bool userRequestedAuto = request is { Pending: true, Speed: null };
        if (_owner is not null && (_restorePending || userRequestedAuto || reason is not null
            || !ReferenceEquals(_owner, reading?.Control)))
        {
            if (RestoreAutomatic() && !userRequestedAuto)
                Warn(reason is null ? "Retour en automatique." : "Retour en automatique. " + reason);
        }

        if (!_restorePending && request is { Pending: true, Speed: int percent }
            && reason is null && reading is { Control: { } control })
        {
            int speed = Math.Clamp(percent, lower, upper);
            if (_owner is null || _target != speed)
                ApplyManual(control, speed, now);
        }
        else if (request is { Pending: true, Speed: not null } && reason is not null)
            Warn(reason);

        if (_owner is not null && !_restorePending && reading is { } feedback && _lastFeedback != now)
        {
            if (feedback.Duty is float duty && Math.Abs(duty - _target) <= 5
                && feedback.Rpm is float rpm && float.IsFinite(rpm) && rpm > 0)
            {
                _confirmed = true;
                _lastFeedback = now;
            }
            else if (now - _lastFeedback >= FeedbackTimeoutMs && RestoreAutomatic())
                Warn("Retour en automatique : la vitesse demandée n’a pas été confirmée.");
        }

        if (reading is not null)
            _sampled = true;
        var status = new Status(reading?.Duty, reading?.Rpm, lower, upper,
            _owner is null ? null : _target, _confirmed,
            _restorePending ? "Retour en automatique non confirmé." : reason, _sampled);
        lock (_gate)
            _status = status;
    }

    private string? GetUnavailableReason(Reading? reading, bool fanControlRunning, ref int lower, ref int upper)
    {
        if (fanControlRunning)
            return "Quitte FanControl pour régler la vitesse depuis EcranLCD.";
        if (reading is not { Control: { } control } current)
            return "Canal de refroidissement indisponible.";
        if (!double.IsFinite(current.Temperature) || current.Temperature <= 0)
            return "Température indisponible.";
        if (current.Temperature >= temperatureLimit)
            return "Température trop élevée pour le mode manuel.";

        float hardwareMin = control.Minimum;
        float hardwareMax = control.Maximum;
        if (!float.IsFinite(hardwareMin) || !float.IsFinite(hardwareMax)
            || hardwareMin > 100 || hardwareMax < minimum)
            return "Plage de vitesse manuelle indisponible.";

        lower = (int)Math.Ceiling(Math.Max(minimum, hardwareMin));
        upper = (int)Math.Floor(Math.Min(100, hardwareMax));
        return lower <= upper ? null : "Plage de vitesse manuelle indisponible.";
    }

    private void ApplyManual(ICoolingFan control, int speed, long now)
    {
        // Garder le contrôleur même si SetSoftware échoue après une écriture partielle.
        if (_owner is null || _confirmed)
            _lastFeedback = now;
        _owner = control;
        _target = speed;
        _confirmed = false;
        try
        {
            control.SetManual(speed);
        }
        catch (Exception ex)
        {
            if (RestoreAutomatic())
                Warn("Vitesse manuelle impossible. " + ex.Message);
        }
    }

    internal bool RestoreAutomatic()
    {
        if (_owner is null)
            return true;

        try
        {
            // LHM modifie son mode interne avant l'appel au pilote. Si cet appel
            // a échoué, rappeler SetDefault dans ce même mode ne réessaie rien.
            if (_restorePending && !_owner.CanRetryAutomatic)
                return false;
            _owner.SetAutomatic();
            _owner = null;
            _confirmed = false;
            _restorePending = false;
            return true;
        }
        catch (Exception ex)
        {
            if (!_restorePending)
                Warn("Impossible de rendre la main au contrôleur. " + ex.Message);
            _restorePending = true;
            return false;
        }
    }

    private void Warn(string message)
    {
        string warning = label + " : " + message;
        Program.WriteLog("Refroidissement : " + warning);
        lock (_gate)
            _warning = warning;
    }
}

internal static class CoolingHardware
{
    internal const string RadeonName = "AMD Radeon RX 9060 XT";
    internal static readonly CoolingControl General = new("Ventilateur général", 30, 85, "General");
    internal static readonly CoolingControl Pump = new("Pompe", 40, 85, "Pump");
    internal static readonly CoolingControl Radeon = new("Radeon RX 9060 XT", 30, 80, "Radeon");
    private static readonly ConditionalWeakTable<IControl, BoardFan> BoardControls = new();
    private static AdlxFanControl? _radeonControl;
    private static long _nextAdlxAttempt;

    internal static IEnumerable<CoolingControl> Channels
    {
        get
        {
            yield return General;
            yield return Pump;
            yield return Radeon;
        }
    }

    internal static void Sample(Computer? computer, double cpuTemperature)
    {
        IHardware? board = computer?.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Motherboard
            && h.Name == "ASRock B660 Steel Legend");
        IHardware? superIo = board?.SubHardware.FirstOrDefault(h => h.Identifier.ToString() == "/lpc/nct6796dr/0");
        IHardware[] gpus = computer?.Hardware.Where(h => h.HardwareType == HardwareType.GpuAmd
            && h.Name == RadeonName).Take(2).ToArray() ?? [];
        IHardware? radeon = gpus.Length == 1 ? gpus[0] : null;
        double gpuTemperature = radeon?.Sensors
            .Where(s => s.SensorType == SensorType.Temperature
                && (s.Name == "GPU Core" || s.Name is "GPU Hot Spot" or "GPU Hotspot"))
            .Max(s => s.Value) ?? 0;

        bool fanControlRunning = IsFanControlRunning();
        long now = Environment.TickCount64;
        if (!fanControlRunning && radeon is not null && _radeonControl is null && now >= _nextAdlxAttempt)
        {
            _nextAdlxAttempt = now + 30_000;
            _radeonControl = AdlxFanControl.TryOpen();
        }

        General.Update(ReadChannel(superIo, 1, cpuTemperature), fanControlRunning, now);
        Pump.Update(ReadChannel(superIo, 2, cpuTemperature), fanControlRunning, now);
        Radeon.Update(ReadChannel(radeon, 0, gpuTemperature, _radeonControl), fanControlRunning, now);
    }

    private static CoolingControl.Reading? ReadChannel(IHardware? hardware, int index,
        double temperature, AdlxFanControl? radeonControl = null)
    {
        if (hardware is null)
            return null;

        ISensor? duty = hardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Control && s.Index == index);
        ICoolingFan? control = hardware.HardwareType == HardwareType.GpuAmd
            ? radeonControl
            : duty?.Control is { } boardControl ? BoardControls.GetValue(boardControl, c => new BoardFan(c)) : null;
        float? rpm = hardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Fan && s.Index == index)?.Value;
        return new CoolingControl.Reading(control, duty?.Value, rpm, temperature);
    }

    private sealed class BoardFan(IControl control) : ICoolingFan
    {
        public float Minimum => control.MinSoftwareValue;
        public float Maximum => control.MaxSoftwareValue;
        public bool CanRetryAutomatic => control.ControlMode != ControlMode.Default;
        public void SetManual(int percent) => control.SetSoftware(percent);
        public void SetAutomatic() => control.SetDefault();
    }

    internal static bool RestoreAutomatic(IEnumerable<CoolingControl> channels)
    {
        bool restored = true;
        foreach (CoolingControl channel in channels)
            restored &= channel.RestoreAutomatic();
        return restored;
    }

    internal static void Close()
    {
        AdlxFanControl? radeon = _radeonControl;
        _radeonControl = null;
        radeon?.Dispose();
    }

    private static bool IsFanControlRunning()
    {
        foreach (string name in new[] { "FanControl", "FanControl.Service" })
        {
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(name);
            }
            catch (InvalidOperationException)
            {
                return true;
            }
            foreach (Process process in processes)
                process.Dispose();
            if (processes.Length != 0)
                return true;
        }
        return false;
    }

    // LHM applique l'ancienne consigne avant la nouvelle au premier passage en
    // manuel. Initialiser cette consigne à 100 % évite une impulsion à 0 %.
    // Aucun mode manuel n'est restauré depuis une session précédente.
    internal sealed class HardwareSettings : ISettings
    {
        public bool Contains(string name) => IsCoolingSpeed(name);

        public string GetValue(string name, string value) => IsCoolingSpeed(name) ? "100" : value;

        public void SetValue(string name, string value) { }

        public void Remove(string name) { }

        private static bool IsCoolingSpeed(string name) =>
            name.Contains("/control/", StringComparison.Ordinal) && name.EndsWith("/value", StringComparison.Ordinal);
    }
}

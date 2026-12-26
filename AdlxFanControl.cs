using System.Runtime.InteropServices;

namespace EcranLCD;

// ABI C documentée par AMD : ADLX.h, ISystem.h, IGPUTuning.h et IGPUManualFanTuning.h.
// Seule la courbe des ventilateurs est modifiée. Les autres réglages du GPU ne sont pas réinitialisés.
internal sealed class AdlxFanControl : ICoolingFan, IDisposable
{
    private readonly AdlxReference _fan;
    private readonly bool _supportsZeroRpm;
    private AdlxReference? _originalCurve;
    private bool _originalZeroRpm;
    private bool _disposed;

    private AdlxFanControl(AdlxReference fan)
    {
        _fan = fan;
        Check(fan.Function<GetRanges>(3)(fan.Pointer, out IntRange speeds, out _),
            "lecture de la plage de vitesses");
        if (speeds.Min < 0 || speeds.Max > 100 || speeds.Min > speeds.Max)
            throw new InvalidOperationException("ADLX a renvoyé une plage de vitesses inattendue.");
        Minimum = speeds.Min;
        Maximum = speeds.Max;
        Check(fan.Function<GetFlag>(8)(fan.Pointer, out byte supported), "détection du mode zéro tour");
        _supportsZeroRpm = supported != 0;
    }

    public float Minimum { get; }
    public float Maximum { get; }
    public bool CanRetryAutomatic => true;

    internal static AdlxFanControl? TryOpen()
    {
        bool initialized = false;
        AdlxReference? fan = null;
        try
        {
            Check(ADLXQueryFullVersion(out ulong version), "lecture de la version");
            Check(ADLXInitialize(version, out IntPtr system), "initialisation");
            initialized = true;
            using AdlxReference cards = GetOwnedInterface(system, 1, "liste des cartes");
            using AdlxReference tuning = GetOwnedInterface(system, 8, "service de réglage GPU");

            uint count = cards.Function<ListSize>(3)(cards.Pointer);
            for (uint index = 0; index < count; index++)
            {
                using AdlxReference card = GetListItem(cards, index);
                Check(card.Function<GetPointer>(7)(card.Pointer, out IntPtr name), "nom de la carte");
                if (Marshal.PtrToStringAnsi(name) != CoolingHardware.RadeonName)
                    continue;

                if (fan is not null)
                    throw new InvalidOperationException("Plusieurs Radeon RX 9060 XT sont présentes.");

                Check(tuning.Function<GetAssociatedFlag>(10)(tuning.Pointer, card.Pointer, out byte supported),
                    "détection du réglage manuel Radeon");
                if (supported == 0)
                    continue;

                Check(tuning.Function<GetAssociatedPointer>(16)(tuning.Pointer, card.Pointer, out IntPtr basic),
                    "contrôleur de ventilation Radeon");
                using var basicInterface = new AdlxReference(basic);
                Check(basicInterface.Function<QueryInterface>(2)(basic, "IADLXManualFanTuning", out IntPtr typed),
                    "interface de ventilation Radeon");
                fan = new AdlxReference(typed);
            }

            if (fan is null)
                return null;

            var controller = new AdlxFanControl(fan);
            controller.ValidateManualSpeed((int)Math.Clamp(50, controller.Minimum, controller.Maximum));
            fan = null; // le contrôleur conserve la référence et la session ADLX
            initialized = false;
            return controller;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException
            or BadImageFormatException or InvalidOperationException)
        {
            ReportProblem(ex.Message);
            return null;
        }
        finally
        {
            fan?.Dispose();
            if (initialized)
                Terminate();
        }
    }

    // Construit et valide la courbe sans l'appliquer. ADLX attend une liste
    // distincte, afin de garder intacte la courbe à restaurer.
    private AdlxReference BuildFixedCurve(AdlxReference original, int percent)
    {
        AdlxReference curve = GetOwnedInterface(_fan.Pointer, 5, "nouvelle courbe Radeon");
        try
        {
            uint count = original.Function<ListSize>(3)(original.Pointer);
            if (count == 0 || count != curve.Function<ListSize>(3)(curve.Pointer))
                throw new InvalidOperationException("Nombre de points de courbe Radeon inattendu.");

            for (uint index = 0; index < count; index++)
            {
                using AdlxReference oldPoint = GetListItem(original, index);
                using AdlxReference newPoint = GetListItem(curve, index);
                Check(oldPoint.Function<GetInt>(5)(oldPoint.Pointer, out int temperature), "température du point");
                Check(newPoint.Function<SetInt>(6)(newPoint.Pointer, temperature), "copie de la température");
                Check(newPoint.Function<SetInt>(4)(newPoint.Pointer, percent), "consigne du point");
            }

            ValidateCurve(curve);
            return curve;
        }
        catch
        {
            curve.Dispose();
            throw;
        }
    }

    private void ValidateManualSpeed(int percent)
    {
        using AdlxReference current = GetOwnedInterface(_fan.Pointer, 4, "courbe Radeon actuelle");
        ValidateCurve(current);
        using AdlxReference candidate = BuildFixedCurve(current, percent);
    }

    public void SetManual(int percent)
    {
        if (_originalCurve is null)
        {
            using AdlxReference current = GetOwnedInterface(_fan.Pointer, 4, "courbe Radeon actuelle");
            ValidateCurve(current);
            using AdlxReference candidate = BuildFixedCurve(current, percent);
            bool zero = ReadZeroRpm();
            current.Function<ReferenceCount>(0)(current.Pointer);
            _originalCurve = new AdlxReference(current.Pointer);
            _originalZeroRpm = zero;
            ApplyCurve(candidate);
            if (zero)
                SetZeroRpm(false);
            return;
        }

        using AdlxReference curve = BuildFixedCurve(_originalCurve, percent);
        ApplyCurve(curve);
    }

    public void SetAutomatic()
    {
        if (_originalCurve is not { } original)
            return;

        ApplyCurve(original);
        if (_supportsZeroRpm)
            SetZeroRpm(_originalZeroRpm);
        original.Dispose();
        _originalCurve = null;
    }

    private void ValidateCurve(AdlxReference curve) =>
        Check(_fan.Function<CheckCurve>(6)(_fan.Pointer, curve.Pointer, out _), "validation de la courbe");

    private void ApplyCurve(AdlxReference curve) =>
        Check(_fan.Function<SetPointer>(7)(_fan.Pointer, curve.Pointer), "application de la courbe");

    private bool ReadZeroRpm()
    {
        if (!_supportsZeroRpm)
            return false;
        Check(_fan.Function<GetFlag>(9)(_fan.Pointer, out byte enabled), "lecture du mode zéro tour");
        return enabled != 0;
    }

    private void SetZeroRpm(bool enabled) =>
        Check(_fan.Function<SetFlag>(10)(_fan.Pointer, enabled ? (byte)1 : (byte)0), "réglage du mode zéro tour");

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        try
        {
            SetAutomatic();
        }
        finally
        {
            _originalCurve?.Dispose();
            _fan.Dispose();
            Terminate();
        }
    }

    private static AdlxReference GetOwnedInterface(IntPtr source, int index, string operation)
    {
        Check(Function<GetPointer>(source, index)(source, out IntPtr value), operation);
        return new AdlxReference(value);
    }

    private static AdlxReference GetListItem(AdlxReference list, uint index)
    {
        Check(list.Function<GetItem>(11)(list.Pointer, index, out IntPtr value), "lecture d’un élément");
        return new AdlxReference(value);
    }

    private static void ReportProblem(string message) => Program.WriteLog("Refroidissement Radeon : " + message);

    private static void Terminate()
    {
        int result = ADLXTerminate();
        if (result != 0)
            ReportProblem($"Fermeture de la session ADLX, code {result}.");
    }

    private static void Check(int result, string operation)
    {
        if (result is not (0 or 1 or 2))
            throw new InvalidOperationException($"ADLX : {operation}, code {result}.");
    }

    private static T Function<T>(IntPtr instance, int index) where T : Delegate
    {
        if (instance == IntPtr.Zero)
            throw new InvalidOperationException("ADLX a renvoyé une interface vide.");
        return Marshal.GetDelegateForFunctionPointer<T>(
            Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), index * IntPtr.Size));
    }

    private sealed class AdlxReference : IDisposable
    {
        internal AdlxReference(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
                throw new InvalidOperationException("ADLX a renvoyé une interface vide.");
            Pointer = pointer;
        }

        internal IntPtr Pointer { get; private set; }

        internal T Function<T>(int index) where T : Delegate => AdlxFanControl.Function<T>(Pointer, index);

        public void Dispose()
        {
            if (Pointer == IntPtr.Zero)
                return;
            Function<ReferenceCount>(1)(Pointer);
            Pointer = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IntRange
    {
        public int Min;
        public int Max;
        public int Step;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReferenceCount(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int QueryInterface(IntPtr self, [MarshalAs(UnmanagedType.LPWStr)] string name, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetPointer(IntPtr self, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetPointer(IntPtr self, IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetAssociatedPointer(IntPtr self, IntPtr card, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetAssociatedFlag(IntPtr self, IntPtr card, out byte value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint ListSize(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetItem(IntPtr self, uint index, out IntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetRanges(IntPtr self, out IntRange speed, out IntRange temperature);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CheckCurve(IntPtr self, IntPtr curve, out int firstInvalidPoint);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetInt(IntPtr self, out int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetInt(IntPtr self, int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetFlag(IntPtr self, out byte value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetFlag(IntPtr self, byte value);

    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ADLXQueryFullVersion(out ulong version);

    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ADLXInitialize(ulong version, out IntPtr system);

    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ADLXTerminate();
}

using System.ComponentModel;
using System.Runtime.InteropServices;

namespace EcranLCD;

internal static class PowerSchemes
{
    internal static readonly Guid Balanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    internal static readonly Guid HighPerformance = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    internal static readonly Guid PowerSaver = new("a1841308-3541-4fab-bc81-f71556f20b4a");

    internal static HashSet<Guid> ReadAvailable()
    {
        const uint accessScheme = 16;
        const uint noMoreItems = 259;
        var schemes = new HashSet<Guid>();
        for (uint index = 0; ; index++)
        {
            uint size = (uint)Marshal.SizeOf<Guid>();
            uint result = PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, accessScheme, index,
                out Guid scheme, ref size);
            if (result == noMoreItems)
                return schemes;
            if (result != 0)
                throw new Win32Exception((int)result);
            schemes.Add(scheme);
        }
    }

    internal static Guid ReadActive()
    {
        uint result = PowerGetActiveScheme(IntPtr.Zero, out IntPtr scheme);
        if (result != 0)
            throw new Win32Exception((int)result);
        try
        {
            return Marshal.PtrToStructure<Guid>(scheme);
        }
        finally
        {
            Marshal.FreeHGlobal(scheme);
        }
    }

    internal static void SetActive(Guid scheme)
    {
        uint result = PowerSetActiveScheme(IntPtr.Zero, in scheme);
        if (result != 0)
            throw new Win32Exception((int)result);
    }

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PowerEnumerate(IntPtr root, IntPtr scheme, IntPtr subgroup, uint access,
        uint index, out Guid buffer, ref uint size);

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PowerSetActiveScheme(IntPtr root, in Guid scheme);
}

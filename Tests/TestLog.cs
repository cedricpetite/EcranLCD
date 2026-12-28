using System.Runtime.CompilerServices;

namespace EcranLCD.Tests;

internal static class TestLog
{
    internal static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "journal");

    [ModuleInitializer]
    internal static void Redirect() => Program.LogDirectory = Folder;
}

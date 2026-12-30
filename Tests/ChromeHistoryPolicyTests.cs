using Microsoft.Win32;

namespace EcranLCD.Tests;

public class ChromeHistoryPolicyTests
{
    private const string PolicyPath = @"Software\Policies\Google\Chrome";
    private const string ExitPolicy = "ClearBrowsingDataOnExitList";

    [Fact]
    public void LaRegleEffaceSeulementLHistoriqueEtPeutEtreDesactivee()
    {
        WithTestRegistry((user, machine) =>
        {
            using RegistryKey policy = user.CreateSubKey(PolicyPath);
            policy.SetValue("BackgroundModeEnabled", 1, RegistryValueKind.DWord);
            Assert.True(ChromeHistoryPolicy.Read(user, machine).CanEnable);

            ChromeHistoryPolicy.SetEnabled(user, machine, true);
            Assert.True(ChromeHistoryPolicy.Read(user, machine).ConfiguredByEcranLcd);
            Assert.Equal("""["browsing_history"]""", policy.GetValue(ExitPolicy));
            Assert.Equal(1, policy.GetValue("BackgroundModeEnabled"));

            ChromeHistoryPolicy.SetEnabled(user, machine, false);
            Assert.Null(policy.GetValue(ExitPolicy));
            Assert.Equal(1, policy.GetValue("BackgroundModeEnabled"));
            Assert.True(ChromeHistoryPolicy.Read(user, machine).CanEnable);
        });
    }

    [Fact]
    public void LaRegleDeLOrganisationResteIntacte()
    {
        WithTestRegistry((user, machine) =>
        {
            using RegistryKey machinePolicy = machine.CreateSubKey(PolicyPath);
            machinePolicy.SetValue("AllowDeletingBrowserHistory", 0, RegistryValueKind.DWord);
            Assert.True(ChromeHistoryPolicy.Read(user, machine).DeletionBlocked);
            Assert.Throws<InvalidOperationException>(() => ChromeHistoryPolicy.SetEnabled(user, machine, true));

            machinePolicy.DeleteValue("AllowDeletingBrowserHistory");
            using RegistryKey list = machinePolicy.CreateSubKey(ExitPolicy);
            list.SetValue("1", "download_history");
            Assert.True(ChromeHistoryPolicy.Read(user, machine).ManagedElsewhere);
            Assert.Throws<InvalidOperationException>(() => ChromeHistoryPolicy.SetEnabled(user, machine, true));
            Assert.Equal("download_history", list.GetValue("1"));
            Assert.Null(user.OpenSubKey(PolicyPath));
        });
    }

    [Fact]
    public void LaDesactivationConserveUneRegleRemplaceeHorsEcranLcd()
    {
        WithTestRegistry((user, machine) =>
        {
            ChromeHistoryPolicy.SetEnabled(user, machine, true);
            using RegistryKey policy = user.OpenSubKey(PolicyPath, writable: true)!;
            policy.SetValue(ExitPolicy, """["cookies_and_other_site_data"]""");

            ChromeHistoryPolicy.SetEnabled(user, machine, false);
            Assert.True(ChromeHistoryPolicy.Read(user, machine).ManagedElsewhere);
            Assert.Equal("""["cookies_and_other_site_data"]""", policy.GetValue(ExitPolicy));
        });
    }

    private static void WithTestRegistry(Action<RegistryKey, RegistryKey> test)
    {
        string path = @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");
        try
        {
            using RegistryKey user = Registry.CurrentUser.CreateSubKey(path + @"\User");
            using RegistryKey machine = Registry.CurrentUser.CreateSubKey(path + @"\Machine");
            test(user, machine);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
        }
    }
}

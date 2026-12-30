using Microsoft.Win32;

namespace EcranLCD;

internal static class ChromeHistoryPolicy
{
    private const string PolicyPath = @"Software\Policies\Google\Chrome";
    private const string OwnershipPath = @"Software\EcranLCD.ChromeHistory";
    private const string ExitPolicy = "ClearBrowsingDataOnExitList";
    private const string AllowDeletion = "AllowDeletingBrowserHistory";
    private const string OwnershipValue = "OwnsExitPolicy";
    // Chromium accepte aussi les listes encodées en JSON dans une valeur REG_SZ.
    private const string HistoryOnly = """["browsing_history"]""";

    internal readonly record struct State(bool ConfiguredByEcranLcd, bool ManagedElsewhere, bool DeletionBlocked)
    {
        internal bool CanEnable => !ConfiguredByEcranLcd && !ManagedElsewhere && !DeletionBlocked;
    }

    internal static State Read() => Read(Registry.CurrentUser, Registry.LocalMachine);

    internal static State Read(RegistryKey user, RegistryKey machine)
    {
        using RegistryKey? userPolicy = user.OpenSubKey(PolicyPath);
        using RegistryKey? machinePolicy = machine.OpenSubKey(PolicyPath);
        using RegistryKey? ownership = user.OpenSubKey(OwnershipPath);
        bool owned = ownership?.GetValue(OwnershipValue) is 1 && HasOurValue(userPolicy);
        return new State(owned,
            HasExitPolicy(machinePolicy) || HasExitPolicy(userPolicy, includeValue: !owned),
            ForbidsDeletion(machinePolicy) || ForbidsDeletion(userPolicy));
    }

    internal static void SetEnabled(bool enabled) => SetEnabled(Registry.CurrentUser, Registry.LocalMachine, enabled);

    internal static void SetEnabled(RegistryKey user, RegistryKey machine, bool enabled)
    {
        State state = Read(user, machine);
        if (enabled)
        {
            if (!state.CanEnable)
                throw new InvalidOperationException("Une règle Chrome empêche de configurer cet effacement.");

            using RegistryKey policy = user.CreateSubKey(PolicyPath);
            if (HasExitPolicy(policy) || ForbidsDeletion(policy))
                throw new InvalidOperationException("Une règle Chrome a été ajoutée entre-temps.");

            using RegistryKey ownership = user.CreateSubKey(OwnershipPath);
            policy.SetValue(ExitPolicy, HistoryOnly, RegistryValueKind.String);
            try
            {
                ownership.SetValue(OwnershipValue, 1, RegistryValueKind.DWord);
            }
            catch
            {
                if (HasOurValue(policy))
                    policy.DeleteValue(ExitPolicy, throwOnMissingValue: false);
                throw;
            }
        }
        else if (state.ConfiguredByEcranLcd)
        {
            using RegistryKey? policy = user.OpenSubKey(PolicyPath, writable: true);
            if (HasOurValue(policy))
                policy!.DeleteValue(ExitPolicy, throwOnMissingValue: false);
            using RegistryKey? ownership = user.OpenSubKey(OwnershipPath, writable: true);
            ownership?.DeleteValue(OwnershipValue, throwOnMissingValue: false);
        }
    }

    private static bool HasOurValue(RegistryKey? key) =>
        key?.GetValue(ExitPolicy, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is HistoryOnly
        && key.GetValueKind(ExitPolicy) == RegistryValueKind.String;

    private static bool HasExitPolicy(RegistryKey? policy, bool includeValue = true)
    {
        if (policy is null)
            return false;
        using RegistryKey? list = policy.OpenSubKey(ExitPolicy);
        using RegistryKey? recommended = policy.OpenSubKey("Recommended");
        using RegistryKey? recommendedList = recommended?.OpenSubKey(ExitPolicy);
        return (includeValue && policy.GetValueNames().Contains(ExitPolicy, StringComparer.OrdinalIgnoreCase))
            || list is not null || recommendedList is not null
            || recommended?.GetValueNames().Contains(ExitPolicy, StringComparer.OrdinalIgnoreCase) == true;
    }

    private static bool ForbidsDeletion(RegistryKey? key) => key?.GetValue(AllowDeletion) is 0 or "0";
}

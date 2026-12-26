using System.Security.AccessControl;
using System.Security.Principal;

namespace EcranLCD.Tests;

// Arrêt borné des threads : un thread bloqué ne doit jamais figer la fermeture.
public class ArretBorneTests
{
    [Fact]
    public void JoinThread_RetourneFauxTantQueLeThreadTravaille()
    {
        using var release = new ManualResetEventSlim();
        var thread = new Thread(() => release.Wait()) { IsBackground = true };
        thread.Start();
        try
        {
            Assert.False(Program.JoinThread(thread, TimeSpan.FromMilliseconds(50)));
            release.Set();
            Assert.True(Program.JoinThread(thread, TimeSpan.FromSeconds(2)));
        }
        finally
        {
            release.Set();
            thread.Join(2000);
        }
    }

    [Fact]
    public void JoinThread_ConsidereUnThreadNonDemarreCommeTermine()
    {
        var thread = new Thread(() => { });
        Assert.True(Program.JoinThread(thread, TimeSpan.FromMilliseconds(50)));
    }
}

// Alarme de surchauffe : état protégé, mesures périmées refusées, délai continu.
[Collection("ThermalInfo")]
public class AlarmeSurchauffeTests
{
    private static void Reset()
    {
        ThermalInfo.ConfigureAlarm(true, ThermalInfo.DefaultCpuThreshold,
            ThermalInfo.DefaultGpuThreshold, ThermalInfo.DefaultSsdThreshold);
        ThermalInfo.InvalidateMeasurements();
    }

    [Fact]
    public void Alarme_DeclencheApresCinqSecondesPuisDisparaitApresInvalidation()
    {
        try
        {
            long now = Environment.TickCount64;
            ThermalInfo.ConfigureAlarm(true, 80, 85, 70);
            ThermalInfo.ApplyMeasurements(now, 90, 0, 0);
            Assert.Null(ThermalInfo.Overheat);

            ThermalInfo.ApplyMeasurements(now + 4999, 90, 0, 0);
            Assert.Null(ThermalInfo.Overheat);

            ThermalInfo.ApplyMeasurements(now + 5000, 90, 0, 0);
            Assert.Equal("CPU", ThermalInfo.Overheat?.Component);

            ThermalInfo.InvalidateMeasurements();
            Assert.Null(ThermalInfo.Overheat);
        }
        finally
        {
            Reset();
        }
    }

    [Fact]
    public void MesureTropAncienne_EstRefusee()
    {
        try
        {
            long now = Environment.TickCount64;
            ThermalInfo.ConfigureAlarm(true, 80, 85, 70);
            // L'épisode thermique a été déclenché, mais la dernière mesure date de plus de 5 s.
            ThermalInfo.ApplyMeasurements(now - 11_000, 90, 0, 0);
            ThermalInfo.ApplyMeasurements(now - 6_000, 90, 0, 0);
            Assert.Null(ThermalInfo.Overheat);
        }
        finally
        {
            Reset();
        }
    }

    [Fact]
    public void TrouDeMesure_RedemarreLeDelaiContinu()
    {
        try
        {
            long now = Environment.TickCount64;
            ThermalInfo.ConfigureAlarm(true, 80, 85, 70);
            ThermalInfo.ApplyMeasurements(now, 90, 0, 0);
            ThermalInfo.ApplyMeasurements(now + 6000, 90, 0, 0);
            Assert.Null(ThermalInfo.Overheat);

            ThermalInfo.ApplyMeasurements(now + 11_000, 90, 0, 0);
            Assert.Equal("CPU", ThermalInfo.Overheat?.Component);
        }
        finally
        {
            Reset();
        }
    }

    [Fact]
    public void Configuration_ReinitialiseLeDelaiEtAppliqueLeNouveauSeuil()
    {
        try
        {
            long now = Environment.TickCount64;
            ThermalInfo.ConfigureAlarm(true, 60, 60, 60);
            ThermalInfo.ApplyMeasurements(now, 61, 0, 0);
            ThermalInfo.ApplyMeasurements(now + 4000, 61, 0, 0);
            Assert.Null(ThermalInfo.Overheat);

            ThermalInfo.ConfigureAlarm(true, 90, 90, 90);
            ThermalInfo.ApplyMeasurements(now + 5000, 61, 0, 0);
            Assert.Null(ThermalInfo.Overheat);
            ThermalInfo.ApplyMeasurements(now + 10_000, 95, 0, 0);
            ThermalInfo.ApplyMeasurements(now + 15_000, 95, 0, 0);
            Assert.Equal(90, ThermalInfo.Overheat?.Threshold);
        }
        finally
        {
            Reset();
        }
    }
}

// Contrôle ACL avant élévation : seuls les principaux de confiance peuvent écrire.
public class InstallationSecurityTests
{
    private static readonly SecurityIdentifier System =
        new(WellKnownSidType.LocalSystemSid, null);
    private static readonly SecurityIdentifier Administrators =
        new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static readonly SecurityIdentifier Users =
        new(WellKnownSidType.BuiltinUsersSid, null);
    private const string CurrentUserSid = "S-1-5-21-1111111111-2222222222-3333333333-1001";

    [Fact]
    public void DossierFiable_EtDroitsLectureSeuls_Acceptes()
    {
        var security = new DirectorySecurity();
        security.SetOwner(System);
        security.AddAccessRule(new FileSystemAccessRule(Administrators,
            FileSystemRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(Users,
            FileSystemRights.ReadAndExecute, AccessControlType.Allow));

        Assert.Null(Record.Exception(() => InstallationSecurity.EnsureSecurityTrusted(
            security, "Dossier", @"C:\App", CurrentUserSid, true)));
    }

    [Fact]
    public void DossierEcrivableParUtilisateurs_Refuse()
    {
        var security = new DirectorySecurity();
        security.SetOwner(System);
        security.AddAccessRule(new FileSystemAccessRule(Users,
            FileSystemRights.WriteData, AccessControlType.Allow));

        var error = Assert.Throws<InvalidOperationException>(() =>
            InstallationSecurity.EnsureSecurityTrusted(security, "Dossier", @"C:\App",
                CurrentUserSid, true));
        Assert.Contains(Users.Value, error.Message);
    }

    [Fact]
    public void SuppressionEtSuppressionDeSousDossiers_Refusees()
    {
        var security = new DirectorySecurity();
        security.SetOwner(System);
        security.AddAccessRule(new FileSystemAccessRule(Users,
            FileSystemRights.DeleteSubdirectoriesAndFiles, AccessControlType.Allow));

        Assert.Throws<InvalidOperationException>(() =>
            InstallationSecurity.EnsureSecurityTrusted(security, "Dossier", @"C:\App",
                CurrentUserSid, true));
    }

    [Fact]
    public void RegleDeny_NAccordePasDeDroit()
    {
        var security = new DirectorySecurity();
        security.SetOwner(System);
        security.AddAccessRule(new FileSystemAccessRule(Users,
            FileSystemRights.FullControl, AccessControlType.Deny));

        Assert.Null(Record.Exception(() => InstallationSecurity.EnsureSecurityTrusted(
            security, "Dossier", @"C:\App", CurrentUserSid, true)));
    }

    [Fact]
    public void ProprietaireNonFiable_Refuse()
    {
        var security = new DirectorySecurity();
        security.SetOwner(Users);
        security.AddAccessRule(new FileSystemAccessRule(Administrators,
            FileSystemRights.FullControl, AccessControlType.Allow));

        Assert.Throws<InvalidOperationException>(() =>
            InstallationSecurity.EnsureSecurityTrusted(security, "Dossier", @"C:\App",
                CurrentUserSid, true));
    }

    [Fact]
    public void CompteCourant_AccepteSeulementSilEstAdministrateur()
    {
        var current = new SecurityIdentifier(CurrentUserSid);
        var security = new DirectorySecurity();
        security.SetOwner(current);
        security.AddAccessRule(new FileSystemAccessRule(current,
            FileSystemRights.Modify, AccessControlType.Allow));

        Assert.Null(Record.Exception(() => InstallationSecurity.EnsureSecurityTrusted(
            security, "Dossier", @"C:\App", CurrentUserSid, true)));
        Assert.Throws<InvalidOperationException>(() =>
            InstallationSecurity.EnsureSecurityTrusted(security, "Dossier", @"C:\App",
                CurrentUserSid, false));
    }

    [Fact]
    public void Parent_CreationDUnEnfantSeule_Acceptee()
    {
        var security = new DirectorySecurity();
        security.SetOwner(System);
        security.AddAccessRule(new FileSystemAccessRule(Users,
            FileSystemRights.CreateDirectories, AccessControlType.Allow));

        Assert.Null(Record.Exception(() => InstallationSecurity.EnsureSecurityTrusted(
            security, "Parent", @"C:\", CurrentUserSid, true, parent: true)));
        Assert.Throws<InvalidOperationException>(() =>
            InstallationSecurity.EnsureSecurityTrusted(security, "Dossier", @"C:\App",
                CurrentUserSid, true));
    }

    [Fact]
    public void Parent_SuppressionDeLenfant_Refusee()
    {
        var security = new DirectorySecurity();
        security.SetOwner(System);
        security.AddAccessRule(new FileSystemAccessRule(Users,
            FileSystemRights.DeleteSubdirectoriesAndFiles, AccessControlType.Allow));

        Assert.Throws<InvalidOperationException>(() =>
            InstallationSecurity.EnsureSecurityTrusted(security, "Parent", @"C:\",
                CurrentUserSid, true, parent: true));
    }

    [Fact]
    public void Parent_RegleReserveeAuxEnfants_Ignoree()
    {
        var security = new DirectorySecurity();
        security.SetOwner(System);
        security.AddAccessRule(new FileSystemAccessRule(Users, FileSystemRights.Modify,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
            PropagationFlags.InheritOnly, AccessControlType.Allow));

        Assert.Null(Record.Exception(() => InstallationSecurity.EnsureSecurityTrusted(
            security, "Parent", @"C:\", CurrentUserSid, true, parent: true)));
    }
}

public sealed class FauxReglePareFeu
{
    public string Name { get; set; } = FirewallBlock.InboundName;
    public bool Enabled { get; set; } = true;
    public int Direction { get; set; } = 1;
    public int Action { get; set; }
    public int Protocol { get; set; } = 256;
    public int Profiles { get; set; } = 0x7FFFFFFF;
    public string Grouping { get; set; } = FirewallBlock.Group;
    public string LocalPorts { get; set; } = "";
    public string RemotePorts { get; set; } = "";
    public string LocalAddresses { get; set; } = "*";
    public string RemoteAddresses { get; set; } = "*";
    public string IcmpTypesAndCodes { get; set; } = "";
    public string InterfaceTypes { get; set; } = "All";
    public bool EdgeTraversal { get; set; }
    public string ServiceName { get; set; } = "";
}

public sealed class FauxProfilsPareFeu
{
    private readonly Dictionary<int, bool> _enabled = new();
    public bool this[int profile] => _enabled.TryGetValue(profile, out bool enabled) && enabled;
    public void Set(int profile, bool enabled) => _enabled[profile] = enabled;
}

public sealed class FauxPolitiquePareFeu
{
    public FauxProfilsPareFeu FirewallEnabled { get; } = new();
}

// Pare-feu : une règle n'est valide que si toutes ses propriétés effectives bloquent.
public class FirewallBlockTests
{
    [Fact]
    public void RegleComplete_Acceptee()
    {
        Assert.True(FirewallBlock.RuleMatches(new FauxReglePareFeu(),
            FirewallBlock.InboundName, 1));
    }

    [Fact]
    public void RegleModifiee_Refusee()
    {
        var alterations = new (Action<FauxReglePareFeu> Modifier, string Nom, int Direction)[]
        {
            (r => r.Name = "Autre", FirewallBlock.InboundName, 1),
            (r => r.Enabled = false, FirewallBlock.InboundName, 1),
            (r => r.Direction = 2, FirewallBlock.InboundName, 1),
            (r => r.Action = 1, FirewallBlock.InboundName, 1),
            (r => r.Protocol = 6, FirewallBlock.InboundName, 1),
            (r => r.Profiles = 0x7FFFFFFE, FirewallBlock.InboundName, 1),
            (r => r.Grouping = "Autre", FirewallBlock.InboundName, 1),
            (r => r.LocalPorts = "80", FirewallBlock.InboundName, 1),
            (r => r.RemotePorts = "443", FirewallBlock.InboundName, 1),
            (r => r.LocalAddresses = "192.0.2.1", FirewallBlock.InboundName, 1),
            (r => r.RemoteAddresses = "192.0.2.2", FirewallBlock.InboundName, 1),
            (r => r.IcmpTypesAndCodes = "8", FirewallBlock.InboundName, 1),
            (r => r.InterfaceTypes = "LAN", FirewallBlock.InboundName, 1),
            (r => r.EdgeTraversal = true, FirewallBlock.InboundName, 1),
            (r => r.ServiceName = "UnService", FirewallBlock.InboundName, 1),
        };

        foreach (var alteration in alterations)
        {
            var rule = new FauxReglePareFeu();
            alteration.Modifier(rule);
            Assert.False(FirewallBlock.RuleMatches(rule, alteration.Nom, alteration.Direction));
        }
    }

    [Fact]
    public void PareFeuDesactiveSurUnProfilActif_EstRefuse()
    {
        var policy = new FauxPolitiquePareFeu();
        policy.FirewallEnabled.Set(1, true);
        policy.FirewallEnabled.Set(2, false);
        policy.FirewallEnabled.Set(4, true);

        Assert.False(FirewallBlock.IsFirewallEnabled(policy, 2));
        Assert.True(FirewallBlock.IsFirewallEnabled(policy, 1 | 4));
        Assert.False(FirewallBlock.IsFirewallEnabled(policy, 1 | 2 | 4));

        policy.FirewallEnabled.Set(2, true);
        Assert.True(FirewallBlock.IsFirewallEnabled(policy, 1 | 2 | 4));
    }

    [Fact]
    public void InstallId_EstStableEtDistingueLesChemins()
    {
        string path = Path.Combine(Path.GetTempPath(), "EcranLCD", "EcranLCD.exe");
        string id = FirewallBlock.GetInstallId(path);

        Assert.Equal(16, id.Length);
        Assert.Equal(id, FirewallBlock.GetInstallId(path.ToUpperInvariant()));
        Assert.NotEqual(id, FirewallBlock.GetInstallId(path + ".other"));
        Assert.Equal(FirewallBlock.GetRuleName(path, 1), FirewallBlock.GetRuleName(path, 1));
        Assert.NotEqual(FirewallBlock.GetRuleName(path, 1), FirewallBlock.GetRuleName(path + ".other", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FirewallBlock.GetRuleName(path, 0));
    }
}

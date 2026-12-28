using System.Text.Json;
using Microsoft.Win32;

namespace EcranLCD;

internal static partial class Program
{
    internal const string BackupFileName = "EcranLCD.sauvegarde.json";
    private const int BackupVersion = 1;
    private static readonly JsonSerializerOptions BackupJson = new() { WriteIndented = true };

    private sealed record BackupFile(int Version, string ActiveProfile, bool? StartupEnabled,
        string ApplicationDirectory, Dictionary<string, BackupKey> Profiles);

    private sealed record BackupKey(Dictionary<string, BackupValue> Values, Dictionary<string, BackupKey> SubKeys);

    private sealed record BackupValue(RegistryValueKind Kind, JsonElement Value);

    internal static void ExportProfileBackup(string file, string? root = null, string? directory = null)
    {
        using RegistryKey? active = Registry.CurrentUser.OpenSubKey(ResolveSettingsPath(root));
        using RegistryKey? profiles = active?.OpenSubKey(ProfilesKeyName);
        string activeName = LoadProfileName(root);
        var saved = new Dictionary<string, BackupKey>(StringComparer.OrdinalIgnoreCase);
        if (profiles is not null)
        {
            foreach (string name in profiles.GetSubKeyNames())
            {
                if (IsDefaultProfile(name) || string.Equals(name, activeName, StringComparison.OrdinalIgnoreCase))
                    continue;
                using RegistryKey? profile = profiles.OpenSubKey(name);
                if (profile is not null)
                    saved.Add(name, EncodeBackupKey(ReadProfileSnapshot(profile, root: true)));
            }
        }

        if (active is not null && !IsDefaultProfile(activeName))
            saved.Add(activeName, EncodeBackupKey(ReadProfileSnapshot(active, root: true)));

        bool startup = LoadStartupEnabled(root) ?? (root is null && IsStartupInstalled());
        var backup = new BackupFile(BackupVersion, activeName, startup, directory ?? AppContext.BaseDirectory, saved);
        string destination = Path.GetFullPath(file);
        string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                JsonSerializer.Serialize(stream, backup, BackupJson);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    internal static void ImportProfileBackup(string file, string? root = null, string? directory = null)
    {
        BackupFile? backup;
        using (FileStream stream = File.OpenRead(file))
            backup = JsonSerializer.Deserialize<BackupFile>(stream);
        if (backup is not { Version: BackupVersion, StartupEnabled: bool startup, Profiles: not null }
            || string.IsNullOrWhiteSpace(backup.ActiveProfile) || string.IsNullOrWhiteSpace(backup.ApplicationDirectory)
            || !Path.IsPathFullyQualified(backup.ApplicationDirectory))
            throw new InvalidDataException("Format ou version de sauvegarde EcranLCD non reconnu.");

        string source = Path.GetFullPath(backup.ApplicationDirectory);
        string destination = directory ?? AppContext.BaseDirectory;
        var imported = new Dictionary<string, ProfileSnapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, key) in backup.Profiles)
        {
            if (ValidateProfileName(name) is not null || name != name.Trim() || name.Contains('\0'))
                throw new InvalidDataException("Nom de profil invalide dans la sauvegarde.");
            ProfileSnapshot profile = DecodeBackupKey(key, profileRoot: true);
            RelocateBackupImages(profile, source, destination);
            if (!imported.TryAdd(name, profile))
                throw new InvalidDataException("La sauvegarde contient plusieurs profils de même nom.");
        }

        ProfileSnapshot selected;
        string selectedName = backup.ActiveProfile;
        if (IsDefaultProfile(selectedName))
        {
            selected = DefaultProfileSettings();
            selectedName = DefaultProfileName;
        }
        else if (!imported.TryGetValue(selectedName, out selected!))
        {
            throw new InvalidDataException("Le profil actif manque dans la sauvegarde.");
        }

        using RegistryKey active = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
        ProfileSnapshot localProfiles;
        using (RegistryKey? profiles = active.OpenSubKey(ProfilesKeyName))
            localProfiles = profiles is null ? new() : ReadProfileSnapshot(profiles, root: false, filterSettings: false);
        string current = LoadProfileName(root);
        if (!IsDefaultProfile(current) && !imported.ContainsKey(current))
            localProfiles.SubKeys[current] = ReadProfileSnapshot(active, root: true);
        foreach (var (name, profile) in imported)
            localProfiles.SubKeys[name] = profile;

        var values = new Dictionary<string, (object, RegistryValueKind)>(selected.Values, StringComparer.OrdinalIgnoreCase)
        {
            ["ProfileName"] = (selectedName, RegistryValueKind.String),
            ["StartupEnabled"] = (startup ? 1 : 0, RegistryValueKind.DWord),
        };
        var subKeys = new Dictionary<string, ProfileSnapshot>(selected.SubKeys, StringComparer.OrdinalIgnoreCase);
        if (localProfiles.SubKeys.Count > 0 || localProfiles.Values.Count > 0)
            subKeys.Add(ProfilesKeyName, localProfiles);

        ReplaceActiveProfileValues(active, values, replaceSubKeys: () => ReplaceProfileSubKeys(active,
            subKeys, name => name.Equals("Stats", StringComparison.OrdinalIgnoreCase)));
    }

    private static BackupKey EncodeBackupKey(ProfileSnapshot snapshot) => new(
        snapshot.Values.ToDictionary(entry => entry.Key,
            entry => new BackupValue(entry.Value.Kind, JsonSerializer.SerializeToElement(entry.Value.Value))),
        snapshot.SubKeys.ToDictionary(entry => entry.Key, entry => EncodeBackupKey(entry.Value)));

    private static ProfileSnapshot DecodeBackupKey(BackupKey? key, bool profileRoot = false, bool taskbar = false)
    {
        if (key is not { Values: not null, SubKeys: not null })
            throw new InvalidDataException("Réglages de profil manquants dans la sauvegarde.");

        var snapshot = new ProfileSnapshot();
        foreach (var (name, entry) in key.Values)
        {
            if (name.Contains('\0') || name.Length > 16383 || entry is null
                || name.Equals("ProfileName", StringComparison.OrdinalIgnoreCase)
                || (profileRoot && name.Equals("StartupEnabled", StringComparison.OrdinalIgnoreCase))
                || (taskbar && name.Equals("DailyTraffic", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Valeur de profil invalide dans la sauvegarde.");

            JsonElement value = entry.Value;
            object? decoded = entry.Kind switch
            {
                RegistryValueKind.String or RegistryValueKind.ExpandString when value.ValueKind == JsonValueKind.String =>
                    value.GetString(),
                RegistryValueKind.DWord when value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int dword) =>
                    dword,
                RegistryValueKind.QWord when value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long qword) =>
                    qword,
                RegistryValueKind.Binary or RegistryValueKind.None
                    when value.ValueKind == JsonValueKind.String && value.TryGetBytesFromBase64(out byte[]? bytes) => bytes,
                RegistryValueKind.MultiString when value.ValueKind == JsonValueKind.Array
                    && value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String) =>
                    value.EnumerateArray().Select(item => item.GetString()!).ToArray(),
                _ => null,
            };
            if (decoded is null || !snapshot.Values.TryAdd(name, (decoded, entry.Kind)))
                throw new InvalidDataException("Type ou nom de valeur invalide dans la sauvegarde.");
        }

        foreach (var (name, child) in key.SubKeys)
        {
            if (name.Length is 0 or > 255 || name.Contains('\\') || name.Contains('\0')
                || (profileRoot && IsSharedSubKey(name)))
                throw new InvalidDataException("Sous-clé de profil invalide dans la sauvegarde.");
            bool isTaskbar = profileRoot && name.Equals("TaskbarMonitor", StringComparison.OrdinalIgnoreCase);
            if (!snapshot.SubKeys.TryAdd(name, DecodeBackupKey(child, taskbar: isTaskbar)))
                throw new InvalidDataException("Sous-clé de profil dupliquée dans la sauvegarde.");
        }
        return snapshot;
    }

    private static void RelocateBackupImages(ProfileSnapshot profile, string source, string destination)
    {
        if (string.Equals(Path.TrimEndingDirectorySeparator(source), Path.TrimEndingDirectorySeparator(destination),
                StringComparison.OrdinalIgnoreCase))
            return;

        string? image = RelocateValue("ImagePath");
        string? folder = RelocateValue("SlideshowFolder");
        RelocateValue("CropPath");
        if (!profile.Values.Keys.Any(name => name.StartsWith("Crop_", StringComparison.OrdinalIgnoreCase)))
            return;

        // Les cadrages utilisent une clé calculée à partir du chemin de chaque image.
        // Retrouver les anciens chemins pour les images copiées à côté de l'exécutable.
        RelocateCrop(Path.Combine(destination, DefaultImageFileName));
        RelocateCrop(Path.Combine(destination, LegacyImageFileName));
        foreach (string file in ListSlideshowImages(folder ?? Path.Combine(destination, "Diaporama")))
            RelocateCrop(file);
        if (image is not null)
            RelocateCrop(image);

        string? RelocateValue(string name)
        {
            if (!profile.Values.TryGetValue(name, out var value) || value.Value is not string path
                || !Path.IsPathFullyQualified(path))
                return null;
            string relative = Path.GetRelativePath(source, path);
            if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(@"..\", StringComparison.Ordinal))
                return null;
            string relocated = Path.GetFullPath(relative, destination);
            profile.Values[name] = (relocated, value.Kind);
            return relocated;
        }

        void RelocateCrop(string file)
        {
            string oldPath = Path.GetFullPath(Path.GetRelativePath(destination, file), source);
            string oldKey = CropValueName(CropIdentity(oldPath));
            if (profile.Values.Remove(oldKey, out var crop))
                profile.Values[CropValueName(CropIdentity(file))] = crop;
        }
    }
}

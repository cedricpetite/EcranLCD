using System.Globalization;
using Microsoft.Win32;

namespace EcranLCD;

internal readonly record struct ColorFavorite(string Name, int Rgb)
{
    internal string Hex => $"#{Rgb:X6}";
    internal Color Color => Color.FromArgb(unchecked((int)0xFF000000) | Rgb);

    internal static ColorFavorite Create(string name, int rgb)
    {
        int packed = rgb & 0xFFFFFF;
        string title = name.Trim();
        return new ColorFavorite(title.Length == 0 ? $"#{packed:X6}" : title, packed);
    }

    public override string ToString() => Name == Hex ? Hex : $"{Name}  {Hex}";
}

internal static class ColorFavorites
{
    private const string ValueName = "ColorFavorites";

    internal static IReadOnlyList<ColorFavorite> Load(string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(root ?? Program.SettingsKeyPath);
        if (key?.GetValue(ValueName) is not string[] entries)
            return [];

        var favorites = new List<ColorFavorite>();
        var seen = new HashSet<int>();
        foreach (string entry in entries)
        {
            if (entry.Length < 7 || entry[6] != '|'
                || !int.TryParse(entry.AsSpan(0, 6), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int color)
                || !seen.Add(color))
                continue;

            favorites.Add(ColorFavorite.Create(entry[7..], color));
        }
        return favorites;
    }

    internal static void Save(IReadOnlyList<ColorFavorite> favorites, string? root = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(root ?? Program.SettingsKeyPath);
        if (favorites.Count == 0)
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        else
            key.SetValue(ValueName, favorites.Select(color =>
                $"{color.Rgb:X6}|{color.Name}").ToArray(), RegistryValueKind.MultiString);
    }
}

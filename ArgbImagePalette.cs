using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

namespace EcranLCD;

internal static class ArgbImagePalette
{
    private const int PaletteSize = 8;
    private const int SampleSize = 160;
    private const int ColorRadiusSquared = 42 * 42;

    internal static IReadOnlyList<int> Read(string path)
    {
        using Image image = Image.FromFile(path);
        return Extract(image);
    }

    internal static IReadOnlyList<int> Extract(Image image)
    {
        double scale = Math.Min(1, (double)SampleSize / Math.Max(image.Width, image.Height));
        int width = Math.Max(1, (int)Math.Round(image.Width * scale));
        int height = Math.Max(1, (int)Math.Round(image.Height * scale));
        using var sample = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(sample))
        {
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            graphics.DrawImage(image, new Rectangle(0, 0, width, height),
                0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
        }

        // Regroupe des couleurs voisines. Un pixel transparent ne compte pas ;
        // un pixel semi-transparent pèse moins qu'un pixel opaque.
        var bins = new ColorPopulation[512];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = sample.GetPixel(x, y);
                int index = (pixel.R >> 5) * 64 + (pixel.G >> 5) * 8 + (pixel.B >> 5);
                bins[index].Add(pixel);
            }
        }

        var remaining = bins.Where(bin => bin.Weight > 0).Select(bin => (bin.Mean, Population: bin)).ToList();
        if (remaining.Count == 0)
            throw new InvalidDataException("Cette image ne contient aucune couleur visible.");

        var palette = new List<int>(PaletteSize);
        while (palette.Count < PaletteSize && remaining.Count > 0)
        {
            // Choisit le groupe le plus représenté, pas simplement la case la plus remplie.
            Color center = remaining.MaxBy(candidate => remaining
                .Where(bin => AreNeighbors(bin.Mean, candidate.Mean)).Sum(bin => bin.Population.Weight)).Mean;
            ColorPopulation dominant = default;
            foreach (var bin in remaining)
            {
                if (AreNeighbors(bin.Mean, center))
                    dominant.Add(bin.Population);
            }

            int packed = dominant.Mean.ToArgb() & 0xFFFFFF;
            if (!palette.Contains(packed))
                palette.Add(packed);
            remaining.RemoveAll(bin => AreNeighbors(bin.Mean, center));
        }

        return palette;
    }

    internal static Dictionary<string, int> AssignToZones(IReadOnlyList<int> palette, Random random)
    {
        if (palette.Count == 0)
            throw new ArgumentException("La palette ne contient aucune couleur.", nameof(palette));

        int[] shuffled = palette.Take(PaletteSize).ToArray();
        var colors = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (ArgbZone zone in ArgbZone.UiCatalog)
        {
            int index = colors.Count % shuffled.Length;
            if (index == 0)
                random.Shuffle(shuffled.AsSpan());
            colors.Add(zone.Id, shuffled[index]);
        }
        return colors;
    }

    // Réattribue la palette en évitant de laisser une couleur sur sa zone actuelle
    // lorsque plusieurs couleurs permettent de le faire.
    internal static Dictionary<string, int> ShuffleZones(
        IReadOnlyList<int> palette,
        IReadOnlyDictionary<string, int> current,
        Random random)
    {
        if (palette.Count == 0)
            throw new ArgumentException("La palette ne contient aucune couleur.", nameof(palette));
        if (palette.Distinct().Count() <= 1)
            return AssignToZones(palette, random);

        Dictionary<string, int>? fallback = null;
        for (int attempt = 0; attempt < 256; attempt++)
        {
            Dictionary<string, int> candidate = AssignToZones(palette, random);
            bool changed = false;
            bool allChanged = true;
            foreach ((string zoneId, int color) in candidate)
            {
                if (current.TryGetValue(zoneId, out int previous) && previous == color)
                    allChanged = false;
                else
                    changed = true;
            }
            if (!changed)
                continue;
            fallback ??= candidate;
            if (allChanged)
                return candidate;
        }
        return fallback ?? AssignToZones(palette, random);
    }

    // Sérialise la palette de référence du profil : « FF0000;00FF00;... ».
    internal static string FormatPalette(IEnumerable<int> palette)
    {
        var unique = new List<int>(PaletteSize);
        foreach (int value in palette)
        {
            int packed = value & 0xFFFFFF;
            if (!unique.Contains(packed))
                unique.Add(packed);
            if (unique.Count == PaletteSize)
                break;
        }
        return string.Join(";", unique.Select(color =>
            color.ToString("X6", CultureInfo.InvariantCulture)));
    }

    internal static IReadOnlyList<int> ParsePalette(string? text)
    {
        var palette = new List<int>(PaletteSize);
        if (string.IsNullOrWhiteSpace(text))
            return palette;
        foreach (string part in text.Split(';',
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.Length != 6
                || !int.TryParse(part, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int packed))
                continue;
            packed &= 0xFFFFFF;
            if (!palette.Contains(packed))
                palette.Add(packed);
            if (palette.Count == PaletteSize)
                break;
        }
        return palette;
    }

    private static bool AreNeighbors(Color a, Color b)
    {
        int red = a.R - b.R;
        int green = a.G - b.G;
        int blue = a.B - b.B;
        return red * red + green * green + blue * blue <= ColorRadiusSquared;
    }

    private struct ColorPopulation
    {
        internal int Weight;
        private int _red;
        private int _green;
        private int _blue;

        internal readonly Color Mean => Color.FromArgb(_red / Weight, _green / Weight, _blue / Weight);

        internal void Add(Color pixel)
        {
            Weight += pixel.A;
            _red += pixel.R * pixel.A;
            _green += pixel.G * pixel.A;
            _blue += pixel.B * pixel.A;
        }

        internal void Add(ColorPopulation group)
        {
            Weight += group.Weight;
            _red += group._red;
            _green += group._green;
            _blue += group._blue;
        }
    }
}

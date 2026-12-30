using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

namespace EcranLCD;

internal static class ArgbImagePalette
{
    private const int PaletteSize = 8;
    private const int SampleSize = 320;
    private const int ColorRadiusSquared = 42 * 42;
    private const int HueBandCount = 12;
    private const int MinimumBrightness = 160;
    private const int MinimumCoverageDivisor = 500; // 0,2 % des pixels visibles.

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

        // La palette ARGB privilégie les accents vifs sans laisser les ombres
        // majoritaires étouffer les couleurs. L'opacité pondère les deux sélections.
        var bins = new ColorPopulation[512];
        var hues = new ColorPopulation[HueBandCount];
        long visibleOpacity = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = sample.GetPixel(x, y);
                if (pixel.A == 0)
                    continue;

                visibleOpacity += pixel.A;
                int index = (pixel.R >> 5) * 64 + (pixel.G >> 5) * 8 + (pixel.B >> 5);
                bins[index].Add(pixel);

                int brightest = Math.Max(pixel.R, Math.Max(pixel.G, pixel.B));
                int chroma = brightest - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B));
                if (brightest >= MinimumBrightness && chroma * 2 >= brightest)
                {
                    // Secteurs de 30° centrés sur les teintes usuelles, rouge compris.
                    const int hueBandWidth = 360 / HueBandCount;
                    int hueBand = (int)((pixel.GetHue() + hueBandWidth / 2f) / hueBandWidth) % HueBandCount;
                    hues[hueBand].Add(pixel, chroma * chroma);
                }
            }
        }

        if (visibleOpacity == 0)
            throw new InvalidDataException("Cette image ne contient aucune couleur visible.");

        var vividColors = new List<Color>(PaletteSize);
        foreach (ColorPopulation hue in hues.Where(hue => hue.Opacity * MinimumCoverageDivisor >= visibleOpacity)
                     .OrderByDescending(hue => hue.Weight))
        {
            Color color = hue.Mean;
            if (!vividColors.Any(existing => AreNeighbors(existing, color)))
                vividColors.Add(color);
            if (vividColors.Count == PaletteSize)
                break;
        }
        if (vividColors.Count > 0)
            return vividColors.Select(color => color.ToArgb() & 0xFFFFFF).ToArray();

        // Les images douces ou monochromes gardent leurs couleurs dominantes.
        var remaining = bins.Where(bin => bin.Weight > 0).Select(bin => (bin.Mean, Population: bin)).ToList();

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

            if (palette.Count > 0 && dominant.Opacity * MinimumCoverageDivisor < visibleOpacity)
                break;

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

    internal static (int Read, int Write, int Both) AssignToDiskLight(IReadOnlyList<int> palette, int? idleColor)
    {
        if (palette.Count == 0)
            throw new ArgumentException("La palette ne contient aucune couleur.", nameof(palette));

        var candidates = palette.Distinct().Where(color => color != idleColor).Select(Color.FromArgb).ToList();
        if (candidates.Count == 0)
            return (palette[0], palette[0], palette[0]);

        // Écarte la couleur de repos dès que possible, puis maximise le contraste
        // avec le repos et les états déjà attribués. Ne répète qu'en dernier recours.
        Color? idle = idleColor is int packed ? Color.FromArgb(packed) : null;
        var selected = new Color[Math.Min(3, candidates.Count)];
        for (int i = 0; i < selected.Length; i++)
        {
            Color next = candidates.MaxBy(candidate =>
            {
                int distance = idle is Color resting ? ColorDistanceSquared(candidate, resting) : int.MaxValue;
                for (int j = 0; j < i; j++)
                    distance = Math.Min(distance, ColorDistanceSquared(candidate, selected[j]));
                return distance;
            });
            selected[i] = next;
            candidates.Remove(next);
        }

        return (selected[0].ToArgb(), selected[1 % selected.Length].ToArgb(), selected[2 % selected.Length].ToArgb());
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

    private static bool AreNeighbors(Color a, Color b) => ColorDistanceSquared(a, b) <= ColorRadiusSquared;

    private static int ColorDistanceSquared(Color a, Color b)
    {
        int red = a.R - b.R;
        int green = a.G - b.G;
        int blue = a.B - b.B;
        return red * red + green * green + blue * blue;
    }

    private struct ColorPopulation
    {
        internal long Weight;
        internal long Opacity;
        private long _red;
        private long _green;
        private long _blue;

        internal readonly Color Mean => Color.FromArgb((int)(_red / Weight), (int)(_green / Weight), (int)(_blue / Weight));

        internal void Add(Color pixel, int chromaWeight = 1)
        {
            long weight = (long)pixel.A * chromaWeight;
            Weight += weight;
            Opacity += pixel.A;
            _red += pixel.R * weight;
            _green += pixel.G * weight;
            _blue += pixel.B * weight;
        }

        internal void Add(ColorPopulation group)
        {
            Weight += group.Weight;
            Opacity += group.Opacity;
            _red += group._red;
            _green += group._green;
            _blue += group._blue;
        }
    }
}

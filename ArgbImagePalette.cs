using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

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

using System.Drawing.Drawing2D;
using System.Globalization;

namespace EcranLCD;

internal static class FrequencyGauge
{
    internal const float PanelHeight = 154f;
    internal static readonly Scale Cpu = new("CPU", TemperatureTrayIcon.CpuColor, 5, 10);
    internal static readonly Scale Gpu = new("GPU", TemperatureTrayIcon.GpuColor, 3.5, 7);

    internal readonly record struct Scale(string Label, Color Color, double MaximumGhz, int Divisions)
    {
        internal string MaximumLabel => MaximumGhz.ToString("0.#", CultureInfo.CurrentCulture);
    }

    private const float StartAngle = 150;
    private const float SweepAngle = 240;

    internal static bool HasReading(double mhz) => double.IsFinite(mhz) && mhz > 0;

    internal static double FillRatio(double mhz, Scale scale) =>
        HasReading(mhz) ? Math.Clamp(mhz / (1000 * scale.MaximumGhz), 0, 1) : 0;

    internal static string FormatReading(double mhz, CultureInfo culture) =>
        HasReading(mhz) ? (mhz / 1000).ToString("0.00", culture) + " GHz" : "— GHz";

    internal static void DrawDial(Graphics g, RectangleF bounds, Scale scale, double mhz)
    {
        const float corner = 10;
        PointF[] bevel =
        [
            new(bounds.Left + corner, bounds.Top), new(bounds.Right - corner, bounds.Top),
            new(bounds.Right, bounds.Top + corner), new(bounds.Right, bounds.Bottom - corner),
            new(bounds.Right - corner, bounds.Bottom), new(bounds.Left + corner, bounds.Bottom),
            new(bounds.Left, bounds.Bottom - corner), new(bounds.Left, bounds.Top + corner),
        ];
        using var shell = new LinearGradientBrush(bounds, Color.FromArgb(230, 31, 39, 49),
            Color.FromArgb(240, 13, 17, 24), LinearGradientMode.Vertical);
        using var outline = new Pen(Color.FromArgb(150, scale.Color));
        g.FillPolygon(shell, bevel);
        g.DrawPolygon(outline, bevel);

        var pivot = new PointF(bounds.Left + bounds.Width / 2, bounds.Top + 69);
        const float radius = 41;
        var arc = new RectangleF(pivot.X - radius, pivot.Y - radius, 2 * radius, 2 * radius);
        using var track = new Pen(Color.FromArgb(255, 66, 75, 88), 4);
        g.DrawArc(track, arc, StartAngle, SweepAngle);
        float progress = SweepAngle * (float)FillRatio(mhz, scale);
        using var lit = new Pen(Color.FromArgb(150, scale.Color), 4);
        if (progress > 0)
            g.DrawArc(lit, arc, StartAngle, progress);

        using var tick = new Pen(Color.FromArgb(210, 170, 179, 191), 1.5f);
        for (int i = 0; i <= scale.Divisions; i++)
        {
            float angle = StartAngle + SweepAngle * i / scale.Divisions;
            g.DrawLine(tick, AtAngle(pivot, angle, radius - 7), AtAngle(pivot, angle, radius + 1));
        }

        if (HasReading(mhz))
        {
            using var needle = new Pen(scale.Color, 2.5f) { EndCap = LineCap.Round };
            g.DrawLine(needle, pivot, AtAngle(pivot, StartAngle + progress, radius - 10));
        }
        using var hub = new SolidBrush(HasReading(mhz) ? scale.Color : track.Color);
        g.FillEllipse(hub, pivot.X - 4, pivot.Y - 4, 8, 8);
    }

    private static PointF AtAngle(PointF origin, float degrees, float radius)
    {
        float angle = degrees * (MathF.PI / 180);
        return new PointF(origin.X + radius * MathF.Cos(angle), origin.Y + radius * MathF.Sin(angle));
    }
}

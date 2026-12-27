using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Microsoft.Win32;

namespace EcranLCD;

internal enum StartupAnimationStyle { LiquidSkull = 1, GhostTerminal, ZeroVault, DarkNode }

internal static partial class StartupAnimation
{
    internal const int DurationMs = 4_000;
    internal const int FrameIntervalMs = 100;
    private const int GreetingStartMs = 2_500;
    private const string SettingsPath = Program.SettingsKeyPath + @"\StartupAnimation";
    private static readonly Color Ink = Color.FromArgb(4, 8, 19);
    private static readonly Color Cyan = Color.FromArgb(95, 247, 255);
    private static readonly Color Violet = Color.FromArgb(165, 104, 255);

    // Contour dans le sens horaire, en coordonnées locales autour du centre du logo.
    private static readonly PointF[] Skull =
    [
        new(0, -124), new(50, -116), new(89, -92), new(112, -53), new(114, -8),
        new(103, 23), new(103, 49), new(82, 70), new(61, 75), new(57, 110),
        new(36, 131), new(0, 138), new(-36, 131), new(-57, 110), new(-61, 75),
        new(-82, 70), new(-103, 49), new(-103, 23), new(-114, -8), new(-112, -53),
        new(-89, -92), new(-50, -116),
    ];

    internal static bool LoadEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsPath);
            return key?.GetValue("Enabled") is not 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("LCD : lecture du réglage de l’animation : " + ex.Message);
            return false;
        }
    }

    internal static void SaveEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsPath);
        key.SetValue("Enabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    internal static StartupAnimationStyle LoadStyle()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsPath);
            return key?.GetValue("Style") is string name && Enum.TryParse(name, out StartupAnimationStyle style)
                && Enum.IsDefined(style) ? style : StartupAnimationStyle.LiquidSkull;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("LCD : lecture du style de l’animation : " + ex.Message);
            return StartupAnimationStyle.LiquidSkull;
        }
    }

    internal static void SaveStyle(StartupAnimationStyle style)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsPath);
        key.SetValue("Style", style.ToString(), RegistryValueKind.String);
    }

    internal static string StyleName(StartupAnimationStyle style) => style switch
    {
        StartupAnimationStyle.LiquidSkull => "Crâne liquide",
        StartupAnimationStyle.GhostTerminal => "Terminal fantôme",
        StartupAnimationStyle.ZeroVault => "Coffre Zéro",
        StartupAnimationStyle.DarkNode => "Nœud obscur",
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };

    internal static Bitmap DrawFrame(int elapsedMs, StartupAnimationStyle style)
    {
        var bitmap = new Bitmap(Program.PanelWidth, Program.PanelHeight, PixelFormat.Format24bppRgb);
        try
        {
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            Color accent = style switch
            {
                StartupAnimationStyle.LiquidSkull => DrawLiquidSkull(graphics, elapsedMs),
                StartupAnimationStyle.GhostTerminal => DrawGhostTerminal(graphics, elapsedMs),
                StartupAnimationStyle.ZeroVault => DrawZeroVault(graphics, elapsedMs),
                StartupAnimationStyle.DarkNode => DrawDarkNode(graphics, elapsedMs),
                _ => throw new ArgumentOutOfRangeException(nameof(style)),
            };
            graphics.ResetTransform();

            float greeting = Ease((elapsedMs - GreetingStartMs) / 500f);
            if (greeting > 0)
                DrawGreeting(graphics, greeting, accent);

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    private static Color DrawLiquidSkull(Graphics graphics, int elapsedMs)
    {
        graphics.Clear(Color.FromArgb(3, 5, 12));
        float morph = Ease((elapsedMs - 750) / 1550f);
        float seconds = elapsedMs / 1000f;
        graphics.TranslateTransform(Program.PanelWidth / 2f, 431 + 7 * (1 - morph) * MathF.Sin(seconds * 3));
        DrawInterface(graphics, seconds);
        DrawEmblem(graphics, seconds, morph);
        return Cyan;
    }

    private static void DrawInterface(Graphics graphics, float seconds)
    {
        using var halo = new GraphicsPath();
        halo.AddEllipse(-177, -184, 354, 368);
        using var fill = new PathGradientBrush(halo)
        {
            CenterColor = Color.FromArgb(37, 21, 65),
            SurroundColors = [Color.Transparent],
        };
        graphics.FillPath(fill, halo);

        using var grid = new Pen(Color.FromArgb(38, Cyan));
        using var accent = new Pen(Color.FromArgb(165, Cyan), 2);
        using var orbit = new Pen(Color.FromArgb(150, Violet), 2);
        graphics.DrawEllipse(grid, -146, -146, 292, 292);
        graphics.DrawEllipse(grid, -157, -157, 314, 314);
        graphics.DrawArc(accent, -157, -157, 314, 314, -120 + seconds * 31, 63);
        graphics.DrawArc(orbit, -157, -157, 314, 314, 61 + seconds * 31, 51);
        for (int i = 0; i < 32; i++)
        {
            float angle = i * MathF.Tau / 32;
            float x = MathF.Cos(angle);
            float y = MathF.Sin(angle);
            graphics.DrawLine(grid, x * 151, y * 151, x * 156, y * 156);
        }

        graphics.DrawLine(grid, -152, -184, -111, -184);
        graphics.DrawLine(grid, -152, -184, -152, -159);
        graphics.DrawLine(grid, 152, 184, 111, 184);
        graphics.DrawLine(grid, 152, 184, 152, 159);
        using var node = new SolidBrush(Color.FromArgb(170, Cyan));
        for (int i = 0; i < 14; i++)
        {
            float angle = i * 2.4f + seconds * (i % 2 == 0 ? 0.26f : -0.21f);
            float radius = 121 + i % 4 * 13 + 6 * MathF.Sin(seconds * 2 + i);
            float size = i % 3 == 0 ? 3f : 1.5f;
            graphics.FillEllipse(node, MathF.Cos(angle) * radius, MathF.Sin(angle) * radius, size, size);
        }
    }

    private static void DrawEmblem(Graphics graphics, float seconds, float morph)
    {
        var outline = new PointF[Skull.Length];
        for (int i = 0; i < outline.Length; i++)
        {
            float angle = MathF.Atan2(Skull[i].Y, Skull[i].X);
            float radius = 88 + 12 * MathF.Sin(3 * angle + seconds * 4)
                + 6 * MathF.Cos(5 * angle - seconds * 3);
            float x = MathF.Cos(angle) * radius;
            float y = MathF.Sin(angle) * radius * 1.12f;
            outline[i] = new PointF(x + (Skull[i].X - x) * morph, y + (Skull[i].Y - y) * morph);
        }

        using var body = new GraphicsPath();
        body.AddClosedCurve(outline, 0.35f);
        using var metal = new LinearGradientBrush(new PointF(-100, -130), new PointF(107, 139), Cyan, Violet)
        {
            InterpolationColors = new ColorBlend
            {
                Positions = [0, 0.23f, 0.37f, 0.58f, 0.81f, 1],
                Colors = [Color.FromArgb(220, 255, 255), Color.FromArgb(72, 196, 226),
                    Color.FromArgb(23, 45, 80), Color.FromArgb(62, 70, 155), Violet,
                    Color.FromArgb(25, 16, 59)],
            },
        };
        using var glow = new Pen(Color.FromArgb(38, Cyan), 12) { LineJoin = LineJoin.Round };
        using var edge = new Pen(Color.FromArgb(205, Cyan), 1.5f) { LineJoin = LineJoin.Round };
        graphics.DrawPath(glow, body);
        graphics.FillPath(metal, body);

        GraphicsState saved = graphics.Save();
        graphics.SetClip(body, CombineMode.Intersect);
        float reflection = 9 * MathF.Sin(seconds * 2.4f);
        using var gloss = new Pen(Color.FromArgb(135, 224, 255, 255), 3);
        using var circuitry = new Pen(Color.FromArgb(90, Cyan), 1.4f);
        graphics.DrawBezier(gloss, -115, -54, -64, -131 + reflection, -7, -72, 69, -110);
        graphics.DrawBezier(circuitry, -128, 27, -60, -39, 68, 11 + reflection, 122, -58);
        graphics.DrawBezier(circuitry, -104, 81, -62, 97, 40, 42, 116, 52);
        graphics.Restore(saved);
        graphics.DrawPath(edge, body);

        float features = Ease((morph - 0.18f) / 0.82f);
        if (features > 0)
            DrawSkullFeatures(graphics, features);
    }

    private static void DrawSkullFeatures(Graphics graphics, float reveal)
    {
        using var shadow = new SolidBrush(Color.FromArgb((int)(244 * reveal), Ink));
        using var bevel = new Pen(Color.FromArgb((int)(180 * reveal), Violet), 2.4f);
        using var accent = new Pen(Color.FromArgb((int)(190 * reveal), Cyan), 1.5f);
        using var socket = new GraphicsPath();
        socket.AddBezier(new PointF(17, -17), new PointF(32, -31), new PointF(70, -51), new PointF(86, -31));
        socket.AddBezier(new PointF(86, -31), new PointF(100, 6), new PointF(78, 35), new PointF(45, 31));
        socket.AddBezier(new PointF(45, 31), new PointF(28, 29), new PointF(13, 3), new PointF(17, -17));
        socket.CloseFigure();
        for (int side = -1; side <= 1; side += 2)
        {
            GraphicsState saved = graphics.Save();
            graphics.TranslateTransform(side * 50 * (1 - reveal), -5 * (1 - reveal));
            graphics.ScaleTransform(side * reveal, reveal);
            graphics.FillPath(shadow, socket);
            graphics.DrawPath(bevel, socket);
            graphics.DrawLine(accent, 38, 2, 73, -6);
            graphics.Restore(saved);
        }

        using var nose = new GraphicsPath();
        nose.AddClosedCurve([new PointF(0, 26), new PointF(-14, 53), new PointF(0, 48), new PointF(14, 53)], 0.25f);
        graphics.FillPath(shadow, nose);
        graphics.DrawPath(bevel, nose);
        using var jaw = new Pen(shadow, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        graphics.DrawArc(jaw, -51, 60, 102, 41, 12, 156);
        for (int i = -3; i <= 3; i++)
        {
            int height = 14 - 2 * Math.Abs(i);
            graphics.DrawLine(jaw, i * 12, 96 - 2 * Math.Abs(i), i * 12, 96 + height);
        }
    }

    private static void DrawGreeting(Graphics graphics, float reveal, Color accent)
    {
        using var font = new Font("Segoe UI", 40, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var text = new SolidBrush(Color.FromArgb((int)(255 * reveal), 238, 251, 255));
        using var rule = new Pen(Color.FromArgb((int)(220 * reveal), accent), 2);
        float middle = Program.PanelWidth / 2f;
        graphics.DrawLine(rule, middle - 36 * reveal, 673, middle + 36 * reveal, 673);
        graphics.DrawString("Bonjour Cédric", font, text, new RectangleF(8, 686, Program.PanelWidth - 16, 74), format);
    }

    private static float Ease(float value)
    {
        float progress = Math.Clamp(value, 0, 1);
        return progress * progress * (3 - 2 * progress);
    }
}

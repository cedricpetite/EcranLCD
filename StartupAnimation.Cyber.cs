using System.Drawing.Drawing2D;

namespace EcranLCD;

internal static partial class StartupAnimation
{
    private static Color DrawGhostTerminal(Graphics graphics, int elapsedMs)
    {
        Color green = Color.FromArgb(123, 245, 160);
        graphics.Clear(Color.FromArgb(2, 8, 6));
        using var font = new Font("Consolas", 13, FontStyle.Regular, GraphicsUnit.Pixel);
        using var glyph = new SolidBrush(green);
        for (int column = 0; column < 16; column++)
        {
            int offset = (elapsedMs / (15 + column % 5 * 4) + column * 73) % 512;
            for (int row = 0; row < 7; row++)
            {
                int y = 160 + (offset + 512 - row * 18) % 512;
                glyph.Color = Color.FromArgb(102 - row * 12, green);
                graphics.DrawString((column + row + elapsedMs / 260) % 3 == 0 ? "1" : "0",
                    font, glyph, 24 + column * 20, y);
            }
        }

        graphics.TranslateTransform(180, 424);
        using var fill = new SolidBrush(Color.FromArgb(233, 3, 15, 11));
        using var frame = new Pen(Color.FromArgb(110, green), 1.25f);
        using var dim = new Pen(Color.FromArgb(45, green));
        var terminal = new Rectangle(-148, -161, 296, 310);
        graphics.FillRectangle(fill, terminal);
        graphics.DrawRectangle(frame, terminal);
        graphics.DrawLine(frame, -148, -131, 148, -131);
        DrawCaption(graphics, "T E R M I N A L   F A N T Ô M E", -222, green);
        DrawCaption(graphics, "NOCTURNE  /  01", -153, green);
        glyph.Color = Color.FromArgb(175, green);
        for (int i = 0; i < 3; i++)
            graphics.FillRectangle(glyph, -137 + i * 8, -150, 3, 3);

        for (int y = -124; y < 145; y += 6)
            graphics.DrawLine(dim, -145, y, 145, y);
        float reveal = Ease((elapsedMs - 350) / 1700f);
        GraphicsState saved = graphics.Save();
        graphics.SetClip(new RectangleF(-140, -127, 280, 248 * reveal));
        using var hood = new GraphicsPath();
        hood.AddBezier(-111, 97, -106, 19, -71, -88, -24, -108);
        hood.AddBezier(-24, -108, -7, -119, 8, -120, 25, -108);
        hood.AddBezier(25, -108, 73, -89, 106, 19, 111, 97);
        hood.AddLines([new PointF(111, 97), new PointF(55, 85), new PointF(0, 115),
            new PointF(-55, 85), new PointF(-111, 97)]);
        hood.CloseFigure();
        using var cloth = new LinearGradientBrush(new Point(0, -117), new Point(0, 116),
            Color.FromArgb(27, 68, 47), Color.FromArgb(1, 13, 9));
        using var glow = new Pen(Color.FromArgb(30, green), 8) { LineJoin = LineJoin.Round };
        graphics.DrawPath(glow, hood);
        graphics.FillPath(cloth, hood);
        graphics.DrawPath(frame, hood);
        using var face = new GraphicsPath();
        face.AddClosedCurve([new PointF(0, -69), new PointF(51, -38), new PointF(42, 34),
            new PointF(0, 78), new PointF(-42, 34), new PointF(-51, -38)], 0.4f);
        using var shadow = new SolidBrush(Color.FromArgb(1, 8, 5));
        graphics.FillPath(shadow, face);
        graphics.DrawPath(dim, face);
        using var eyes = new Pen(green, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        graphics.DrawLine(eyes, -34, -9, -11, 0);
        graphics.DrawLine(eyes, 11, 0, 34, -9);
        graphics.Restore(saved);

        float scan = -123 + 246 * reveal;
        if (reveal < 1)
            graphics.DrawLine(frame, -145, scan, 145, scan);
        DrawCaption(graphics, reveal < 1 ? "SIGNAL EN VEILLE" : "SIGNAL STABLE", 120, green);
        return green;
    }

    private static Color DrawZeroVault(Graphics graphics, int elapsedMs)
    {
        Color amber = Color.FromArgb(255, 171, 83);
        Color red = Color.FromArgb(190, 53, 47);
        graphics.Clear(Color.FromArgb(10, 4, 5));
        graphics.TranslateTransform(180, 423);
        DrawHalo(graphics, Color.FromArgb(83, 24, 21));
        DrawCaption(graphics, "C O F F R E   Z É R O", -220, amber);
        float release = Ease((elapsedMs - 1450) / 850f);
        float spin = Ease(elapsedMs / 1500f) * 156;
        using var guide = new Pen(Color.FromArgb(88, red), 1);
        using var seam = new Pen(Color.FromArgb(190, red), 2);
        using var accent = new Pen(amber, 2.5f);
        using var brass = new LinearGradientBrush(new Point(0, -120), new Point(0, 120),
            Color.FromArgb(53, 30, 25), Color.FromArgb(18, 8, 9));
        graphics.FillEllipse(brass, -126, -126, 252, 252);
        graphics.DrawEllipse(seam, -126, -126, 252, 252);
        graphics.DrawEllipse(guide, -146, -146, 292, 292);
        graphics.DrawEllipse(guide, -94, -94, 188, 188);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45;
            graphics.DrawArc(seam, -136, -136, 272, 272, angle + spin, 30);
            graphics.DrawArc(accent, -112, -112, 224, 224, angle - spin, 18);
            GraphicsState saved = graphics.Save();
            graphics.RotateTransform(angle);
            int shift = (int)(release * 16);
            graphics.DrawRectangle(seam, -8, -144 + shift, 16, 23);
            graphics.DrawLine(guide, 0, -161, 0, -152);
            graphics.Restore(saved);
        }

        using var shackle = new Pen(Color.FromArgb(224, amber), 6)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        graphics.DrawArc(shackle, -28 + release * 14, -61, 56, 68, 180, 180);
        graphics.DrawLine(shackle, -28 + release * 14, -27, -28 + release * 14, -3 - release * 15);
        graphics.DrawLine(shackle, 28 + release * 14, -27, 28 + release * 14, -3 - release * 15);
        using var lockBody = new SolidBrush(Color.FromArgb(29, 13, 13));
        graphics.FillRectangle(lockBody, -47, -11, 94, 65);
        graphics.DrawRectangle(accent, -47, -11, 94, 65);
        using var keyhole = new SolidBrush(amber);
        graphics.FillEllipse(keyhole, -6, 9, 12, 12);
        graphics.FillPolygon(keyhole, [new Point(-3, 15), new Point(3, 15), new Point(6, 35), new Point(-6, 35)]);
        DrawCaption(graphics, release < 1 ? "VÉRIFICATION   /   00" : "ACCÈS AUTORISÉ", 173, amber);
        return amber;
    }

    private static readonly PointF[] NodePads =
    [
        new(-136, -102), new(-122, -36), new(-148, 48), new(-120, 119),
        new(130, -120), new(146, -51), new(129, 23), new(147, 106),
        new(-50, -164), new(45, -176), new(-53, 164), new(40, 166),
    ];

    private static Color DrawDarkNode(Graphics graphics, int elapsedMs)
    {
        Color ultraviolet = Color.FromArgb(216, 119, 255);
        Color blue = Color.FromArgb(104, 120, 255);
        graphics.Clear(Color.FromArgb(5, 3, 14));
        graphics.TranslateTransform(180, 422);
        DrawHalo(graphics, Color.FromArgb(44, 18, 84));
        DrawCaption(graphics, "N Œ U D   O B S C U R", -222, ultraviolet);
        using var dormant = new Pen(Color.FromArgb(53, blue));
        using var trace = new Pen(Color.FromArgb(172, blue), 1.75f);
        using var pad = new Pen(Color.FromArgb(190, ultraviolet), 1.5f);
        using var packet = new SolidBrush(ultraviolet);
        for (int i = 0; i < NodePads.Length; i++)
        {
            PointF end = NodePads[i];
            var start = new PointF(end.X * 0.37f, end.Y * 0.38f);
            var bend = new PointF(end.X * 0.67f, end.Y * 0.38f);
            var elbow = new PointF(end.X * 0.67f, end.Y);
            float activity = Ease((elapsedMs - 180 - i * 115) / 430f);
            graphics.DrawLines(activity < 0.8f ? dormant : trace, [start, bend, elbow, end]);
            graphics.DrawRectangle(pad, end.X - 4, end.Y - 4, 8, 8);

            if (activity <= 0)
                continue;
            float phase = (elapsedMs / 1150f + i * 0.113f) % 1 * 3;
            PointF dot = phase < 1 ? Lerp(end, elbow, phase)
                : phase < 2 ? Lerp(elbow, bend, phase - 1) : Lerp(bend, start, phase - 2);
            graphics.FillEllipse(packet, dot.X - 2.5f, dot.Y - 2.5f, 5, 5);
        }

        float lockIn = Ease((elapsedMs - 750) / 1280f);
        GraphicsState saved = graphics.Save();
        float scale = 0.52f + 0.48f * lockIn;
        graphics.ScaleTransform(scale, scale);
        PointF[] shield = [new(-84, -67), new(0, -105), new(84, -67),
            new(76, 35), new(51, 72), new(0, 105), new(-51, 72), new(-76, 35)];
        using var shell = new LinearGradientBrush(new Point(-70, -98), new Point(76, 104),
            Color.FromArgb(32, 34, 96), Color.FromArgb(24, 8, 47));
        using var glow = new Pen(Color.FromArgb(35, ultraviolet), 10) { LineJoin = LineJoin.Round };
        graphics.DrawPolygon(glow, shield);
        graphics.FillPolygon(shell, shield);
        graphics.DrawPolygon(pad, shield);
        graphics.DrawLines(trace, [new PointF(-84, -67), new PointF(0, -23),
            new PointF(84, -67), new PointF(0, 105), new PointF(-84, -67)]);
        graphics.DrawLine(dormant, -76, 35, 76, 35);
        using var core = new Pen(Color.FromArgb(224, ultraviolet), 3) { LineJoin = LineJoin.Round };
        graphics.DrawPolygon(core, [new PointF(0, -44), new PointF(37, -8), new PointF(0, 29), new PointF(-37, -8)]);
        graphics.DrawLines(core, [new PointF(-16, -8), new PointF(-4, 4), new PointF(17, -18)]);
        graphics.Restore(saved);
        DrawCaption(graphics, lockIn < 1 ? "SYNCHRONISATION" : "NŒUD SYNCHRONISÉ", 194, ultraviolet);
        return ultraviolet;
    }

    private static void DrawHalo(Graphics graphics, Color color)
    {
        using var halo = new GraphicsPath();
        halo.AddEllipse(-177, -184, 354, 368);
        using var fill = new PathGradientBrush(halo) { CenterColor = color, SurroundColors = [Color.Transparent] };
        graphics.FillPath(fill, halo);
    }

    private static void DrawCaption(Graphics graphics, string text, float y, Color color)
    {
        using var font = new Font("Consolas", 14, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat { Alignment = StringAlignment.Center };
        using var brush = new SolidBrush(Color.FromArgb(205, color));
        graphics.DrawString(text, font, brush, 0, y, format);
    }

    private static PointF Lerp(PointF a, PointF b, float t) =>
        new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
}

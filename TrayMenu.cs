using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace EcranLCD;

internal sealed class TrayMenu : ContextMenuStrip
{
    internal enum Symbol
    {
        Animation = 0xE768,
        Alarm = 0xEB50,
        Camera = 0xE722,
        Chrome = 0xE774,
        Cooling = 0xEBE6,
        Cursor = 0xE962,
        Game = 0xE7FC,
        Layout = 0xF0E2,
        Lighting = 0xE706,
        Monitor = 0xE7F4,
        Picture = 0xE91B,
        Power = 0xE945,
        Profile = 0xE77B,
        Quit = 0xF3B1,
        Sleep = 0xE708,
        Startup = 0xE7E8,
        Theme = 0xE790,
        Traffic = 0xE9D2,
    }

    private static readonly Color IconColor = Color.FromArgb(176, 204, 247);
    private readonly List<Bitmap> _icons = new();

    internal TrayMenu()
    {
        ShowCheckMargin = true;
        if (SystemInformation.HighContrast)
            RenderMode = ToolStripRenderMode.System;
        else
            Renderer = new DarkRenderer();
    }

    internal ToolStripMenuItem CreateItem(string label, Symbol symbol, EventHandler? onClick = null)
    {
        const int size = 32;
        var image = new Bitmap(size, size);
        _icons.Add(image);
        using Graphics graphics = Graphics.FromImage(image);
        using var font = new Font("Segoe MDL2 Assets", 28, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(SystemInformation.HighContrast ? SystemColors.MenuText : IconColor);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.DrawString(((char)symbol).ToString(), font, brush, new RectangleF(0, 0, size, size), format);
        return new ToolStripMenuItem(label, image, onClick);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;

        foreach (Bitmap icon in _icons)
            icon.Dispose();
        _icons.Clear();
    }

    private sealed class DarkRenderer : ToolStripRenderer
    {
        private static readonly Color Background = Color.FromArgb(31, 35, 44);
        private static readonly Color Selection = Color.FromArgb(51, 63, 83);
        private static readonly Color Border = Color.FromArgb(64, 74, 91);
        private static readonly Color Text = Color.FromArgb(242, 245, 249);
        private static readonly Color DisabledText = Color.FromArgb(154, 164, 181);

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(Background);
            e.Graphics.FillRectangle(brush, e.ToolStrip.ClientRectangle);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle bounds = e.ToolStrip.ClientRectangle;
            using var pen = new Pen(Border);
            e.Graphics.DrawRectangle(pen, 0, 0, bounds.Width - 1, bounds.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed)
                return;

            using var brush = new SolidBrush(Selection);
            e.Graphics.FillRectangle(brush, 0, 0, e.Item.Width, e.Item.Height);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Text : DisabledText;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item?.Enabled == true ? Text : DisabledText;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new Pen(Border);
            int y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, 6, y, e.Item.Width - 7, y);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle bounds = e.ImageRectangle;
            // La coche garde ses proportions quand Windows change l’échelle du menu.
            float scale = Math.Min(bounds.Width, bounds.Height) / 16f;
            float x = bounds.Left + bounds.Width / 2f - 8 * scale;
            float y = bounds.Top + bounds.Height / 2f - 8 * scale;
            using var pen = new Pen(e.Item.Enabled ? IconColor : DisabledText, 2 * scale)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round,
            };
            SmoothingMode smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawLines(pen, new PointF[]
            {
                new(x + 3 * scale, y + 8 * scale),
                new(x + 7 * scale, y + 12 * scale),
                new(x + 13 * scale, y + 5 * scale),
            });
            e.Graphics.SmoothingMode = smoothing;
        }
    }
}

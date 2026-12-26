using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;

namespace EcranLCD;

internal sealed class TemperatureTrayIcon(string sensor, Color color, ContextMenuStrip menu) : IDisposable
{
    internal const string FontFamilyName = "Segoe UI";
    internal static readonly Color CpuColor = Color.FromArgb(80, 245, 187);
    internal static readonly Color GpuColor = Color.FromArgb(103, 171, 255);

    internal static float GetNominalFontSizePixels(Size size) => size.Height * 0.84f;

    private readonly NotifyIcon _notification = new() { ContextMenuStrip = menu };
    private Icon? _icon;
    private int? _shown;
    private Size _size;
    private bool _drawFailed;

    internal void Update(double? temperature)
    {
        int? reading = RoundReading(temperature);
        if (reading is not int degrees)
        {
            _notification.Visible = false;
            return;
        }

        Size size = SystemInformation.SmallIconSize;
        if (_shown != degrees || _size != size)
        {
            Icon icon;
            try
            {
                icon = DrawIcon(degrees, color, size);
            }
            catch (ExternalException ex)
            {
                if (!_drawFailed)
                    Program.WriteLog("Icône de température : " + ex.Message);
                _drawFailed = true;
                _notification.Visible = false;
                return;
            }

            Icon? previous = _icon;
            _icon = icon;
            _notification.Icon = icon;
            previous?.Dispose();
            _notification.Text = $"{sensor} : {degrees} °C";
            _shown = degrees;
            _size = size;
            _drawFailed = false;
        }

        _notification.Visible = true;
    }

    internal static int? RoundReading(double? temperature) =>
        temperature is > 0 and <= 125 ? (int)Math.Round(temperature.Value) : null;

    internal static Icon DrawIcon(int degrees, Color color, Size size)
    {
        using var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        string text = degrees.ToString(CultureInfo.InvariantCulture);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        float nominalSize = GetNominalFontSizePixels(size);
        using var nominalFont = new Font(FontFamilyName, nominalSize, FontStyle.Bold, GraphicsUnit.Pixel);
        float width = graphics.MeasureString(text, nominalFont, PointF.Empty, format).Width;
        float textSize = nominalSize * Math.Min(1, (size.Width - 1f) / width);
        using var font = new Font(FontFamilyName, textSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        graphics.DrawString(text, font, brush, new RectangleF(0, 0, size.Width, size.Height), format);

        IntPtr handle = bitmap.GetHicon();
        try
        {
            using Icon temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            if (!DestroyIcon(handle))
                Program.WriteLog("Impossible de libérer l’icône de température temporaire.");
        }
    }

    public void Dispose()
    {
        _notification.Dispose();
        _icon?.Dispose();
        _icon = null;
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}

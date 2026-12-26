using System.ComponentModel;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;

namespace EcranLCD;

internal sealed class TaskbarMonitorForm : Form
{
    private const int NoActivate = 0x08000000;
    private const int ToolWindow = 0x00000080;
    private const int ClickThrough = 0x00000020;
    private const int Layered = 0x00080000;
    private const uint UlwAlpha = 0x00000002;
    private const long MaximumSampleAgeMs = 5_000;
    private const long HideGraceMs = 400;

    private static readonly Color TextColor = Color.FromArgb(245, 245, 245);
    private static readonly Color UploadColor = Color.FromArgb(255, 215, 0);
    private static readonly Color DownloadColor = Color.FromArgb(110, 220, 130);
    private static readonly Color CpuColor = TemperatureTrayIcon.CpuColor;
    internal static readonly Color GpuColor = TemperatureTrayIcon.GpuColor;
    internal static readonly Color PastelPurple = Color.FromArgb(216, 180, 254);
    internal static readonly Color TotalColor = Color.FromArgb(255, 230, 150);
    internal const string TotalTrafficLabel = "TOTAL TRAFFIC:";
    private TaskbarFontSettings _fontSettings;
    private TaskbarMetrics? _lastMetrics;
    private TaskbarMetrics? _renderedMetrics;
    private Rectangle _renderedBounds;
    private long _hideSince = -1;
    private bool _forceRender = true;
    private bool _drawFailed;

    internal TaskbarMonitorForm() : this(TaskbarFontSettings.Default) { }

    internal TaskbarMonitorForm(TaskbarFontSettings fontSettings)
    {
        _fontSettings = fontSettings;
        Text = "EcranLCD — Bandeau système";
        AccessibleName = Text;
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams properties = base.CreateParams;
            properties.ExStyle |= NoActivate | ToolWindow | ClickThrough | Layered;
            return properties;
        }
    }

    internal void SetFont(TaskbarFontSettings fontSettings)
    {
        _fontSettings = TaskbarMonitorSettings.NormalizeFont(fontSettings.FamilyName, fontSettings.SizePoints);
        _forceRender = true;
        UpdateDisplay(_lastMetrics, Environment.TickCount64);
    }

    internal static Size GetDesignSize(TaskbarFontSettings fontSettings, float scale = 1f)
    {
        float fontScale = fontSettings.SizePoints / 9f;
        return new Size((int)Math.Round(355 * scale * fontScale),
            (int)Math.Round(34 * scale * fontScale));
    }

    internal void UpdateDisplay(TaskbarMetrics? metrics, long now)
    {
        _lastMetrics = metrics;
        try
        {
            UpdateDisplayCore(metrics, now);
            _drawFailed = false;
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException)
        {
            if (!_drawFailed)
                Program.WriteLog("Bandeau système (affichage) : " + ex.Message);
            _drawFailed = true;
            _forceRender = true;
            Hide();
        }
    }

    private void UpdateDisplayCore(TaskbarMetrics? metrics, long now)
    {
        IntPtr shell = FindActiveTaskbar();
        Rectangle? bar = VisibleBounds(shell);
        if (bar is not { } taskbar)
        {
            HideAfterGrace(now);
            return;
        }

        Rectangle screen = Screen.FromHandle(shell).Bounds;
        if (IsFullScreen(screen, shell))
        {
            HideAfterGrace(now);
            return;
        }

        uint dpi = GetDpiForWindow(shell);
        if (dpi == 0)
            dpi = 96;
        double scale = dpi / 96.0;
        Rectangle? buttons = VisibleBounds(FindWindowEx(shell, IntPtr.Zero, "ReBarWindow32", null));
        Rectangle? notification = VisibleBounds(FindWindowEx(shell, IntPtr.Zero, "TrayNotifyWnd", null));
        Size size = GetDesignSize(_fontSettings, (float)scale);
        Rectangle? target = FindPlacement(taskbar, buttons, notification, screen, size);
        if (target is not { } bounds)
        {
            HideAfterGrace(now);
            return;
        }

        _hideSince = -1;
        TaskbarMetrics? fresh = metrics is not null && now - metrics.SampledAt <= MaximumSampleAgeMs
            ? metrics
            : null;
        if (!Visible)
            Show();
        const uint NoActivatePosition = 0x0010;
        const uint ShowWindow = 0x0040;
        if (!SetWindowPos(Handle, new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height,
                NoActivatePosition | ShowWindow))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        if (_forceRender || !Equals(_renderedMetrics, fresh) || _renderedBounds != bounds)
        {
            RenderLayer(bounds, fresh, dpi);
            _renderedMetrics = fresh;
            _renderedBounds = bounds;
            _forceRender = false;
        }
    }

    private void HideAfterGrace(long now)
    {
        if (_hideSince < 0)
            _hideSince = now;
        if (now - _hideSince < HideGraceMs)
            return;

        _forceRender = true;
        Hide();
    }

    internal static Rectangle? FindPlacement(Rectangle taskbar, Rectangle? buttons,
        Rectangle? notification, Rectangle screen, Size size)
    {
        const int gap = 4;
        Rectangle visibleBar = Rectangle.Intersect(taskbar, screen);
        if (taskbar.Width < taskbar.Height)
            return null;

        int visibleDepth = visibleBar.Height;
        int barDepth = taskbar.Height;
        if (visibleDepth < Math.Max(12, barDepth / 2) || size.Width > visibleBar.Width)
            return null;

        // Sur la barre principale, rester avant la zone de notification. Sur une
        // barre secondaire sans zone de notification, utiliser le bord droit.
        int right = notification?.Left ?? visibleBar.Right;
        int left = right - size.Width - gap;
        int buttonsRight = buttons?.Right ?? visibleBar.Left;
        if (left < visibleBar.Left || left < buttonsRight + gap)
            return null;

        return new Rectangle(left, visibleBar.Top, size.Width, visibleBar.Height);
    }

    internal readonly record struct TaskbarColumns(float NetworkValueX, float SystemX, float GpuX,
        float TotalCenter, float NetworkRight, float SystemRight, float GpuRight);

    internal static TaskbarColumns ComputeColumns(float width)
    {
        const float designWidth = 355;
        float scale = width / designWidth;
        return new TaskbarColumns(
            NetworkValueX: 20 * scale,
            SystemX: 100 * scale,
            GpuX: 190 * scale,
            TotalCenter: 310 * scale,
            NetworkRight: 95 * scale,
            SystemRight: 185 * scale,
            GpuRight: 265 * scale);
    }

    internal static float GetAlignedValueX(float columnX, float firstLabelWidth,
        float secondLabelWidth, float valueGap) =>
        columnX + Math.Max(firstLabelWidth, secondLabelWidth) + valueGap;

    internal static float GetFontSizePixels(TaskbarFontSettings fontSettings, uint dpi) =>
        fontSettings.SizePoints * (dpi == 0 ? 96u : dpi) / 72f;

    internal static void DrawMetrics(Graphics graphics, Size size, TaskbarMetrics? values) =>
        DrawMetrics(graphics, size, values, TaskbarFontSettings.Default);

    internal static void DrawMetrics(Graphics graphics, Size size, TaskbarMetrics? values,
        TaskbarFontSettings fontSettings, uint dpi = 96)
    {
        graphics.Clear(Color.Transparent);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        int row = size.Height / 2;
        float unit = size.Width / 355f;
        float padding = 2 * unit;
        float valueGap = 4 * unit;
        using var font = new Font(fontSettings.FamilyName, GetFontSizePixels(fontSettings, dpi),
            FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.Alignment = StringAlignment.Near;
        format.LineAlignment = StringAlignment.Center;
        format.FormatFlags = StringFormatFlags.NoWrap;
        format.Trimming = StringTrimming.None;
        using var valueFormat = (StringFormat)format.Clone();
        valueFormat.Trimming = StringTrimming.EllipsisCharacter;

        string up = FormatRate(values?.Up);
        string down = FormatRate(values?.Down);
        string cpu = FormatPercent(values?.Cpu);
        string gpu = FormatPercent(values?.Gpu);
        string memory = FormatMemoryBytes(values?.MemoryBytes);
        string disk = FormatPercent(values?.Disk);
        string daily = FormatDailyBytes(values?.DailyBytes);
        TaskbarColumns columns = ComputeColumns(size.Width);
        float systemValueX = GetAlignedValueX(columns.SystemX, Measure("CPU:"), Measure("MEM:"), valueGap);
        float gpuValueX = GetAlignedValueX(columns.GpuX, Measure("GPU:"), Measure("HDD:"), valueGap);

        DrawFixed("↑:", up, UploadColor, padding, columns.NetworkValueX, columns.NetworkRight, 0);
        DrawFixed("↓:", down, DownloadColor, padding, columns.NetworkValueX, columns.NetworkRight, row);
        DrawFixed("CPU:", cpu, CpuColor, columns.SystemX, systemValueX, columns.SystemRight, 0);
        DrawFixed("MEM:", memory, PastelPurple, columns.SystemX, systemValueX, columns.SystemRight, row);
        DrawFixed("GPU:", gpu, GpuColor, columns.GpuX, gpuValueX, columns.GpuRight, 0);
        DrawFixed("HDD:", disk, PastelPurple, columns.GpuX, gpuValueX, columns.GpuRight, row);
        DrawCentered(TotalTrafficLabel, "", TotalColor, columns.TotalCenter, 0);
        DrawCentered("", daily, TextColor, columns.TotalCenter, row);

        float Measure(string text) => text.Length == 0
            ? 0
            : graphics.MeasureString(text, font, PointF.Empty, format).Width;

        void DrawFixed(string label, string value, Color labelColor,
            float labelX, float valueX, float right, int y)
        {
            float labelWidth = Measure(label);
            if (labelWidth > 0)
            {
                using var brush = new SolidBrush(labelColor);
                graphics.DrawString(label, font, brush,
                    new RectangleF(labelX, y, labelWidth + 1, row), format);
            }

            float valueWidth = Measure(value);
            float available = right - valueX;
            if (valueWidth > 0 && available > 0)
            {
                using var brush = new SolidBrush(TextColor);
                graphics.DrawString(value, font, brush,
                    new RectangleF(valueX, y, Math.Min(valueWidth + 1, available), row), valueFormat);
            }
        }

        void DrawCentered(string label, string value, Color labelColor, float center, int y)
        {
            float labelWidth = Measure(label);
            float valueWidth = Measure(value);
            float width = labelWidth + (labelWidth > 0 && valueWidth > 0 ? valueGap : 0) + valueWidth;
            float left = center - width / 2;
            float valueX = left + labelWidth + (labelWidth > 0 && valueWidth > 0 ? valueGap : 0);
            DrawFixed(label, value, labelColor, left, valueX, size.Width - padding, y);
        }
    }

    private void RenderLayer(Rectangle bounds, TaskbarMetrics? metrics, uint dpi)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());
        IntPtr memoryDc = CreateCompatibleDC(screenDc);
        if (memoryDc == IntPtr.Zero)
        {
            _ = ReleaseDC(IntPtr.Zero, screenDc);
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        IntPtr bitmap = IntPtr.Zero;
        IntPtr previousBitmap = IntPtr.Zero;
        try
        {
            var header = new BitmapInfoHeader
            {
                Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                Width = bounds.Width,
                Height = -bounds.Height,
                Planes = 1,
                BitCount = 32,
                Compression = 0,
            };
            bitmap = CreateDIBSection(memoryDc, ref header, 0, out _, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error());
            previousBitmap = SelectObject(memoryDc, bitmap);
            using (Graphics graphics = Graphics.FromHdc(memoryDc))
                DrawMetrics(graphics, bounds.Size, metrics, _fontSettings, dpi);

            var source = new NativePoint(0, 0);
            var destination = new NativePoint(bounds.X, bounds.Y);
            var size = new NativeSize(bounds.Width, bounds.Height);
            var blend = new BlendFunction { SourceConstantAlpha = 255, AlphaFormat = 1 };
            if (!UpdateLayeredWindow(Handle, screenDc, ref destination, ref size,
                    memoryDc, ref source, 0, ref blend, UlwAlpha))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        finally
        {
            if (previousBitmap != IntPtr.Zero)
                SelectObject(memoryDc, previousBitmap);
            if (bitmap != IntPtr.Zero)
                _ = DeleteObject(bitmap);
            _ = DeleteDC(memoryDc);
            _ = ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    internal static string FormatPercent(double? value) =>
        value is >= 0 and <= 100
            ? value.Value.ToString("0", CultureInfo.InvariantCulture) + "%"
            : "—";

    internal static string FormatRate(double? value) =>
        value is >= 0 and < double.PositiveInfinity
            ? (value.Value / (1024 * 1024)).ToString("0.00", CultureInfo.InvariantCulture) + " MB/s"
            : "—";

    internal static string FormatMemoryBytes(long? value) => FormatBytes(value, spaceBeforeUnit: false);

    internal static string FormatDailyBytes(long? value) => FormatBytes(value, spaceBeforeUnit: true);

    private static string FormatBytes(long? value, bool spaceBeforeUnit)
    {
        if (value is not long bytes)
            return "—";

        const double kilo = 1024;
        const double mega = kilo * 1024;
        const double giga = mega * 1024;
        const double tera = giga * 1024;
        double scaled;
        string unit;
        if (bytes >= tera)
        {
            scaled = bytes / tera;
            unit = "TB";
        }
        else if (bytes >= giga)
        {
            scaled = bytes / giga;
            unit = "GB";
        }
        else if (bytes >= mega)
        {
            scaled = bytes / mega;
            unit = "MB";
        }
        else
        {
            scaled = bytes / kilo;
            unit = "KB";
        }

        return scaled.ToString("0.00", CultureInfo.InvariantCulture)
            + (spaceBeforeUnit ? " " : "") + unit;
    }

    private static IntPtr FindActiveTaskbar()
    {
        var handles = new List<IntPtr>();
        var bounds = new List<Rectangle>();
        foreach (string className in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
        {
            IntPtr after = IntPtr.Zero;
            while ((after = FindWindowEx(IntPtr.Zero, after, className, null)) != IntPtr.Zero)
            {
                if (VisibleBounds(after) is not { } rectangle)
                    continue;
                handles.Add(after);
                bounds.Add(rectangle);
            }
        }

        if (handles.Count == 0)
            return IntPtr.Zero;
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        bool foregroundKnown = foreground != IntPtr.Zero;
        Rectangle activeScreen = foregroundKnown
            ? Screen.FromHandle(foreground).Bounds
            : Rectangle.Empty;
        int index = SelectTaskbarIndex(bounds, activeScreen, foregroundKnown);
        return index >= 0 ? handles[index] : IntPtr.Zero;
    }

    internal static int SelectTaskbarIndex(IReadOnlyList<Rectangle> taskbars,
        Rectangle activeScreen, bool foregroundKnown = true)
    {
        for (int index = 0; index < taskbars.Count; index++)
        {
            if (taskbars[index].IntersectsWith(activeScreen))
                return index;
        }
        return foregroundKnown ? -1 : 0;
    }

    private static Rectangle? VisibleBounds(IntPtr window) =>
        window != IntPtr.Zero && IsWindowVisible(window) && NativeMethods.GetWindowRect(window, out var rect)
        && rect.Right > rect.Left && rect.Bottom > rect.Top
            ? Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom)
            : null;

    private static bool IsFullScreen(Rectangle screen, IntPtr shell)
    {
        IntPtr window = NativeMethods.GetForegroundWindow();
        if (window == shell || window == GetShellWindow() || VisibleBounds(window) is not { } bounds)
            return false;

        if (bounds.Left > screen.Left + 2 || bounds.Top > screen.Top + 2
            || bounds.Right < screen.Right - 2 || bounds.Bottom < screen.Bottom - 2)
            return false;

        var name = new char[32];
        int length = GetClassName(window, name, name.Length);
        string className = new(name, 0, length);
        return className is not ("WorkerW" or "Progman");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint(int x, int y)
    {
        public int X = x;
        public int Y = y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize(int width, int height)
    {
        public int Width = width;
        public int Height = height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BlendFunction
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string? windowName);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetDpiForWindow(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter,
        int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr GetShellWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetClassName(IntPtr window, [Out] char[] className, int size);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr GetDC(IntPtr window);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ReleaseDC(IntPtr window, IntPtr dc);

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc,
        ref NativePoint destination, ref NativeSize size, IntPtr sourceDc,
        ref NativePoint source, int colorKey, ref BlendFunction blend, uint flags);

    [DllImport("gdi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfoHeader header,
        uint usage, out IntPtr bits, IntPtr section, uint offset);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr handle);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr dc);
}

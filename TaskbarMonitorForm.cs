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
    private TaskbarDisplaySettings _displaySettings;
    private TaskbarLayouts? _layouts;
    private uint _layoutDpi;
    private TaskbarMetrics? _lastMetrics;
    private TaskbarMetrics? _renderedMetrics;
    private Rectangle _renderedBounds;
    private TaskbarLayout? _renderedLayout;
    private TaskbarPosition? _positioned;
    private long _hideSince = -1;
    private bool _forceRender = true;
    private bool _drawFailed;

    internal TaskbarMonitorForm(TaskbarFontSettings fontSettings, TaskbarDisplaySettings displaySettings)
    {
        _fontSettings = fontSettings;
        _displaySettings = displaySettings;
        Text = "EcranLCD — Bandeau système";
        AccessibleName = Text;
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnHandleDestroyed(EventArgs e)
    {
        _positioned = null;
        _forceRender = true;
        base.OnHandleDestroyed(e);
    }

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
        RefreshLayout();
    }

    internal void SetDisplay(TaskbarDisplaySettings displaySettings)
    {
        _displaySettings = displaySettings;
        RefreshLayout();
    }

    private void RefreshLayout()
    {
        _layoutDpi = 0;
        UpdateDisplay(_lastMetrics, Environment.TickCount64);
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
        Rectangle screen = Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty;
        if (Visible && !screen.Contains(_renderedBounds))
        {
            _forceRender = true;
            Hide();
        }

        if (ReadPrimaryTaskbar(screen) is not { } area || IsFullScreen(screen, area.Handle))
        {
            HideAfterGrace(now);
            return;
        }

        if (_layoutDpi != area.Dpi)
        {
            _layouts = CreateLayouts(_fontSettings, _displaySettings, area.Dpi);
            _layoutDpi = area.Dpi;
        }

        TaskbarLayout? layout = SelectLayout(_layouts!, _displaySettings.Mode, area.Space.Width);
        if (layout is null)
        {
            HideAfterGrace(now);
            return;
        }

        _hideSince = -1;
        var bounds = new Rectangle(area.Space.Right - layout.Width, area.Space.Top, layout.Width, area.Space.Height);
        TaskbarMetrics? fresh = metrics is not null && now - metrics.SampledAt <= MaximumSampleAgeMs
            ? metrics
            : null;
        var position = new TaskbarPosition(area.Handle, bounds, area.Dpi);
        // La barre des tâches peut repasser devant le bandeau sans changer de géométrie.
        if (position.NeedsUpdate(_positioned, Visible) || IsBehind(Handle, area.Handle))
        {
            if (!Visible)
                Show();
            const uint NoActivatePosition = 0x0010;
            const uint ShowWindow = 0x0040;
            if (!SetWindowPos(Handle, new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height,
                    NoActivatePosition | ShowWindow))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            _positioned = position;
        }
        if (_forceRender || !Equals(_renderedMetrics, fresh) || _renderedBounds != bounds
            || _renderedLayout != layout)
        {
            RenderLayer(bounds, fresh, layout);
            _renderedMetrics = fresh;
            _renderedBounds = bounds;
            _renderedLayout = layout;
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

    internal readonly record struct TaskbarArea(IntPtr Handle, Rectangle Space, uint Dpi);

    internal readonly record struct TaskbarPosition(IntPtr Taskbar, Rectangle Bounds, uint Dpi)
    {
        internal bool NeedsUpdate(TaskbarPosition? previous, bool visible) => !visible || this != previous;
    }

    internal static bool IsBehind(IntPtr window, IntPtr other)
    {
        const uint PreviousWindow = 3;
        // L'ordre peut changer pendant le parcours : la limite évite une boucle sans fin.
        for (int i = 0; i < 1_000 && window != IntPtr.Zero; i++)
        {
            window = GetWindow(window, PreviousWindow);
            if (window != IntPtr.Zero && window == other)
                return true;
        }
        return false;
    }

    internal static TaskbarArea? ReadPrimaryTaskbar() =>
        ReadPrimaryTaskbar(Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty);

    private static TaskbarArea? ReadPrimaryTaskbar(Rectangle screen)
    {
        IntPtr shell = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
        if (VisibleBounds(shell) is not { } taskbar || !taskbar.IntersectsWith(screen))
            return null;

        Rectangle? buttons = VisibleBounds(FindWindowEx(shell, IntPtr.Zero, "ReBarWindow32", null));
        Rectangle? notification = VisibleBounds(FindWindowEx(shell, IntPtr.Zero, "TrayNotifyWnd", null));
        uint dpi = GetDpiForWindow(shell);
        return new TaskbarArea(shell, GetAvailableSpace(taskbar, buttons, notification, screen), dpi == 0 ? 96 : dpi);
    }

    internal static TaskbarLayout? SelectLayout(TaskbarLayouts layouts, TaskbarDisplayMode mode, int availableWidth)
    {
        TaskbarLayout preferred = mode == TaskbarDisplayMode.Compact ? layouts.Compact : layouts.Normal;
        if (Fits(preferred))
            return preferred;
        if (mode == TaskbarDisplayMode.Automatic
            && Fits(layouts.Compact))
            return layouts.Compact;
        return mode == TaskbarDisplayMode.Normal ? null : layouts.Priority.FirstOrDefault(Fits);

        bool Fits(TaskbarLayout candidate) => candidate.Width > 0 && candidate.Width <= availableWidth;
    }

    internal static Rectangle GetAvailableSpace(Rectangle taskbar, Rectangle? buttons,
        Rectangle? notification, Rectangle screen)
    {
        const int gap = 4;
        Rectangle visibleBar = Rectangle.Intersect(taskbar, screen);
        if (taskbar.Width < taskbar.Height)
            return Rectangle.Empty;

        int visibleDepth = visibleBar.Height;
        int barDepth = taskbar.Height;
        if (visibleDepth < Math.Max(12, barDepth / 2))
            return Rectangle.Empty;

        // Rester avant la zone de notification, dans les limites de l'écran principal.
        int right = Math.Min(notification?.Left ?? visibleBar.Right, visibleBar.Right) - gap;
        int left = Math.Max(visibleBar.Left, (buttons?.Right ?? visibleBar.Left) + gap);
        return right > left ? Rectangle.FromLTRB(left, visibleBar.Top, right, visibleBar.Bottom) : Rectangle.Empty;
    }

    internal readonly record struct TaskbarColumn(TaskbarMeasure Top, TaskbarMeasure? Bottom,
        float Left, float ValueX, float Right)
    {
        internal bool CenterTotal => Top == TaskbarMeasure.DailyTraffic && Bottom is null;
    }

    internal sealed record TaskbarLayout(IReadOnlyList<TaskbarColumn> Columns, int Width,
        float FontSizePixels, bool Compact, int MeasureCount);

    internal sealed record TaskbarLayouts(TaskbarLayout Normal, TaskbarLayout Compact, TaskbarLayout[] Priority);

    private static readonly TaskbarMetrics WidthSample = new(0, 999.99 * 1024 * 1024, 999.99 * 1024 * 1024,
        100, 100, 999L << 30, 100, 999L << 40)
    {
        CpuPackageTemperature = 125,
        GpuCoreTemperature = 125,
        GpuHotspotTemperature = 125,
        SsdTemperature = 125,
        CpuClockMhz = 9999,
        GpuClockMhz = 9999,
        CpuWatts = 999,
        GpuWatts = 999,
        MemoryPercent = 100,
        VramBytes = 999L << 30,
        VramPercent = 100,
        DiskReadRate = 9999.99 * 1024 * 1024,
        DiskWriteRate = 9999.99 * 1024 * 1024,
        SystemDriveFreeBytes = 99999L << 30,
        SystemDriveFreePercent = 100,
        PumpRpm = 9999,
        CaseFanRpm = 9999,
        GpuFanRpm = 9999,
        LatencyMs = 999.9,
        PacketLossPercent = 100,
        WifiSignalPercent = 100,
        AudioVolumePercent = 100,
        AudioMuted = false,
    };

    internal static TaskbarLayouts CreateLayouts(TaskbarFontSettings fontSettings, TaskbarDisplaySettings display,
        uint dpi = 96)
    {
        TaskbarMeasure[] selected = display.Measures.Where(option => option.Visible)
            .Select(option => option.Measure).ToArray();
        TaskbarMeasure[] priority = display.Measures.Where(option => option.Visible && option.Priority)
            .Select(option => option.Measure).ToArray();
        var (normal, _) = CreateLayoutVariants(fontSettings, selected, [], compact: false, dpi);
        var (compact, reduced) = CreateLayoutVariants(fontSettings, selected, priority, compact: true, dpi);
        return new TaskbarLayouts(normal, compact, reduced);
    }

    private static (TaskbarLayout Full, TaskbarLayout[] Reduced) CreateLayoutVariants(TaskbarFontSettings fontSettings,
        TaskbarMeasure[] selected, TaskbarMeasure[] priority, bool compact, uint dpi)
    {
        float pointSize = compact ? Math.Max(TaskbarMonitorSettings.MinFontSizePoints, fontSettings.SizePoints * 0.85f)
            : fontSettings.SizePoints;
        float pixels = GetFontSizePixels(fontSettings with { SizePoints = pointSize }, dpi);
        float scale = pixels / 12;
        float inset = (compact ? 2 : 3) * scale;
        float gap = (compact ? 2 : 4) * scale;
        using var bitmap = new Bitmap(1, 1);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var font = new Font(fontSettings.FamilyName, pixels, FontStyle.Bold, GraphicsUnit.Pixel);
        using StringFormat format = CreateTextFormat();
        var widths = selected.ToDictionary(measure => measure, Measure);
        TaskbarLayout full = Build(selected);
        // Si tout est prioritaire, le premier essai correspond déjà au bandeau complet.
        int count = Math.Min(priority.Length, Math.Max(0, selected.Length - 1));
        var reduced = new TaskbarLayout[count];
        for (int i = 0; i < reduced.Length; i++)
            reduced[i] = Build(priority.AsSpan(0, count - i));
        return (full, reduced);

        (float Label, float Value) Measure(TaskbarMeasure measure)
        {
            var (label, _, value) = GetReading(measure, WidthSample, compact);
            return (graphics.MeasureString(label, font, PointF.Empty, format).Width,
                graphics.MeasureString(value, font, PointF.Empty, format).Width);
        }

        TaskbarLayout Build(ReadOnlySpan<TaskbarMeasure> measures)
        {
            var columns = new List<TaskbarColumn>();
            float x = 0;
            for (int i = 0; i < measures.Length; i += 2)
            {
                TaskbarMeasure top = measures[i];
                TaskbarMeasure? bottom = i + 1 < measures.Length ? measures[i + 1] : null;
                var column = new TaskbarColumn(top, bottom, x + inset, 0, 0);
                var (labelWidth, valueWidth) = widths[top];
                float minimum = compact ? 0 : MinimumWidth(top) * scale;
                if (bottom is { } second)
                {
                    var (secondLabel, secondValue) = widths[second];
                    labelWidth = Math.Max(labelWidth, secondLabel);
                    valueWidth = Math.Max(valueWidth, secondValue);
                    if (!compact)
                        minimum = Math.Max(minimum, MinimumWidth(second) * scale);
                }

                float contentWidth = column.CenterTotal
                    ? Math.Max(labelWidth, valueWidth)
                    : labelWidth + gap + valueWidth;
                float end = x + Math.Max(minimum, contentWidth + 2 * inset + 1);
                columns.Add(column with { ValueX = column.Left + labelWidth + gap, Right = end - inset });
                x = end;
            }

            return new TaskbarLayout(columns, (int)Math.Ceiling(x), pixels, compact, measures.Length);
        }
    }

    private static int MinimumWidth(TaskbarMeasure measure) => measure switch
    {
        TaskbarMeasure.Upload or TaskbarMeasure.Download => 100,
        TaskbarMeasure.Cpu or TaskbarMeasure.Memory => 90,
        TaskbarMeasure.Gpu or TaskbarMeasure.Disk => 80,
        TaskbarMeasure.DailyTraffic => 85,
        _ => 0,
    };

    internal static float GetFontSizePixels(TaskbarFontSettings fontSettings, uint dpi) =>
        fontSettings.SizePoints * (dpi == 0 ? 96u : dpi) / 72f;

    private static StringFormat CreateTextFormat() => new(StringFormat.GenericTypographic)
    {
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap,
        Trimming = StringTrimming.EllipsisCharacter,
    };

    internal static (string Label, Color Color, string Value) GetReading(TaskbarMeasure measure,
        TaskbarMetrics? values, bool compact) => measure switch
        {
            TaskbarMeasure.Upload => ("↑:", UploadColor, FormatRate(values?.Up, compact)),
            TaskbarMeasure.Download => ("↓:", DownloadColor, FormatRate(values?.Down, compact)),
            TaskbarMeasure.Cpu => ("CPU:", CpuColor, FormatPercent(values?.Cpu)),
            TaskbarMeasure.Memory => ("MEM:", PastelPurple, FormatBytes(values?.MemoryBytes, false, compact)),
            TaskbarMeasure.Gpu => ("GPU:", GpuColor, FormatPercent(values?.Gpu)),
            TaskbarMeasure.Disk => ("HDD:", PastelPurple, FormatPercent(values?.Disk)),
            TaskbarMeasure.DailyTraffic => (compact ? "TOTAL:" : TotalTrafficLabel, TotalColor,
                FormatBytes(values?.DailyBytes, true, compact)),
            TaskbarMeasure.CpuTemperature => ("CPU °C:", CpuColor,
                FormatTemperature(values?.CpuPackageTemperature)),
            TaskbarMeasure.GpuTemperature => ("GPU °C:", GpuColor,
                FormatTemperature(values?.GpuCoreTemperature)),
            TaskbarMeasure.GpuHotspot => ("HOT:", GpuColor, FormatTemperature(values?.GpuHotspotTemperature)),
            TaskbarMeasure.SsdTemperature => ("SSD °C:", PastelPurple, FormatTemperature(values?.SsdTemperature)),
            TaskbarMeasure.CpuClock => ("CPU GHz:", CpuColor, FormatGhz(values?.CpuClockMhz, compact)),
            TaskbarMeasure.GpuClock => ("GPU GHz:", GpuColor, FormatGhz(values?.GpuClockMhz, compact)),
            TaskbarMeasure.CpuPower => ("CPU W:", CpuColor, FormatNumber(values?.CpuWatts, "0", "W")),
            TaskbarMeasure.GpuPower => ("GPU W:", GpuColor, FormatNumber(values?.GpuWatts, "0", "W")),
            TaskbarMeasure.MemoryPercent => ("MEM %:", PastelPurple, FormatPercent(values?.MemoryPercent)),
            TaskbarMeasure.VramBytes => ("VRAM:", GpuColor, FormatGigabytes(values?.VramBytes, compact)),
            TaskbarMeasure.VramPercent => ("VRAM %:", GpuColor, FormatPercent(values?.VramPercent)),
            TaskbarMeasure.DiskRead => ("LECT.:", PastelPurple, FormatRate(values?.DiskReadRate, compact)),
            TaskbarMeasure.DiskWrite => ("ÉCRIT.:", PastelPurple, FormatRate(values?.DiskWriteRate, compact)),
            TaskbarMeasure.SystemDriveFreeBytes => ("LIBRE:", PastelPurple,
                FormatGigabytes(values?.SystemDriveFreeBytes, compact)),
            TaskbarMeasure.SystemDriveFreePercent => ("LIBRE %:", PastelPurple,
                FormatPercent(values?.SystemDriveFreePercent)),
            TaskbarMeasure.PumpSpeed => ("POMPE:", CpuColor, FormatNumber(values?.PumpRpm, "0", "tr/min")),
            TaskbarMeasure.CaseFanSpeed => ("BOÎT.:", PastelPurple, FormatNumber(values?.CaseFanRpm, "0", "tr/min")),
            TaskbarMeasure.GpuFanSpeed => ("VENT. GPU:", GpuColor, FormatNumber(values?.GpuFanRpm, "0", "tr/min")),
            TaskbarMeasure.Latency => ("PING:", DownloadColor,
                FormatNumber(values?.LatencyMs, compact ? "0" : "0.0", "ms")),
            TaskbarMeasure.PacketLoss => ("PERTES:", DownloadColor, FormatPercent(values?.PacketLossPercent)),
            TaskbarMeasure.WifiSignal => ("WI-FI:", DownloadColor, FormatPercent(values?.WifiSignalPercent)),
            TaskbarMeasure.AudioVolume => ("VOL.:", TotalColor, FormatPercent(values?.AudioVolumePercent)),
            TaskbarMeasure.AudioMuted => ("MUET:", TotalColor,
                values?.AudioMuted switch { true => "Oui", false => "Non", null => "—" }),
            _ => throw new ArgumentOutOfRangeException(nameof(measure)),
        };

    internal static void DrawMetrics(Graphics graphics, int height, TaskbarMetrics? values,
        string fontFamily, TaskbarLayout layout)
    {
        graphics.Clear(Color.Transparent);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        int row = height / 2;
        using var font = new Font(fontFamily, layout.FontSizePixels, FontStyle.Bold, GraphicsUnit.Pixel);
        using StringFormat format = CreateTextFormat();
        using StringFormat centered = CreateTextFormat();
        centered.Alignment = StringAlignment.Center;
        using var textBrush = new SolidBrush(TextColor);

        foreach (TaskbarColumn column in layout.Columns)
        {
            if (column.CenterTotal)
            {
                var (label, color, value) = GetReading(column.Top, values, layout.Compact);
                using var brush = new SolidBrush(color);
                float width = column.Right - column.Left;
                graphics.DrawString(label, font, brush,
                    new RectangleF(column.Left, 0, width, row), centered);
                graphics.DrawString(value, font, textBrush,
                    new RectangleF(column.Left, row, width, row), centered);
                continue;
            }

            DrawReading(column.Top, column, 0);
            if (column.Bottom is { } bottom)
                DrawReading(bottom, column, row);
        }

        void DrawReading(TaskbarMeasure measure, TaskbarColumn column, int y)
        {
            var (label, color, value) = GetReading(measure, values, layout.Compact);
            using var brush = new SolidBrush(color);
            graphics.DrawString(label, font, brush,
                new RectangleF(column.Left, y, column.ValueX - column.Left, row), format);
            graphics.DrawString(value, font, textBrush,
                new RectangleF(column.ValueX, y, column.Right - column.ValueX, row), format);
        }
    }

    private void RenderLayer(Rectangle bounds, TaskbarMetrics? metrics, TaskbarLayout layout)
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
                DrawMetrics(graphics, bounds.Height, metrics, _fontSettings.FamilyName, layout);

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

    internal static string FormatRate(double? value, bool compact = false) =>
        FormatNumber(value / (1024 * 1024), compact ? "0.0" : "0.00", "MB/s");

    private static string FormatTemperature(double? value) =>
        value is > 0 and <= 125 ? FormatNumber(value, "0", "°C") : "—";

    private static string FormatGhz(double? mhz, bool compact) =>
        FormatNumber(mhz / 1000, compact ? "0.0" : "0.00", "GHz");

    private static string FormatGigabytes(double? bytes, bool compact) =>
        FormatNumber(bytes / (1L << 30), compact ? "0.0" : "0.00", "Go");

    private static string FormatNumber(double? value, string format, string unit) =>
        value is >= 0 and < double.PositiveInfinity
            ? value.Value.ToString(format, CultureInfo.InvariantCulture) + " " + unit
            : "—";

    internal static string FormatMemoryBytes(long? value) => FormatBytes(value, spaceBeforeUnit: false);

    internal static string FormatDailyBytes(long? value) => FormatBytes(value, spaceBeforeUnit: true);

    private static string FormatBytes(long? value, bool spaceBeforeUnit, bool compact = false)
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

        return scaled.ToString(compact ? "0.0" : "0.00", CultureInfo.InvariantCulture)
            + (spaceBeforeUnit ? " " : "") + unit;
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
    private static extern IntPtr GetWindow(IntPtr window, uint command);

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

using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO.Pipes;
using System.IO.Ports;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Computer = LibreHardwareMonitor.Hardware.Computer;
using HardwareType = LibreHardwareMonitor.Hardware.HardwareType;
using IHardware = LibreHardwareMonitor.Hardware.IHardware;
using ISensor = LibreHardwareMonitor.Hardware.ISensor;
using SensorType = LibreHardwareMonitor.Hardware.SensorType;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace EcranLCD;

// Palette et style des tableaux. Quatre thèmes complets, interchangeables à chaud.
internal sealed class Theme
{
    internal static readonly Theme Classique = new(
        "Classique", 12f, Color.FromArgb(9, 13, 24), 216,
        Color.FromArgb(34, 211, 238), 70, 1f,
        Color.FromArgb(148, 163, 184), Color.FromArgb(248, 250, 252), Color.FromArgb(226, 232, 240),
        Color.FromArgb(34, 211, 238), Color.FromArgb(251, 191, 36),
        Color.FromArgb(52, 211, 153), Color.FromArgb(96, 165, 250), Color.FromArgb(167, 139, 250),
        Color.FromArgb(244, 114, 182), Color.FromArgb(52, 211, 153),
        Color.FromArgb(226, 232, 240), 26);

    internal static readonly Theme Neon = new(
        "Néon", 3f, Color.FromArgb(20, 4, 30), 228,
        Color.FromArgb(255, 0, 200), 150, 1.5f,
        Color.FromArgb(196, 160, 214), Color.FromArgb(255, 240, 255), Color.FromArgb(245, 230, 250),
        Color.FromArgb(255, 0, 200), Color.FromArgb(0, 255, 220),
        Color.FromArgb(180, 80, 255), Color.FromArgb(255, 80, 220), Color.FromArgb(120, 180, 255),
        Color.FromArgb(0, 255, 220), Color.FromArgb(0, 255, 180),
        Color.FromArgb(255, 0, 200), 22);

    internal static readonly Theme NeonRose = new(
        "Néon rose", 8f, Color.FromArgb(14, 6, 24), 230,
        Color.FromArgb(255, 0, 170), 150, 1.5f,
        Color.FromArgb(214, 170, 226), Color.FromArgb(255, 240, 252), Color.FromArgb(248, 226, 246),
        Color.FromArgb(255, 0, 170), Color.FromArgb(0, 170, 255),
        Color.FromArgb(170, 90, 255), Color.FromArgb(255, 80, 200), Color.FromArgb(80, 160, 255),
        Color.FromArgb(190, 90, 255), Color.FromArgb(0, 200, 255),
        Color.FromArgb(110, 30, 130), 28);

    internal static readonly Theme Hologramme = new(
        "Hologramme", 20f, Color.FromArgb(240, 248, 255), 228,
        Color.FromArgb(40, 90, 140), 100, 1f,
        Color.FromArgb(70, 95, 120), Color.FromArgb(15, 30, 45), Color.FromArgb(25, 45, 65),
        Color.FromArgb(0, 120, 200), Color.FromArgb(230, 120, 0),
        Color.FromArgb(0, 150, 110), Color.FromArgb(30, 100, 220), Color.FromArgb(130, 60, 200),
        Color.FromArgb(0, 150, 160), Color.FromArgb(0, 150, 110),
        Color.FromArgb(30, 60, 90), 30);

    internal static readonly Theme[] All = { Classique, Neon, NeonRose, Hologramme };

    private static Theme _current = Classique;

    internal static Theme Current
    {
        get => _current;
        set => _current = value;
    }

    internal static Theme Find(string? name) =>
        All.FirstOrDefault(theme => string.Equals(theme.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? Classique;

    private Theme(string name, float cornerRadius, Color panelColor, int panelAlpha, Color border,
        int borderAlpha, float borderWidth, Color header, Color primary, Color value,
        Color accent1, Color accent2, Color accent3, Color cpu, Color ram, Color gpu, Color disk,
        Color grid, int gridAlpha)
    {
        Name = name;
        CornerRadius = cornerRadius;
        PanelColor = panelColor;
        PanelAlpha = panelAlpha;
        Border = border;
        BorderAlpha = borderAlpha;
        BorderWidth = borderWidth;
        Header = header;
        PrimaryText = primary;
        ValueText = value;
        Accent1 = accent1;
        Accent2 = accent2;
        Accent3 = accent3;
        Cpu = cpu;
        Ram = ram;
        Gpu = gpu;
        Disk = disk;
        Grid = grid;
        GridAlpha = gridAlpha;
    }

    internal string Name { get; }
    internal float CornerRadius { get; }
    internal Color PanelColor { get; }
    internal int PanelAlpha { get; }
    internal Color Border { get; }
    internal int BorderAlpha { get; }
    internal float BorderWidth { get; }
    internal Color Header { get; }
    internal Color PrimaryText { get; }
    internal Color ValueText { get; }
    internal Color Accent1 { get; }
    internal Color Accent2 { get; }
    internal Color Accent3 { get; }
    internal Color Cpu { get; }
    internal Color Ram { get; }
    internal Color Gpu { get; }
    internal Color Disk { get; }
    internal Color Grid { get; }
    internal int GridAlpha { get; }
}

// Ressources GDI+ partagées : polices fixes et pinceaux/stylos recréés
// uniquement au changement de thème (évite des dizaines d'allocations par trame).
internal static partial class Ui
{
    internal static readonly Font Small = new("Segoe UI", 9f, FontStyle.Regular);
    internal static readonly Font Scale = new("Segoe UI", 9.5f, FontStyle.Regular);
    internal static readonly Font Regular = new("Segoe UI", 10.5f, FontStyle.Regular);
    internal static readonly Font Regular11 = new("Segoe UI", 11f, FontStyle.Regular);
    internal static readonly Font Regular12 = new("Segoe UI", 12f, FontStyle.Regular);
    internal static readonly Font Value11_5 = new("Segoe UI", 11.5f, FontStyle.Regular);
    internal static readonly Font Bold10_5 = new("Segoe UI", 10.5f, FontStyle.Bold);
    internal static readonly Font Value12 = new("Segoe UI", 12f, FontStyle.Bold);
    internal static readonly Font Value12_5 = new("Segoe UI", 12.5f, FontStyle.Bold);
    internal static readonly Font Value15 = new("Segoe UI", 15f, FontStyle.Bold);

    private static Theme? _theme;
    private static SolidBrush _header = null!, _primary = null!, _value = null!,
        _accent2 = null!, _accent3 = null!, _cpu = null!, _ram = null!, _disk = null!, _gpu = null!,
        _scale = null!, _empty = null!, _track = null!,
        _panel = null!, _mutable = null!, _mutableAlt = null!;
    private static Pen _border = null!, _grid = null!, _flat = null!,
        _cpuPen = null!, _ramPen = null!, _diskPen = null!, _gpuPen = null!;

    internal static SolidBrush Header => Brush(ref _header, t => t.Header);
    internal static SolidBrush Primary => Brush(ref _primary, t => t.PrimaryText);
    internal static SolidBrush Value => Brush(ref _value, t => t.ValueText);
    internal static SolidBrush Accent2 => Brush(ref _accent2, t => t.Accent2);
    internal static SolidBrush Accent3 => Brush(ref _accent3, t => t.Accent3);
    internal static SolidBrush Cpu => Brush(ref _cpu, t => t.Cpu);
    internal static SolidBrush Ram => Brush(ref _ram, t => t.Ram);
    internal static SolidBrush Disk => Brush(ref _disk, t => t.Disk);
    internal static SolidBrush Gpu => Brush(ref _gpu, t => t.Gpu);
    internal static SolidBrush ScaleBrush => Brush(ref _scale, t => Color.FromArgb(150, t.Header));
    internal static SolidBrush Empty => Brush(ref _empty, t => Color.FromArgb(110, t.Header));
    internal static SolidBrush Track => Brush(ref _track, t => Color.FromArgb(40, t.Header));
    internal static SolidBrush Panel => Brush(ref _panel, PanelColor);

    private static Color PanelColor(Theme theme) =>
        Color.FromArgb(Program.ApplyPanelTransparency(theme.PanelAlpha), theme.PanelColor);

    // Pinceau dont la couleur est changée avant chaque usage (dégradés dynamiques).
    internal static SolidBrush Mutable => Brush(ref _mutable, t => t.Header);

    // Second pinceau « mutable » : permet deux couleurs différentes dans un même dessin.
    internal static SolidBrush MutableAlt => Brush(ref _mutableAlt, t => t.Header);

    internal static Pen BorderPen
    {
        get { Ensure(); return _border; }
    }

    internal static Pen GridPen
    {
        get { Ensure(); return _grid; }
    }

    internal static Pen FlatPen
    {
        get { Ensure(); return _flat; }
    }

    internal static Pen CpuPen => ThemePen(ref _cpuPen, t => t.Cpu);
    internal static Pen RamPen => ThemePen(ref _ramPen, t => t.Ram);
    internal static Pen DiskPen => ThemePen(ref _diskPen, t => t.Disk);
    internal static Pen GpuPen => ThemePen(ref _gpuPen, t => t.Gpu);

    // Bouton de dialogue lisible sur fond sombre (en mode sombre de Windows, le rendu
    // système garde sinon un texte noir sur fond sombre).
    internal static Button DialogButton(string text, DialogResult result, Size size) => new DialogActionButton
    {
        Text = text,
        DialogResult = result,
        Size = size,
        FlatStyle = FlatStyle.Flat,
        UseVisualStyleBackColor = false,
        BackColor = ButtonBackground,
        ForeColor = TextColor,
    };

    internal static Label SectionLabel(string text, int y) => new()
    {
        Text = text,
        Location = new Point(16, y),
        AutoSize = true,
        ForeColor = Color.FromArgb(251, 191, 36),
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
    };

    private static Pen ThemePen(ref Pen target, Func<Theme, Color> color)
    {
        Ensure();
        if (target.Color != color(_theme!))
            target.Color = color(_theme!);
        return target;
    }

    private static SolidBrush Brush(ref SolidBrush target, Func<Theme, Color> color)
    {
        Ensure();
        if (target.Color != color(_theme!))
            target.Color = color(_theme!);
        return target;
    }

    private static void Ensure()
    {
        if (ReferenceEquals(_theme, Theme.Current))
            return;

        _theme = Theme.Current;
        Theme t = _theme;

        (_header as IDisposable)?.Dispose();
        (_primary as IDisposable)?.Dispose();
        (_value as IDisposable)?.Dispose();
        (_accent2 as IDisposable)?.Dispose();
        (_accent3 as IDisposable)?.Dispose();
        (_cpu as IDisposable)?.Dispose();
        (_ram as IDisposable)?.Dispose();
        (_disk as IDisposable)?.Dispose();
        (_gpu as IDisposable)?.Dispose();
        (_scale as IDisposable)?.Dispose();
        (_empty as IDisposable)?.Dispose();
        (_track as IDisposable)?.Dispose();
        (_panel as IDisposable)?.Dispose();
        (_mutable as IDisposable)?.Dispose();
        (_mutableAlt as IDisposable)?.Dispose();
        _border?.Dispose();
        _grid?.Dispose();
        _flat?.Dispose();
        _cpuPen?.Dispose();
        _ramPen?.Dispose();
        _diskPen?.Dispose();
        _gpuPen?.Dispose();

        _header = new SolidBrush(t.Header);
        _primary = new SolidBrush(t.PrimaryText);
        _value = new SolidBrush(t.ValueText);
        _accent2 = new SolidBrush(t.Accent2);
        _accent3 = new SolidBrush(t.Accent3);
        _cpu = new SolidBrush(t.Cpu);
        _ram = new SolidBrush(t.Ram);
        _disk = new SolidBrush(t.Disk);
        _gpu = new SolidBrush(t.Gpu);
        _scale = new SolidBrush(Color.FromArgb(150, t.Header));
        _empty = new SolidBrush(Color.FromArgb(110, t.Header));
        _track = new SolidBrush(Color.FromArgb(40, t.Header));
        _panel = new SolidBrush(PanelColor(t));
        _mutable = new SolidBrush(t.Header);
        _mutableAlt = new SolidBrush(t.Header);
        _border = new Pen(Color.FromArgb(t.BorderAlpha, t.Border), t.BorderWidth);
        _grid = new Pen(Color.FromArgb(t.GridAlpha, t.Grid), 1f);
        _flat = new Pen(Color.FromArgb(80, t.Header), 1.5f);
        _cpuPen = new Pen(t.Cpu, 2f) { LineJoin = LineJoin.Round };
        _ramPen = new Pen(t.Ram, 2f) { LineJoin = LineJoin.Round };
        _diskPen = new Pen(t.Disk, 2f) { LineJoin = LineJoin.Round };
        _gpuPen = new Pen(t.Gpu, 2f) { LineJoin = LineJoin.Round };
    }
}

// Affiche une image JPEG sur l'écran LCD 360x960 du boîtier (USB série VID 33C3),
// avec l'espace des disques superposé en haut et une icône de notification.
//
// Protocole réel, relevé sur l'application d'origine :
//   ouverture 9600 8N1 + DTR, F0 A5 5A 0F (l'écran renvoie son n° de série),
//   AA BB 64 CC DD (mode affichage), puis JPEG baseline brut en continu.
internal static partial class Program
{
    internal const int PanelWidth = 360;
    internal const int PanelHeight = 960;

    // Sérialise les compositions qui lisent la disposition globale. L'aperçu de la
    // fenêtre de réglages modifie temporairement cette disposition : le rendu LCD
    // ne doit jamais la voir à moitié modifiée.
    internal static readonly object LayoutGate = new();

    internal static readonly byte[] InitQuery = [0xF0, 0xA5, 0x5A, 0x0F];
    internal static readonly byte[] InitDisplay = [0xAA, 0xBB, 0x64, 0xCC, 0xDD];

    internal readonly record struct DriveSnapshot(string Letter, string Label, long Total, long Free)
    {
        public long Used => Total - Free;
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            // Ces branches ne référencent aucun composant matériel. Elles sont
            // résolues avant Run(), dont le JIT peut charger LibreHardwareMonitor.
            if (args.Contains("--firewall-rules"))
                return RunFirewallRulesHelper();
            if (args.Contains("--fps-capture"))
                return RunFpsCaptureHelper(args);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.SetColorMode(SystemColorMode.Dark);
            if (FirewallBlock.IsElevated())
                InstallationSecurity.EnsureTrustedForElevation();
            return Run(args);
        }
        catch (Exception ex)
        {
            Ui.ShowMessage(ex.Message, "EcranLCD", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static int RunFirewallRulesHelper()
    {
        try
        {
            InstallationSecurity.EnsureTrustedForElevation();
            string exe = Environment.ProcessPath
                ?? throw new InvalidOperationException("Chemin de l'exécutable introuvable.");
            FirewallBlock.CreateRules(exe);
            if (FirewallBlock.RulesPresent(exe) != true)
                throw new InvalidOperationException("Les règles de pare-feu ne sont pas actives après leur création.");
            return 0;
        }
        catch (Exception ex)
        {
            WriteLog("pare-feu : " + ex.Message);
            return 1;
        }
    }

    private static int RunFpsCaptureHelper(string[] args)
    {
        try
        {
            InstallationSecurity.EnsureTrustedForElevation();
            int index = Array.IndexOf(args, "--fps-capture");
            string pipeName = index + 1 < args.Length ? args[index + 1] : "";
            int parentPid = index + 2 < args.Length
                && int.TryParse(args[index + 2], NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out int parsed)
                ? parsed
                : 0;
            long parentStartTicks = index + 3 < args.Length
                && long.TryParse(args[index + 3], NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out long parsedStart)
                ? parsedStart
                : 0;
            return FpsCapture.Run(pipeName, parentPid, parentStartTicks);
        }
        catch (Exception ex)
        {
            WriteLog("FPS : " + ex.Message);
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        PreloadHardwareLib();

        string? imagePath = null;
        string? portArg = null;
        bool install = false;
        bool uninstall = false;
        int quality = 92;
        double? intervalSeconds = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--install":
                    install = true;
                    break;
                case "--uninstall":
                    uninstall = true;
                    break;
                case "--port" when i + 1 < args.Length:
                    portArg = args[++i];
                    break;
                case "--quality" when i + 1 < args.Length:
                    quality = int.Parse(args[++i], CultureInfo.InvariantCulture);
                    break;
                case "--interval" when i + 1 < args.Length:
                    intervalSeconds = double.Parse(args[++i], CultureInfo.InvariantCulture);
                    break;
                default:
                    if (!args[i].StartsWith("--", StringComparison.Ordinal))
                        imagePath ??= args[i];
                    break;
            }
        }

        if (install)
        {
            InstallStartup(imagePath);
            SaveStartupEnabled(true);
            return 0;
        }

        if (uninstall)
        {
            UninstallStartup();
            SaveStartupEnabled(false);
            return 0;
        }

        // Aperçu hors écran : enregistre la composition en PNG (mise au point).
        if (args.Contains("--preview"))
        {
            LoadRenderSettings();
            string target = Environment.GetEnvironmentVariable("ECRANLCD_PREVIEW_PATH")
                is { Length: > 0 } custom
                ? custom
                : Path.Combine(Path.GetTempPath(), "EcranLCD-preview.png");
            string previewPath = imagePath ?? LoadImagePath() ?? ResolveDefaultImage();
            using Bitmap panel = LoadPanelImage(previewPath, LoadImageCrop(previewPath));
            DriveSnapshot[] drives = ReadDrives();

            var traffic = new TrafficSampler();
            using var system = new SystemSampler();
            using var cores = new CpuCoreSampler();
            if (Environment.GetEnvironmentVariable("ECRANLCD_PREVIEW") == "1")
            {
                var random = new Random(7);
                for (int i = 0; i < 60; i++)
                {
                    traffic.Push(
                        380_000 + 320_000 * Math.Sin(i / 9.0) + random.Next(-45_000, 45_000),
                        70_000 + 45_000 * Math.Cos(i / 5.0) + random.Next(-9_000, 9_000));
                    system.Push(
                        28 + 22 * Math.Sin(i / 7.0) + random.Next(-4, 5),
                        58 + 8 * Math.Cos(i / 11.0) + random.Next(-2, 3),
                        12 + 10 * Math.Sin(i / 4.0) + random.Next(-3, 4),
                        30 + 25 * Math.Sin(i / 6.0) + random.Next(-5, 6));
                    FpsSampler.Simulate(60 + 60 * Math.Abs(Math.Sin(i / 9.0)) + random.Next(-5, 6));

                    var loads = new double[cores.CoreCount];
                    for (int core = 0; core < loads.Length; core++)
                    {
                        double phase = core * 0.65 + i / 6.0;
                        double wave = 18 + 52 * Math.Pow(Math.Abs(Math.Sin(phase)), 1.4);
                        double burst = 34 * Math.Max(0, Math.Sin(i / 13.0 + core * 1.7))
                            * ((core + i) % 6 == 0 ? 1.0 : 0.25);
                        loads[core] = Math.Clamp(wave + burst + random.Next(-6, 7), 0, 100);
                    }
                    cores.Push(loads);
                }
            }
            else
            {
                traffic.Sample();
                system.Sample();
                cores.Sample();
            }

            // Le fond est composé après la simulation : le mode performance y est déjà actif.
            using Bitmap baseFrame = ComposeBase(panel, drives);

            ThermalInfo.Sample(force: true);
            NetworkAdvancedInfo.RefreshForDiagnostics();
            AudioInfo.RefreshNow();
            using Bitmap frame = ComposeFrameBitmap(baseFrame, drives.Length, traffic, system,
                cores, BuildSleepStatus(LoadSleepMinutes(), LoadSleepTarget(), LoadSleepWindow(), false));
            frame.Save(target, ImageFormat.Png);
            if (Environment.GetEnvironmentVariable("ECRANLCD_PREVIEW_NOOPEN") != "1")
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return 0;
        }

        // Banc d'essai interne (mise au point des performances).
        if (args.Contains("--bench"))
        {
            LoadRenderSettings();
            RunBench(imagePath, quality);
            return 0;
        }

        // Diagnostic de l'éclairage ARGB : liste les appareils et zones pilotés nativement.
        if (args.Contains("--argb-dump"))
        {
            string target = Path.Combine(Path.GetTempPath(), "EcranLCD-argb.txt");
            var report = new StringBuilder();
            try
            {
                using var board = PolychromeUsbController.Open();
                report.AppendLine("Carte mère : " + PolychromeUsbController.DisplayName + " (HID 26CE:01A2)");
                report.AppendLine(CultureInfo.InvariantCulture,
                    $"  RGSwap=0x{board.RgSwapMask:X2} zones={board.Zones.Count}");
                foreach (PolychromeUsbController.Zone zone in board.Zones)
                    report.AppendLine(CultureInfo.InvariantCulture,
                        $"  zone {zone.Type} {zone.Name} : {zone.LedCount} LED(s), RGSwap={zone.RgSwap}");
                RgbColor? current = board.TryReadCurrentColor();
                report.AppendLine("  couleur lue : " + (current?.ToString() ?? "inconnue"));
            }
            catch (Exception ex)
            {
                report.AppendLine("Carte mère : ERREUR " + ex.GetType().Name + " : " + ex.Message);
            }
            try
            {
                using var gpu = AsrockGpuController.Open();
                report.AppendLine("GPU : " + AsrockGpuController.DisplayName + " (I2C 0x36 via ADL)");
                foreach ((int channel, int leds) in gpu.Channels)
                    report.AppendLine(CultureInfo.InvariantCulture,
                        $"  canal {channel} {AsrockGpuProtocol.ChannelName(channel)} : {leds} LED(s)");
            }
            catch (Exception ex)
            {
                report.AppendLine("GPU : ERREUR " + ex.GetType().Name + " : " + ex.Message);
            }
            File.WriteAllText(target, report.ToString());
            return 0;
        }

        if (args.Any(arg => arg is "--argb-off" or "--argb-on" or "--argb-color" or "--argb-zone" or "--disk-light")
            && IsDefaultProfile(LoadProfileName()))
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "EcranLCD-argb.txt"),
                "ERREUR : le profil « Par défaut » est en lecture seule. Activez un profil personnalisé.");
            return 1;
        }

        // Diagnostic : coupe ou rétablit l'éclairage ARGB (même code que le menu).
        if (args.Contains("--argb-off") || args.Contains("--argb-on"))
        {
            string target = Path.Combine(Path.GetTempPath(), "EcranLCD-argb.txt");
            bool off = args.Contains("--argb-off");
            try
            {
                string message;
                if (off)
                {
                    message = "OK : " + ArgbLighting.TurnOff();
                }
                else
                {
                    ArgbLighting.TurnOn();
                    message = "OK : éclairage rétabli.";
                }
                Program.SaveArgbOff(off);
                File.WriteAllText(target, message);
                return 0;
            }
            catch (Exception ex)
            {
                File.WriteAllText(target, "ERREUR : " + ex.Message);
                return 1;
            }
        }

        // Diagnostic : change la couleur ARGB (format #RRGGBB, même code que le menu).
        if (args.Contains("--argb-color"))
        {
            string target = Path.Combine(Path.GetTempPath(), "EcranLCD-argb.txt");
            int index = Array.IndexOf(args, "--argb-color");
            string value = index + 1 < args.Length ? args[index + 1] : "";
            try
            {
                if (value.Length != 7 || value[0] != '#'
                    || !int.TryParse(value[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                        out int packed))
                    throw new ArgbException("Couleur attendue au format #RRGGBB.");

                var color = Color.FromArgb((packed >> 16) & 0xFF, (packed >> 8) & 0xFF, packed & 0xFF);
                string message = "OK : " + ArgbLighting.SetColor(color);
                Program.SaveArgbOff(false);
                Program.SaveArgbColor(packed);
                Program.ClearArgbZoneColors();
                File.WriteAllText(target, message);
                return 0;
            }
            catch (Exception ex)
            {
                File.WriteAllText(target, "ERREUR : " + ex.Message);
                return 1;
            }
        }

        // Diagnostic : change la couleur d'une seule zone ARGB
        // (ex. : --argb-zone board:2 #FF0000 ou --argb-zone gpu:6 #00FF00).
        if (args.Contains("--argb-zone"))
        {
            string target = Path.Combine(Path.GetTempPath(), "EcranLCD-argb.txt");
            int index = Array.IndexOf(args, "--argb-zone");
            string zoneId = index + 1 < args.Length ? args[index + 1] : "";
            string value = index + 2 < args.Length ? args[index + 2] : "";
            try
            {
                if (!ArgbZone.TryParse(zoneId, out ArgbZone zone))
                    throw new ArgbException("Zone attendue au format board:N ou gpu:N.");
                if (value.Length != 7 || value[0] != '#'
                    || !int.TryParse(value[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                        out int packed))
                    throw new ArgbException("Couleur attendue au format #RRGGBB.");

                var color = Color.FromArgb((packed >> 16) & 0xFF, (packed >> 8) & 0xFF, packed & 0xFF);
                string message = "OK : " + ArgbLighting.SetZoneColor(zone.Id, color);
                Program.SaveArgbOff(false);
                Program.SaveArgbZoneColor(zone.Id, packed);
                File.WriteAllText(target, message);
                return 0;
            }
            catch (Exception ex)
            {
                File.WriteAllText(target, "ERREUR : " + ex.Message);
                return 1;
            }
        }

        // Diagnostic du voyant disque, sans modifier le réglage mémorisé.
        if (args.Contains("--disk-light"))
        {
            string target = Path.Combine(Path.GetTempPath(), "EcranLCD-argb.txt");
            try
            {
                string? error = null;
                if (!ArgbZone.TryParse(Program.LoadDiskLightZone(), out ArgbZone zone))
                    throw new ArgbException("Zone ARGB introuvable pour le voyant disque.");
                using var light = new ArgbLighting.DiskLight(zone);
                light.Error += message => error = message;
                light.Start();
                int duration = int.TryParse(Environment.GetEnvironmentVariable("ECRANLCD_DISK_LIGHT_MS"),
                    NumberStyles.Integer, CultureInfo.InvariantCulture, out int milliseconds)
                    ? Math.Clamp(milliseconds, 1000, 120000)
                    : 15000;
                Thread.Sleep(duration);
                light.Stop(true);
                if (error is not null)
                    throw new ArgbException(error);
                File.WriteAllText(target, "OK : voyant disque terminé, couleurs de la zone restaurées.");
                return 0;
            }
            catch (Exception ex)
            {
                File.WriteAllText(target, "ERREUR : " + ex.Message);
                return 1;
            }
        }

        using var mutex = new Mutex(true, @"Local\EcranLCD", out bool firstInstance);
        if (!firstInstance && args.Contains("--after-restart"))
            firstInstance = WaitForSingleInstance(mutex, TimeSpan.FromSeconds(15));
        if (!firstInstance)
            return 0;

        TaskbarMonitorSettings.MigrateLegacyTraffic();
        bool defaultProfile = IsDefaultProfile(LoadProfileName());
        if (defaultProfile)
            ResetSettingsToDefaults();
        ScreenRotation.Screen[] screens = LoadRenderSettings();

        // Le profil d'origine utilise toujours l'image à côté de l'exécutable.
        // Les autres profils conservent la priorité de l'argument de commande.
        string defaultImage = ResolveDefaultImage();
        string image = defaultImage;
        if (!defaultProfile)
        {
            image = imagePath is null ? LoadImagePath() ?? defaultImage : Path.GetFullPath(imagePath);
            if (!File.Exists(image))
                image = defaultImage;
        }
        double interval = NormalizeRefreshInterval(
            (defaultProfile ? null : intervalSeconds) ?? LoadRefreshInterval());

        Application.Run(new TrayContext(image, portArg, quality, interval, screens));
        return 0;
    }

    private static ScreenRotation.Screen[] LoadRenderSettings()
    {
        Alignment = LoadPanelAlignment();
        VisiblePanels = LoadVisiblePanels();
        AutoHeightPanels = LoadAutoHeightPanels();
        CpuCoresColumns = LoadCpuCoresColumns();
        PanelWidthPercent = LoadPanelWidthPercent();
        PanelTransparency = LoadPanelTransparency();
        PanelOrder = LoadPanelOrder();
        GameLayout = LoadGameLayout();
        PerformanceMode = LoadPerformanceMode();
        Theme.Current = Theme.Find(LoadThemeName());
        ScreenRotation.Screen[] screens = LoadScreens(DesktopLayout);
        PanelLayout first = screens[0].Layout;
        PublishLayout(first.Order, first.Visible, first.AutoHeight, first.CpuCoresColumns, first.Alignment, () =>
        {
            PanelWidthPercent = first.WidthPercent;
            PanelTransparency = first.Transparency;
        });
        return screens;
    }

    internal static Icon LoadIcon(string resourceName)
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        // Clone : l'icône système est partagée et ne doit pas être libérée avec l'application.
        return stream is null
            ? (Icon)SystemIcons.Application.Clone()
            : new Icon(stream, SystemInformation.SmallIconSize);
    }

    // Hors publication mono-fichier, LibreHardwareMonitorLib.dll est copié à côté de
    // l'exécutable sans figurer dans le fichier de dépendances : on le charge à la main.
    private static void PreloadHardwareLib()
    {
        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "LibreHardwareMonitorLib.dll");
            if (File.Exists(path))
                Assembly.LoadFrom(path);
        }
        catch
        {
            // le chargement normal reste tenté ensuite
        }
    }

    // Joint un thread avec un délai borné : true s'il est terminé ou n'a jamais démarré.
    internal static readonly TimeSpan ThreadJoinTimeout = TimeSpan.FromSeconds(3);

    internal static bool JoinThread(Thread? thread, TimeSpan timeout)
    {
        if (thread is null)
            return true;
        if (thread == Thread.CurrentThread)
            return false;
        if ((thread.ThreadState & System.Threading.ThreadState.Unstarted) != 0)
            return true;
        try
        {
            return thread.Join(timeout);
        }
        catch (ThreadStateException)
        {
            return true;
        }
    }

    private static readonly object LogGate = new();

    // Les tests le redirigent pour ne pas écrire dans le journal de l'utilisateur.
    internal static string LogDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EcranLCD");

    // Journal minimal : une ligne par nouvelle erreur, dans %LOCALAPPDATA%\EcranLCD.
    internal static void WriteLog(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            WriteLogToFile(Path.Combine(LogDirectory, "ecranlcd.log"), message);
        }
        catch
        {
            // le journal ne doit jamais perturber l'affichage
        }
    }

    internal static void WriteLogToFile(string file, string message)
    {
        lock (LogGate)
        {
            try
            {
                if (File.Exists(file) && new FileInfo(file).Length > 512 * 1024)
                    File.Delete(file);
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                File.AppendAllText(file, timestamp + "  " + message + Environment.NewLine);
            }
            catch
            {
                // le journal ne doit jamais perturber l'affichage
            }
        }
    }

    // Isole les libérations : une erreur ne doit pas empêcher les suivantes.
    internal static void RunCleanup(Action action, string component)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            WriteLog(component + " (nettoyage) : " + ex.Message);
        }
    }

    // Charge l'image et la ramène au format exact de l'écran (360x960).
    // Sans cadrage mémorisé : recadrage centré. Sinon la zone choisie est appliquée.
    internal static Bitmap LoadPanelImage(string path, ImageCrop? crop = null)
    {
        using var source = Image.FromFile(path);
        var bitmap = new Bitmap(PanelWidth, PanelHeight, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.Black);

        if (crop is { IsValid: true } selection)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;

            var wanted = new RectangleF(
                (float)(selection.Left * source.Width),
                (float)(selection.Top * source.Height),
                (float)((selection.Right - selection.Left) * source.Width),
                (float)((selection.Bottom - selection.Top) * source.Height));
            RectangleF visible = RectangleF.Intersect(wanted,
                new RectangleF(0, 0, source.Width, source.Height));

            if (visible.Width > 0 && visible.Height > 0)
            {
                var target = new RectangleF(
                    (visible.X - wanted.X) / wanted.Width * PanelWidth,
                    (visible.Y - wanted.Y) / wanted.Height * PanelHeight,
                    visible.Width / wanted.Width * PanelWidth,
                    visible.Height / wanted.Height * PanelHeight);
                g.DrawImage(source, target, visible, GraphicsUnit.Pixel);
            }
        }
        else if (source.Width == PanelWidth && source.Height == PanelHeight)
        {
            // Rectangle explicite : DrawImageUnscaled respecte le DPI du fichier
            // (un JPEG en 300 dpi serait dessiné en 115x307 au lieu de 360x960).
            g.DrawImage(source, new Rectangle(0, 0, PanelWidth, PanelHeight),
                0, 0, source.Width, source.Height, GraphicsUnit.Pixel);
        }
        else
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;

            double scale = Math.Max((double)PanelWidth / source.Width, (double)PanelHeight / source.Height);
            int w = (int)Math.Round(source.Width * scale);
            int h = (int)Math.Round(source.Height * scale);
            g.DrawImage(source, new Rectangle((PanelWidth - w) / 2, (PanelHeight - h) / 2, w, h));
        }

        return bitmap;
    }

    internal static Bitmap CreateBlackBitmap()
    {
        var bitmap = new Bitmap(PanelWidth, PanelHeight, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.Black);
        return bitmap;
    }

    internal static byte[] CreateBlackJpeg()
    {
        using Bitmap bitmap = CreateBlackBitmap();
        return EncodeJpeg(bitmap, 80);
    }

    // Superpose le tableau des disques et le graphique réseau en haut de l'image.
    // Le fond (image + disques) est calculé une fois puis réutilisé à chaque seconde.
    internal static Bitmap ComposeBase(Bitmap panel, DriveSnapshot[] drives, PanelLayout? layout = null)
    {
        lock (LayoutGate)
        {
            PanelLayout? previous = _renderLayout;
            _renderLayout = layout ?? previous ?? ResolveLayout(PerformanceLayout);
            try
            {
                return ComposeBaseCore(panel, drives);
            }
            finally
            {
                _renderLayout = previous;
            }
        }
    }

    private static Bitmap ComposeBaseCore(Bitmap panel, DriveSnapshot[] drives)
    {
        var frame = new Bitmap(PanelWidth, PanelHeight, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(frame);
        try
        {
            BeginFrameMetrics(g, drives.Length);
            g.DrawImage(panel, new Rectangle(0, 0, PanelWidth, PanelHeight),
                0, 0, panel.Width, panel.Height, GraphicsUnit.Pixel);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            GraphicsState? widthState = BeginPanelWidthTransform(g);
            try
            {
                if (IsVisible(PanelKind.Disks))
                    DrawDiskPanel(g, drives, DiskTop(g, drives.Length));
            }
            finally
            {
                EndPanelWidthTransform(g, widthState);
            }
            return frame;
        }
        finally
        {
            EndFrameMetrics();
        }
    }

    internal static Bitmap ComposeFrameBitmap(Bitmap baseFrame, int driveCount,
        TrafficSampler? traffic, SystemSampler? system, CpuCoreSampler? cores, SleepStatus sleep,
        PanelLayout? layout = null)
    {
        var frame = new Bitmap(PanelWidth, PanelHeight, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(frame);
        DrawFrame(g, baseFrame, driveCount, traffic, system, cores, sleep, layout);
        return frame;
    }

    // Dessine la trame complète dans un Graphics existant (réutilisé par le moteur de rendu).
    internal static void DrawFrame(Graphics g, Bitmap baseFrame, int driveCount,
        TrafficSampler? traffic, SystemSampler? system, CpuCoreSampler? cores, SleepStatus sleep,
        PanelLayout? layout = null, long? dailyTrafficBytes = null)
    {
        lock (LayoutGate)
        {
            PanelLayout? previous = _renderLayout;
            _renderLayout = layout ?? previous ?? ResolveLayout(PerformanceLayout);
            try
            {
                DrawFrameCore(g, baseFrame, driveCount, traffic, system, cores, sleep, dailyTrafficBytes);
            }
            finally
            {
                _renderLayout = previous;
            }
        }
    }

    private static void DrawFrameCore(Graphics g, Bitmap baseFrame, int driveCount,
        TrafficSampler? traffic, SystemSampler? system, CpuCoreSampler? cores, SleepStatus sleep,
        long? dailyTrafficBytes)
    {
        try
        {
            BeginFrameMetrics(g, driveCount);
            g.DrawImage(baseFrame, new Rectangle(0, 0, PanelWidth, PanelHeight),
                0, 0, baseFrame.Width, baseFrame.Height, GraphicsUnit.Pixel);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // Le panneau des disques est déjà dessiné : on ajoute les tableaux visibles.
            GraphicsState? widthState = BeginPanelWidthTransform(g);
            try
            {
                if (IsVisible(PanelKind.Performance))
                    DrawPerformancePanel(g, PanelTopOf(g, driveCount, PanelKind.Performance));
                if (IsVisible(PanelKind.Clock))
                    DrawClockPanel(g, DateTime.Now, PanelTopOf(g, driveCount, PanelKind.Clock), driveCount);
                if (IsVisible(PanelKind.Network))
                    DrawTrafficPanel(g, traffic, TrafficTop(g, driveCount), driveCount);
                if (IsVisible(PanelKind.Fps))
                    DrawFpsPanel(g, FpsTop(g, driveCount), driveCount);
                if (IsVisible(PanelKind.System))
                    DrawSystemPanel(g, system, SystemTop(g, driveCount), driveCount);
                if (IsVisible(PanelKind.Temperature))
                    DrawTemperaturePanel(g, TemperatureTop(g, driveCount));
                if (IsVisible(PanelKind.Frequencies))
                    DrawFrequencyPanel(g, PanelTopOf(g, driveCount, PanelKind.Frequencies));
                if (IsVisible(PanelKind.Sleep))
                    DrawSleepPanel(g, sleep, PanelTopOf(g, driveCount, PanelKind.Sleep));
                if (IsVisible(PanelKind.Hardware))
                    DrawHardwarePanel(g, PanelTopOf(g, driveCount, PanelKind.Hardware));
                if (IsVisible(PanelKind.Processes))
                    DrawProcessPanel(g, PanelTopOf(g, driveCount, PanelKind.Processes));
                if (IsVisible(PanelKind.CpuCores))
                    DrawCpuCoresPanel(g, cores, PanelTopOf(g, driveCount, PanelKind.CpuCores));
                if (IsVisible(PanelKind.Fans))
                    DrawFansPanel(g, PanelTopOf(g, driveCount, PanelKind.Fans));
                if (IsVisible(PanelKind.Power))
                    DrawPowerPanel(g, PanelTopOf(g, driveCount, PanelKind.Power));
                if (IsVisible(PanelKind.GpuAdvanced))
                    DrawGpuAdvancedPanel(g, PanelTopOf(g, driveCount, PanelKind.GpuAdvanced));
                if (IsVisible(PanelKind.Storage))
                    DrawStoragePanel(g, PanelTopOf(g, driveCount, PanelKind.Storage));
                if (IsVisible(PanelKind.Memory))
                    DrawMemoryPanel(g, PanelTopOf(g, driveCount, PanelKind.Memory));
                if (IsVisible(PanelKind.NetworkAdvanced))
                    DrawNetworkAdvancedPanel(g, PanelTopOf(g, driveCount, PanelKind.NetworkAdvanced));
                if (IsVisible(PanelKind.DailyTraffic))
                    DrawDailyTrafficPanel(g, dailyTrafficBytes, PanelTopOf(g, driveCount, PanelKind.DailyTraffic));
                if (IsVisible(PanelKind.Audio))
                    DrawAudioPanel(g, PanelTopOf(g, driveCount, PanelKind.Audio));
            }
            finally
            {
                EndPanelWidthTransform(g, widthState);
            }

            // Alarme de surchauffe : toujours visible, même si le tableau est masqué.
            if (ThermalInfo.Overheat is { } overheat)
                DrawOverheatBanner(g, overheat);
        }
        finally
        {
            EndFrameMetrics();
        }
    }

    private static readonly Font AlarmTitleFont = new("Segoe UI", 22f, FontStyle.Bold);
    private static readonly Font AlarmValueFont = new("Segoe UI", 16f, FontStyle.Bold);
    private static readonly Font AlarmTextFont = new("Segoe UI", 11.5f, FontStyle.Regular);
    private static readonly SolidBrush LowSpaceBrush = new(Color.FromArgb(239, 68, 68));

    // Bandeau rouge d'alerte quand un composant dépasse le seuil d'alarme pendant 5 s.
    private static void DrawOverheatBanner(Graphics g, ThermalInfo.OverheatInfo overheat)
    {
        var panel = new RectangleF(12, 360, PanelWidth - 24, 200);
        using (GraphicsPath path = RoundedRect(panel, 16f))
        {
            using (var fill = new SolidBrush(Color.FromArgb(230, 127, 29, 29)))
                g.FillPath(fill, path);
            using var border = new Pen(Color.FromArgb(255, 252, 165, 165), 2.5f);
            g.DrawPath(border, path);
        }

        using var center = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        g.DrawString("SURCHAUFFE", AlarmTitleFont, Brushes.White,
            new RectangleF(panel.X, panel.Y + 18, panel.Width, 46), center);
        g.DrawString(overheat.Component + " : "
                + overheat.Temperature.ToString("0", CultureInfo.InvariantCulture) + " °C",
            AlarmValueFont, Brushes.White,
            new RectangleF(panel.X, panel.Y + 70, panel.Width, 34), center);
        g.DrawString("Éteignez l'ordinateur", AlarmTextFont, Brushes.White,
            new RectangleF(panel.X, panel.Y + 116, panel.Width, 26), center);
        g.DrawString("Température supérieure à " + overheat.Threshold + " °C", AlarmTextFont, Brushes.White,
            new RectangleF(panel.X, panel.Y + 146, panel.Width, 26), center);

        using var frame = new Pen(Color.FromArgb(255, 220, 38, 38), 6f);
        g.DrawRectangle(frame, 3, 3, PanelWidth - 7, PanelHeight - 7);
    }

    // Mesure le coût des étapes de composition (diagnostic : EcranLCD.exe --bench).
    private static void RunBench(string? imagePath, int quality)
    {
        var report = new List<string>();
        try
        {
            string path = imagePath ?? LoadImagePath() ?? ResolveDefaultImage();
            using Bitmap panel = LoadPanelImage(path);
            DriveSnapshot[] drives = ReadDrives();
            var traffic = new TrafficSampler();
            using var system = new SystemSampler();
            using var cores = new CpuCoreSampler();
            var random = new Random(7);
            for (int i = 0; i < 60; i++)
            {
                traffic.Push(380_000 + 320_000 * Math.Sin(i / 9.0) + random.Next(-45_000, 45_000),
                    70_000 + 45_000 * Math.Cos(i / 5.0) + random.Next(-9_000, 9_000));
                system.Push(28 + 22 * Math.Sin(i / 7.0) + random.Next(-4, 5),
                    58 + 8 * Math.Cos(i / 11.0) + random.Next(-2, 3),
                    12 + 10 * Math.Sin(i / 4.0) + random.Next(-3, 4),
                    30 + 25 * Math.Sin(i / 6.0) + random.Next(-5, 6));
            }

            ThermalInfo.Sample(force: true);
            var sleep = new SleepStatus(true, true, false, 1800, 3600, SleepTarget.Both);

            string Measure(string label, int iterations, Action action)
            {
                action();
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < iterations; i++)
                    action();
                sw.Stop();
                return $"{label,-34} {sw.Elapsed.TotalMilliseconds / iterations,7:0.00} ms";
            }

            using Bitmap baseFrame = ComposeBase(panel, drives);
            using Bitmap frame = ComposeFrameBitmap(baseFrame, drives.Length, traffic, system, cores, sleep);
            byte[] jpeg = EncodeJpeg(frame, quality);
            report.Add("JPEG : " + jpeg.Length + " octets, " + drives.Length + " disques");
            report.Add(Measure("ComposeBase", 30, () => ComposeBase(panel, drives).Dispose()));
            report.Add(Measure("ComposeFrameBitmap", 30,
                () => ComposeFrameBitmap(baseFrame, drives.Length, traffic, system, cores, sleep).Dispose()));
            report.Add(Measure("EncodeJpeg", 30, () => EncodeJpeg(frame, quality)));
            report.Add("--- échantillonnage ---");
            report.Add(Measure("ThermalInfo.Sample (forcé)", 5, () => ThermalInfo.Sample(force: true)));
            report.Add(Measure("SystemSampler.Sample", 10, () => system.Sample()));
            report.Add(Measure("TrafficSampler.Sample", 10, () => traffic.Sample()));

            // Coût d'un cycle de relevé (une fois par seconde en fonctionnement).
            report.Add("capteurs : " + string.Join(", ",
                ThermalInfo.Rows.Select(row => row.Label + " " + row.Value.ToString("0.0", CultureInfo.InvariantCulture)))
                + " | CPU " + ThermalInfo.CpuClockMhz.ToString("0", CultureInfo.InvariantCulture) + " MHz"
                + " | GPU " + ThermalInfo.GpuLoadPercent.ToString("0.0", CultureInfo.InvariantCulture) + " %");

            var computer = new Computer { IsCpuEnabled = true, IsGpuEnabled = true, IsStorageEnabled = true };
            try
            {
                computer.Open();
                foreach (IHardware hardware in computer.Hardware)
                {
                    hardware.Update();
                    report.Add(Measure("LHM " + hardware.HardwareType + " Update", 10, () => hardware.Update()));
                    foreach (IHardware sub in hardware.SubHardware)
                        report.Add(Measure("  LHM sous-" + sub.HardwareType + " Update", 10, () => sub.Update()));
                }
            }
            finally
            {
                Program.RunCleanup(computer.Close, "bench LHM");
            }
        }
        catch (Exception ex)
        {
            report.Add("ERREUR : " + ex);
        }

        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "EcranLCD-bench.txt"), report);
    }

    internal const float PanelLeft = 8f;
    internal const float PanelWidthPx = 344f;
    internal const float PanelTop = 6f;
    internal const float PanelGap = 8f;
    private const float PanelBottom = 6f;
    // Hauteur utile de l'écran pour la pile des tableaux.
    internal const float StackAvailableHeight = PanelHeight - PanelTop - PanelBottom;
    private const float TemperaturePanelHeight = 108f;
    private const float SleepPanelHeight = 64f;
    private const float HardwarePanelHeight = 116f;
    private const float ProcessesPanelHeight = 104f;
    private const float FansPanelHeight = 91f;
    private const float PowerPanelHeight = 104f;
    private const float GpuAdvancedPanelHeight = 132f;
    private const float StoragePanelHeight = 100f;
    private const float MemoryPanelHeight = 96f;
    private const float NetworkAdvancedPanelHeight = 96f;
    private const float DailyTrafficPanelHeight = 60f;
    private const float AudioPanelHeight = 78f;
    internal const float DiskPadTop = 10f;
    internal const float DiskHeaderHeight = 20f;
    internal const float DiskRowHeight = 30f;
    internal const float DiskPadBottom = 8f;

    internal enum PanelAlignment
    {
        Top,
        Bottom,
    }

    [Flags]
    internal enum PanelKind
    {
        None = 0,
        Clock = 1,
        Disks = 2,
        Network = 4,
        System = 8,
        Temperature = 16,
        Sleep = 32,
        Hardware = 64,
        Fps = 128,
        Performance = 256,
        Processes = 512,
        CpuCores = 1024,
        Fans = 2048,
        Power = 4096,
        GpuAdvanced = 8192,
        Storage = 16384,
        Memory = 32768,
        NetworkAdvanced = 65536,
        Audio = 131072,
        DailyTraffic = 262144,
        Frequencies = 524288,
        All = Clock | Disks | Network | System | Temperature | Sleep | Hardware | Fps | Processes
            | Fans | Power | GpuAdvanced | Storage | Memory | NetworkAdvanced | Audio | DailyTraffic
            | Frequencies,
    }

    [Flags]
    internal enum SleepTarget
    {
        None = 0,
        Case = 1,
        Computer = 2,
        Both = Case | Computer,
    }

    internal enum SleepWindow
    {
        Always,
        Night,
    }

    // Tableaux affichés au premier lancement : les nouveaux tableaux de capteurs
    // restent décochés pour ne pas dépasser la hauteur de l'écran.
    internal const PanelKind DefaultVisiblePanels =
        PanelKind.Clock | PanelKind.Disks | PanelKind.Network | PanelKind.System
        | PanelKind.Temperature | PanelKind.Sleep | PanelKind.Hardware | PanelKind.Processes;

    private static readonly PanelKind[] DefaultPanelOrder =
    {
        PanelKind.Performance, PanelKind.Clock, PanelKind.Disks, PanelKind.Network,
        PanelKind.Fps, PanelKind.System, PanelKind.Processes, PanelKind.Temperature,
        PanelKind.Frequencies,
        PanelKind.Sleep, PanelKind.Hardware, PanelKind.Fans, PanelKind.Power,
        PanelKind.GpuAdvanced, PanelKind.Storage, PanelKind.Memory, PanelKind.NetworkAdvanced,
        PanelKind.Audio, PanelKind.DailyTraffic, PanelKind.CpuCores,
    };

    private static PanelKind[] _panelOrder = DefaultPanelOrder;

    // Ordre d'affichage des tableaux (modifiable dans la fenêtre de disposition).
    internal static PanelKind[] PanelOrder
    {
        get => _renderLayout?.Order ?? _panelOrder;
        set => _panelOrder = value;
    }

    // Ordre par défaut, sans les tableaux automatiques (bandeau performance, FPS).
    internal static IEnumerable<PanelKind> EditablePanelOrder =>
        DefaultPanelOrder.Where(kind =>
            kind != PanelKind.Performance && kind != PanelKind.Fps);

    internal static IEnumerable<PanelKind> DefaultGamePanelOrder => DefaultPanelOrder;

    internal sealed record PanelLayout(PanelKind[] Order, PanelKind Visible, PanelKind AutoHeight,
        int CpuCoresColumns, PanelAlignment Alignment, int WidthPercent, int Transparency);

    [ThreadStatic]
    private static PanelLayout? _renderLayout;

    private static volatile PanelLayout? _gameLayout;

    internal static PanelLayout? GameLayout
    {
        get => _gameLayout;
        set => _gameLayout = value;
    }

    internal static PanelLayout DesktopLayout => new(_panelOrder, _visiblePanels, _autoHeightPanels,
        _cpuCoresColumns, _alignment, _panelWidthPercent, _panelTransparency);

    internal const PanelKind DefaultGamePanels =
        PanelKind.Performance | PanelKind.Fps | PanelKind.System | PanelKind.Temperature;

    internal static PanelLayout ResolveLayout(bool playing, PanelLayout? desktopScreen = null)
    {
        if (!playing)
            return desktopScreen ?? DesktopLayout;
        return _gameLayout ?? DesktopLayout with { Visible = LegacyGamePanels };
    }

    private static PanelKind LegacyGamePanels =>
        (_visiblePanels & PanelKind.CpuCores) != 0 ? PanelKind.CpuCores : DefaultGamePanels;

    // État de la mise en veille, transmis au rendu du 6e tableau.
    internal readonly record struct SleepStatus(bool Enabled, bool InWindow, bool Sleeping,
        int RemainingSeconds, int TotalSeconds, SleepTarget Target);

    private static PanelAlignment _alignment = PanelAlignment.Top;
    private static PanelKind _visiblePanels = DefaultVisiblePanels;

    internal static PanelAlignment Alignment
    {
        get => _renderLayout?.Alignment ?? _alignment;
        set => _alignment = value;
    }

    internal static PanelKind VisiblePanels
    {
        get => _visiblePanels;
        set => _visiblePanels = NormalizeVisiblePanels(value);
    }

    private static PanelKind _autoHeightPanels = DefaultAutoHeightPanels;

    // Tableaux dont la hauteur s'étire automatiquement pour remplir l'écran.
    internal static PanelKind AutoHeightPanels
    {
        get => _renderLayout?.AutoHeight ?? _autoHeightPanels;
        set => _autoHeightPanels = value & DefaultAutoHeightPanels;
    }

    // Disposition du tableau « Processeurs logiques » : 1 colonne (20 lignes)
    // ou 2 colonnes (10 lignes).
    internal const int MinCpuCoresColumns = 1;
    internal const int MaxCpuCoresColumns = 2;
    private static int _cpuCoresColumns = MinCpuCoresColumns;

    internal static int CpuCoresColumns
    {
        get => _renderLayout?.CpuCoresColumns ?? _cpuCoresColumns;
        set => _cpuCoresColumns = Math.Clamp(value, MinCpuCoresColumns, MaxCpuCoresColumns);
    }

    // Largeur horizontale des tableaux et de leur contenu, centrée sur l'écran.
    // 100 % conserve la disposition d'origine, sans toucher à l'image de fond.
    internal const int MinPanelWidthPercent = 70;
    internal const int MaxPanelWidthPercent = 100;
    private static int _panelWidthPercent = MaxPanelWidthPercent;

    internal static int PanelWidthPercent
    {
        get => _renderLayout?.WidthPercent ?? _panelWidthPercent;
        set => _panelWidthPercent = Math.Clamp(value, MinPanelWidthPercent, MaxPanelWidthPercent);
    }

    // Transparence appliquée aux seuls fonds des tableaux. 0 % conserve l'alpha
    // du thème ; 50 % les rend totalement transparents, sans toucher à l'image.
    internal const int MinPanelTransparency = 0;
    internal const int MaxPanelTransparency = 50;
    private static int _panelTransparency;

    internal static int PanelTransparency
    {
        get => _renderLayout?.Transparency ?? _panelTransparency;
        set => _panelTransparency = Math.Clamp(value, MinPanelTransparency, MaxPanelTransparency);
    }

    internal static int ApplyPanelTransparency(int alpha)
    {
        double opacity = (MaxPanelTransparency - PanelTransparency) / (double)MaxPanelTransparency;
        return (int)Math.Round(Math.Clamp(alpha, 0, 255) * opacity);
    }

    // Publie une disposition complète sous LayoutGate. Les réglages associés,
    // comme l'intervalle et le recalcul du fond, sont exécutés dans le même verrou.
    internal static void PublishLayout(PanelKind[] order, PanelKind visiblePanels,
        PanelKind autoHeightPanels, int cpuCoresColumns, PanelAlignment alignment,
        Action associatedSettings)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(associatedSettings);
        lock (LayoutGate)
        {
            PanelOrder = order;
            VisiblePanels = visiblePanels;
            AutoHeightPanels = autoHeightPanels;
            CpuCoresColumns = cpuCoresColumns;
            Alignment = alignment;
            associatedSettings();
        }
    }

    private static volatile bool _performanceMode = true;

    // Autorise la disposition En jeu pendant une partie.
    internal static bool PerformanceMode
    {
        get => _performanceMode;
        set => _performanceMode = value;
    }

    // La capture FPS lit la disposition réellement active. L'aperçu ne change
    // que la disposition du thread qui dessine la trame.
    internal static PanelKind EffectivePanels =>
        _renderLayout?.Visible ?? (PerformanceLayout ? _gameLayout?.Visible ?? LegacyGamePanels : _visiblePanels);

    // Tableau effectivement affiché : retenu dans la configuration courante.
    private static bool IsVisible(PanelKind kind) => (EffectivePanels & kind) != 0;

    // Le tableau « Processeurs logiques » est exclusif : sélectionné, il remplace
    // tous les autres tableaux de la pile.
    internal static PanelKind NormalizeVisiblePanels(PanelKind panels) =>
        (panels & PanelKind.CpuCores) != 0 ? PanelKind.CpuCores : panels;

    private static float DiskPanelHeight(int driveCount) =>
        DiskPadTop + DiskHeaderHeight + driveCount * DiskRowHeight + DiskPadBottom;

    // --- Horloge -------------------------------------------------------------

    private const float ClockTargetWidth = 180f;
    internal const float ClockMinHeight = 44f;
    private static Font? _clockFont;
    private static Font? _clockFontFit;
    private static float _clockFitHeight = -1;

    // Police dimensionnée pour que « 00:00 » mesure environ ClockTargetWidth pixels.
    private static Font ClockFont()
    {
        if (_clockFont is not null)
            return _clockFont;

        using var probe = new Font("Segoe UI", 100f, FontStyle.Regular, GraphicsUnit.Point);
        using var canvas = new Bitmap(1, 1);
        using var g = Graphics.FromImage(canvas);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        SizeF size = g.MeasureString("00:00", probe, PointF.Empty, StringFormat.GenericTypographic);
        float points = Math.Clamp(100f * ClockTargetWidth / size.Width, 24f, 130f);
        _clockFont = new Font("Segoe UI", points, FontStyle.Regular, GraphicsUnit.Point);
        return _clockFont;
    }

    // Police réduite quand le panneau de l'horloge est raccourci pour laisser
    // la place aux autres tableaux (la hauteur de police suit linéairement la taille).
    private static Font ClockFontFor(Graphics g, float panelHeight)
    {
        Font natural = ClockFont();
        float wanted = panelHeight - 16f;
        if (PanelWidthPercent < MaxPanelWidthPercent)
            wanted = Math.Min(wanted,
                natural.GetHeight(g) * (PanelWidthPx - 16f) * PanelWidthScale / ClockTargetWidth);
        if (natural.GetHeight(g) <= wanted)
            return natural;

        if (_clockFontFit is not null && Math.Abs(_clockFitHeight - wanted) < 0.5f)
            return _clockFontFit;

        float points = natural.SizeInPoints * wanted / natural.GetHeight(g);
        _clockFontFit?.Dispose();
        _clockFontFit = new Font("Segoe UI", Math.Max(6f, points), FontStyle.Regular, GraphicsUnit.Point);
        _clockFitHeight = wanted;
        return _clockFontFit;
    }

    [ThreadStatic]
    private static Dictionary<PanelKind, float>? _frameHeights;
    [ThreadStatic]
    private static int _frameDriveCount;

    internal static void BeginFrameMetrics(Graphics g, int driveCount)
    {
        _frameDriveCount = driveCount;
        _frameHeights = ComputeHeights(g, driveCount);
    }

    internal static void EndFrameMetrics()
    {
        _frameHeights = null;
        _frameDriveCount = -1;
    }

    private static Dictionary<PanelKind, float> GetFrameHeights(Graphics g, int driveCount) =>
        _frameHeights is not null && _frameDriveCount == driveCount
            ? _frameHeights
            : ComputeHeights(g, driveCount);

    // Hauteur d'un tableau donné, lue dans l'instantané de la composition courante.
    internal static float PanelHeightOf(PanelKind kind, Graphics g, int driveCount) =>
        GetFrameHeights(g, driveCount).TryGetValue(kind, out float height) ? height : 0f;

    // Hauteurs effectives des tableaux visibles : l'horloge se réduit si la pile déborde
    // de l'écran, et les tableaux à graphique s'étirent s'il reste de la place, pour
    // occuper toute la hauteur disponible.
    private static Dictionary<PanelKind, float> ComputeHeights(Graphics g, int driveCount) =>
        ComputeHeights(PanelOrder, EffectivePanels, AutoHeightPanels, g, driveCount);

    internal static Dictionary<PanelKind, float> ComputeHeights(PanelKind[] order,
        PanelKind visible, PanelKind autoHeight, Graphics g, int driveCount)
    {
        var heights = new Dictionary<PanelKind, float>();
        foreach (PanelKind kind in order)
        {
            if ((visible & kind) != 0)
                heights[kind] = NaturalPanelHeight(kind, g, driveCount);
        }

        if (heights.Count == 0)
            return heights;

        float gaps = (heights.Count - 1) * PanelGap;
        float total = heights.Values.Sum() + gaps;
        float available = StackAvailableHeight;

        if (total > available && heights.TryGetValue(PanelKind.Clock, out float clockHeight))
        {
            heights[PanelKind.Clock] = Math.Max(ClockMinHeight,
                clockHeight - (total - available));
            total = heights.Values.Sum() + gaps;
        }

        if (total < available)
        {
            PanelKind[] stretch = { PanelKind.Network, PanelKind.Fps, PanelKind.System };
            float stretchable = 0;
            foreach (PanelKind kind in stretch)
            {
                if (!heights.TryGetValue(kind, out float height))
                    continue;
                if (IsAutoHeightPanel(kind) && (autoHeight & kind) == 0)
                    continue;
                stretchable += height;
            }

            if (stretchable > 0)
            {
                float extra = available - total;
                foreach (PanelKind kind in stretch)
                {
                    if (!heights.TryGetValue(kind, out float height))
                        continue;
                    if (IsAutoHeightPanel(kind) && (autoHeight & kind) == 0)
                        continue;
                    heights[kind] = height + extra * height / stretchable;
                }
            }
        }
        return heights;
    }

    // Hauteur naturelle d'un tableau, indépendante de l'état d'affichage courant
    // (l'horloge n'est pas encore réduite : la fenêtre de disposition s'en charge).
    internal static float NaturalPanelHeight(PanelKind kind, Graphics g, int driveCount) => kind switch
    {
        PanelKind.Performance => PerformancePanelHeight,
        PanelKind.Clock => ClockFont().GetHeight(g) + 16f,
        PanelKind.Disks => DiskPanelHeight(driveCount),
        PanelKind.Network => TrafficPanelHeight,
        PanelKind.Fps => FpsPanelHeight,
        PanelKind.System => SystemPanelHeight(),
        PanelKind.Temperature => TemperaturePanelHeight,
        PanelKind.Frequencies => FrequencyGauge.PanelHeight,
        PanelKind.Sleep => SleepPanelHeight,
        PanelKind.Hardware => HardwarePanelHeight,
        PanelKind.Processes => ProcessesPanelHeight,
        PanelKind.Fans => FansPanelHeight,
        PanelKind.Power => PowerPanelHeight,
        PanelKind.GpuAdvanced => GpuAdvancedPanelHeight,
        PanelKind.Storage => StoragePanelHeight,
        PanelKind.Memory => MemoryPanelHeight,
        PanelKind.NetworkAdvanced => NetworkAdvancedPanelHeight,
        PanelKind.DailyTraffic => DailyTrafficPanelHeight,
        PanelKind.Audio => AudioPanelHeight,
        PanelKind.CpuCores => StackAvailableHeight,
        _ => 0f,
    };

    // Mode performance pendant une partie : seuls le bandeau, les FPS, le système
    // et les températures sont affichés.
    internal static bool PerformanceLayout => _performanceMode && FpsSampler.GameActive;

    // Hauteur totale de la pile des tableaux visibles.
    private static float StackHeight(Graphics g, int driveCount)
    {
        float height = 0;
        bool first = true;
        foreach (PanelKind kind in PanelOrder)
        {
            if (!IsVisible(kind))
                continue;
            if (!first)
                height += PanelGap;
            height += PanelHeightOf(kind, g, driveCount);
            first = false;
        }
        return height;
    }

    // Origine de la pile : en haut de l'écran ou collée en bas.
    private static float StackTop(Graphics g, int driveCount)
    {
        if (Alignment == PanelAlignment.Top)
            return PanelTop;

        float top = PanelHeight - PanelBottom - StackHeight(g, driveCount);
        return Math.Max(PanelTop, top);
    }

    // Position du tableau demandé, en sautant les tableaux masqués.
    private static float PanelTopOf(Graphics g, int driveCount, PanelKind wanted)
    {
        float y = StackTop(g, driveCount);
        foreach (PanelKind kind in PanelOrder)
        {
            if (kind == wanted)
                return y;
            if (!IsVisible(kind))
                continue;
            y += PanelHeightOf(kind, g, driveCount) + PanelGap;
        }
        return y;
    }

    private static float DiskTop(Graphics g, int driveCount) => PanelTopOf(g, driveCount, PanelKind.Disks);

    private static float TrafficTop(Graphics g, int driveCount) => PanelTopOf(g, driveCount, PanelKind.Network);

    internal const float TrafficPanelHeight = 108f;
    internal const float FpsPanelHeight = 128f;
    internal const float PerformancePanelHeight = 56f;

    private static float FpsTop(Graphics g, int driveCount) => PanelTopOf(g, driveCount, PanelKind.Fps);

    private static float SystemTop(Graphics g, int driveCount) => PanelTopOf(g, driveCount, PanelKind.System);

    private static float SystemPanelHeight() => 164f;

    private static float TemperatureTop(Graphics g, int driveCount) =>
        PanelTopOf(g, driveCount, PanelKind.Temperature);

    // Bandeau affiché pendant une partie quand le mode performance est actif.
    private static void DrawPerformancePanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, PerformancePanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Value12_5;
        Font smallFont = Ui.Small;

        SolidBrush titleBrush = Ui.Mutable;
        titleBrush.Color = Theme.Current.Accent2;
        SolidBrush smallBrush = Ui.ScaleBrush;

        using var center = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };

        DrawPanelText(g, CompactPanels ? "MODE PERFORMANCE" : "MODE PERFORMANCE ACTIVE", titleFont, titleBrush,
            new RectangleF(PanelLeft, top + 5, PanelWidthPx, 24), center);
        DrawPanelText(g, CompactPanels ? "FPS · Système · Temp." : "FPS · Système · Températures", smallFont, smallBrush,
            new RectangleF(PanelLeft, top + 31, PanelWidthPx, 16), center);
    }

    // Hauteur de l'horloge : celle du layout (réduite si la pile déborde de l'écran).
    private static void DrawClockPanel(Graphics g, DateTime time, float top, int driveCount)
    {
        float height = PanelHeightOf(PanelKind.Clock, g, driveCount);
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, height);

        DrawPanelBackground(g, panel);

        Font font = ClockFontFor(g, height);
        SolidBrush brush = Ui.Primary;
        StringFormat format = StringFormat.GenericTypographic;

        string text = time.ToString("HH:mm", CultureInfo.InvariantCulture);
        if (PanelWidthPercent < MaxPanelWidthPercent)
        {
            using var center = new StringFormat(format)
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            };
            DrawPanelText(g, text, font, brush, panel, center);
            return;
        }

        SizeF size = g.MeasureString(text, font, PointF.Empty, format);
        g.DrawString(text, font, brush,
            PanelLeft + (PanelWidthPx - size.Width) / 2f,
            top + (height - size.Height) / 2f,
            format);
    }

    internal static DriveSnapshot[] ReadDrives()
    {
        var list = new List<DriveSnapshot>();
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.TotalSize <= 0)
                    continue;
                if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable)
                    continue;

                string letter = drive.Name.TrimEnd('\\');
                list.Add(new DriveSnapshot(letter, drive.VolumeLabel ?? "", drive.TotalSize, drive.AvailableFreeSpace));
            }
            catch
            {
                // lecteur non accessible : on l'ignore
            }
        }
        return list.OrderBy(d => d.Letter, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static void DrawDiskPanel(Graphics g, DriveSnapshot[] drives, float top)
    {
        float height = DiskPanelHeight(drives.Length);
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, height);

        DrawPanelBackground(g, panel);

        Font headerFont = Ui.Regular;
        Font valueFont = Ui.Value11_5;
        Font driveFont = Ui.Bold10_5;
        Font labelFont = Ui.Regular11;

        SolidBrush headerBrush = Ui.Header;
        SolidBrush driveBrush = Ui.Primary;
        SolidBrush labelBrush = Ui.Header;
        SolidBrush totalBrush = Ui.Value;
        SolidBrush usedBrush = Ui.Accent2;
        SolidBrush freeBrush = Ui.Accent3;

        using var right = new StringFormat
        {
            Alignment = StringAlignment.Far,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        using var near = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };

        float headerY = top + DiskPadTop;
        bool compact = CompactPanels;
        DrawPanelText(g, compact ? "Disques" : "Disque", headerFont, headerBrush,
            new RectangleF(20, headerY, 110, DiskHeaderHeight), near);
        if (!compact)
        {
            DrawPanelText(g, "Total", headerFont, headerBrush, new RectangleF(130, headerY, 68, DiskHeaderHeight), right);
            DrawPanelText(g, "Utilisé", headerFont, headerBrush, new RectangleF(198, headerY, 74, DiskHeaderHeight), right);
            DrawPanelText(g, "Libre", headerFont, headerBrush, new RectangleF(272, headerY, 68, DiskHeaderHeight), right);
        }

        float y = headerY + DiskHeaderHeight;
        foreach (DriveSnapshot drive in drives)
        {
            // Espace faible : moins de 10 % libre ou moins de 5 Go.
            bool low = drive.Total > 0
                && (drive.Free < 5L * 1024 * 1024 * 1024 || drive.Free < drive.Total / 10);
            Brush availableBrush = low ? LowSpaceBrush : freeBrush;
            if (compact)
            {
                DrawPanelText(g, drive.Letter + " " + drive.Label, driveFont, driveBrush,
                    new RectangleF(20, y, 182, 15), near);
                DrawPanelText(g, "U. " + FormatSize(drive.Used), Ui.Small, usedBrush,
                    new RectangleF(208, y, 132, 15), right);
                DrawPanelText(g, "Libre " + FormatSize(drive.Free), Ui.Small, availableBrush,
                    new RectangleF(20, y + 15, 174, 15), near);
                DrawPanelText(g, "/ " + FormatSize(drive.Total), Ui.Small, totalBrush,
                    new RectangleF(198, y + 15, 142, 15), right);
            }
            else
            {
                DrawPanelText(g, drive.Letter, driveFont, driveBrush, new RectangleF(20, y, 20, DiskRowHeight), near);
                DrawPanelText(g, drive.Label, labelFont, labelBrush, new RectangleF(40, y, 90, DiskRowHeight), near);
                DrawPanelText(g, FormatSize(drive.Total), valueFont, totalBrush,
                    new RectangleF(130, y, 68, DiskRowHeight), right);
                DrawPanelText(g, FormatSize(drive.Used), valueFont, usedBrush,
                    new RectangleF(198, y, 74, DiskRowHeight), right);
                DrawPanelText(g, FormatSize(drive.Free), valueFont, availableBrush,
                    new RectangleF(272, y, 68, DiskRowHeight), right);
            }
            y += DiskRowHeight;
        }
    }

    // Panneau « Réseau » : débits instantanés + courbes des 60 dernières secondes.
    private static void DrawTrafficPanel(Graphics g, TrafficSampler? traffic, float top, int driveCount)
    {
        const float graphLeft = 20f;
        float graphTopOffset = CompactPanels ? 46f : 36f;
        const float graphWidth = 320f;

        float height = PanelHeightOf(PanelKind.Network, g, driveCount);
        float graphHeight = height - graphTopOffset - 10f;

        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, height);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font valueFont = Ui.Value12_5;
        Font scaleFont = Ui.Scale;

        SolidBrush headerBrush = Ui.Header;
        SolidBrush downBrush = Ui.Mutable;
        SolidBrush upBrush = Ui.MutableAlt;
        SolidBrush scaleBrush = Ui.ScaleBrush;

        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };

        bool compact = CompactPanels;
        DrawPanelText(g, "Réseau", titleFont, headerBrush, new RectangleF(20, top + 6, compact ? 140 : 80, 18), near);

        double downNow = traffic?.DownNow ?? 0;
        double upNow = traffic?.UpNow ?? 0;
        downBrush.Color = SpeedColor(downNow / DownColorScale, true);
        upBrush.Color = SpeedColor(upNow / UpColorScale, false);
        float rateY = top + (compact ? 23f : 4f);
        DrawPanelText(g, "▼ " + FormatRate(downNow), valueFont, downBrush,
            compact ? new RectangleF(20, rateY, 156, 20) : new RectangleF(100, rateY, 130, 20),
            compact ? near : right);
        DrawPanelText(g, "▲ " + FormatRate(upNow), valueFont, upBrush,
            new RectangleF(compact ? 182 : 232, rateY, compact ? 158 : 110, 20), right);

        var graph = new RectangleF(graphLeft, top + graphTopOffset, graphWidth, graphHeight);
        float bottom = graph.Bottom;
        float rightEdge = graph.Right;

        // Échelle automatique : on garde une valeur ronde au-dessus du pic observé.
        double peak = 0;
        int count = traffic?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            (double down, double up) = traffic!.At(i);
            peak = Math.Max(peak, Math.Max(down, up));
        }
        double max = NiceCeiling(Math.Max(peak, 1024));

        Pen grid = Ui.GridPen;
        {
            for (int line = 1; line <= 2; line++)
            {
                float y = bottom - graphHeight * line / 3f;
                g.DrawLine(grid, graphLeft, y, rightEdge, y);
            }
            g.DrawLine(grid, graphLeft, bottom, rightEdge, bottom);
        }

        if (count > 1)
        {
            DrawArea(g, traffic!, count, graph, max, true);
            DrawArea(g, traffic!, count, graph, max, false);
        }
        else
        {
            Pen flat = Ui.FlatPen;
            g.DrawLine(flat, graphLeft, bottom - 1, rightEdge, bottom - 1);
        }

        // Échelle du graphique (valeur haute), dessinée au-dessus des courbes.
        float scaleWidth = compact ? 150f : 90f;
        DrawPanelText(g, FormatRate(max), scaleFont, scaleBrush,
            new RectangleF(rightEdge - scaleWidth, graph.Top + 1, scaleWidth, 10), right);
    }

    // Panneau « FPS du jeu » : images par seconde du jeu au premier plan + courbe sur 60 s.
    private static void DrawFpsPanel(Graphics g, float top, int driveCount)
    {
        const float graphLeft = 20f;
        const float graphTopOffset = 36f;
        const float graphWidth = 320f;

        // En mode performance, le panneau s'étire : le graphique occupe toute la place
        // laissée entre l'en-tête et la ligne de statistiques.
        float height = PanelHeightOf(PanelKind.Fps, g, driveCount);
        bool compact = CompactPanels;
        float graphHeight = height - graphTopOffset - (compact ? 38f : 30f);

        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, height);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font scaleFont = Ui.Scale;

        SolidBrush headerBrush = Ui.Header;
        SolidBrush scaleBrush = Ui.ScaleBrush;

        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };

        Span<double> fpsValues = stackalloc double[TimeHistory.Capacity];
        FpsSampler.ChartSnapshot chart = FpsSampler.ReadChart(fpsValues);
        ReadOnlySpan<double> history = fpsValues[..chart.Count];
        bool playing = chart.Playing;
        DrawPanelText(g, compact ? "FPS" : "FPS du jeu", titleFont, headerBrush,
            new RectangleF(20, top + 6, 80, 18), near);
        DrawPanelText(g, playing ? chart.GameName : "En attente d’un jeu", scaleFont, scaleBrush,
            new RectangleF(compact ? 80 : 100, top + 6, compact ? 260 : 240, 18), near);

        var graph = new RectangleF(graphLeft, top + graphTopOffset, graphWidth, graphHeight);
        float bottom = graph.Bottom;
        float rightEdge = graph.Right;

        // Échelle 0-200 FPS par défaut, agrandie par pas de 50 si le jeu la dépasse.
        double peak = 0;
        foreach (double value in history)
            peak = Math.Max(peak, value);
        double max = Math.Max(FpsGraphMax, Math.Ceiling(peak / 50.0) * 50);

        Pen grid = Ui.GridPen;
        {
            for (int line = 1; line <= 2; line++)
            {
                float y = bottom - graphHeight * line / 3f;
                g.DrawLine(grid, graphLeft, y, rightEdge, y);
            }
            g.DrawLine(grid, graphLeft, bottom, rightEdge, bottom);
        }

        if (history.Length > 1)
            DrawFpsArea(g, history, chart.Fps, graph, max);
        else
            g.DrawLine(Ui.FlatPen, graphLeft, bottom - 1, rightEdge, bottom - 1);

        if (playing && !chart.Capturing)
            DrawPanelText(g, "capture inactive", scaleFont, scaleBrush,
                new RectangleF(graphLeft, graph.Top + 1, compact ? 240 : 120, 10), near);

        // Nombre de FPS en filigrane jaune au centre du graphique.
        if (playing)
            DrawFpsWatermark(g, graph, graphHeight, chart.Fps);

        // Statistiques de la partie : moyenne, 1 % low, 0,1 % low et minimum.
        FpsSampler.SessionStats stats = chart.Stats;
        Font statsFont = Ui.Small;
        string statsText = "aucune image mesurée";
        if (stats.Average > 0)
        {
            string first = "moy " + stats.Average.ToString("0", CultureInfo.InvariantCulture)
                + " · 1 % " + stats.Low1.ToString("0", CultureInfo.InvariantCulture);
            string second = "0,1 % " + stats.Low01.ToString("0", CultureInfo.InvariantCulture)
                + " · min " + stats.Min.ToString("0", CultureInfo.InvariantCulture);
            if (compact)
                DrawPanelText(g, first, statsFont, scaleBrush,
                    new RectangleF(20, top + height - 33, 320, 14), near);
            statsText = compact ? second : first + " · " + second;
        }
        DrawPanelText(g, statsText, statsFont, scaleBrush,
            new RectangleF(20, top + height - (compact ? 19 : 26), 320, 14), near);
    }

    // Remplit l'aire sous la courbe des FPS puis trace la courbe, colorée selon le
    // nombre d'images par seconde (vert ≥ 60, ambre 30-60, rouge < 30).
    private static void DrawFpsArea(Graphics g, ReadOnlySpan<double> values, double fps, RectangleF graph, double max)
    {
        int count = values.Length;
        var points = new PointF[count];
        float step = (graph.Width - 1f) / (count - 1);
        for (int i = 0; i < count; i++)
        {
            float x = graph.Left + i * step;
            float y = graph.Bottom - (float)(values[i] / max * (graph.Height - 2));
            points[i] = new PointF(x, Math.Clamp(y, graph.Top, graph.Bottom - 1f));
        }

        Color color = FpsColor(fps);
        using (var area = new GraphicsPath())
        {
            area.AddLines(points);
            area.AddLine(points[count - 1].X, graph.Bottom, points[0].X, graph.Bottom);
            area.CloseFigure();

            using var gradient = new LinearGradientBrush(
                new RectangleF(graph.Left, graph.Top, graph.Width, graph.Height),
                Color.FromArgb(90, color),
                Color.FromArgb(0, color),
                LinearGradientMode.Vertical);
            g.FillPath(gradient, area);
        }

        for (int i = 1; i < count; i++)
            g.DrawLine(FpsPenFor((values[i - 1] + values[i]) / 2), points[i - 1], points[i]);
    }

    // Couleur d'un niveau de FPS : rouge (0) → ambre (60) → vert (200), en continu.
    private static Color FpsColor(double fps)
    {
        double value = Math.Clamp(fps, 0, FpsGraphMax);
        Color from = value < 60 ? Color.FromArgb(239, 68, 68) : Color.FromArgb(251, 191, 36);
        Color to = value < 60 ? Color.FromArgb(251, 191, 36) : Color.FromArgb(52, 211, 153);
        double f = value < 60 ? value / 60 : (value - 60) / (FpsGraphMax - 60);

        return Color.FromArgb(
            (int)Math.Round(from.R + (to.R - from.R) * f),
            (int)Math.Round(from.G + (to.G - from.G) * f),
            (int)Math.Round(from.B + (to.B - from.B) * f));
    }

    private const double FpsGraphMax = 200;
    private static readonly Dictionary<int, Pen> FpsPens = new();

    // Stylo de la courbe, quantifié en 40 niveaux pour réutiliser les stylos existants.
    private static Pen FpsPenFor(double fps)
    {
        int level = (int)Math.Round(Math.Clamp(fps, 0, FpsGraphMax) / FpsGraphMax * 40);
        lock (FpsPens)
        {
            if (FpsPens.TryGetValue(level, out Pen? pen))
                return pen;
            pen = new Pen(FpsColor(level * FpsGraphMax / 40), 2f) { LineJoin = LineJoin.Round };
            FpsPens[level] = pen;
            return pen;
        }
    }

    private static readonly object FpsWatermarkGate = new();
    private static Font? _fpsWatermarkFont;
    private static int _fpsWatermarkSize = -1;

    // Le dessin et le remplacement de la police sont dans le même verrou : une police
    // ne peut pas être libérée pendant qu'un autre thread l'utilise.
    private static void DrawFpsWatermark(Graphics g, RectangleF graph, float graphHeight, double fps)
    {
        if (fps <= 0)
            return;

        lock (FpsWatermarkGate)
        {
            string text = fps.ToString("0", CultureInfo.InvariantCulture);
            using var center = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap,
            };
            // Le nombre reste sur une seule ligne et occupe au plus la largeur du
            // graphique : sa taille suit la hauteur disponible puis la largeur.
            int size = Math.Max(16, (int)Math.Round(graphHeight * 0.45f));
            float maxWidth = Math.Max(1f, graph.Width * PanelWidthScale - 12f);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                using var probe = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
                float width = g.MeasureString(text, probe, PointF.Empty, center).Width;
                if (width <= maxWidth)
                    break;
                int reduced = (int)Math.Floor(size * (maxWidth / width) * 0.98f);
                size = Math.Max(10, Math.Min(size - 1, reduced));
            }
            if (_fpsWatermarkFont is null || _fpsWatermarkSize != size)
            {
                _fpsWatermarkFont?.Dispose();
                _fpsWatermarkFont = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
                _fpsWatermarkSize = size;
            }

            using var brush = new SolidBrush(Color.FromArgb(130, 251, 191, 36));
            DrawPanelText(g, text, _fpsWatermarkFont, brush, graph, center);
        }
    }

    // Panneau « Système » : CPU, mémoire et activité disque sur un même graphique 0-100 %.
    private static void DrawSystemPanel(Graphics g, SystemSampler? system, float top, int driveCount)
    {
        const float graphLeft = 20f;
        const float graphTopOffset = 34f;
        const float graphWidth = 320f;

        // En mode performance, le panneau s'étire : le graphique grandit et la légende
        // reste collée en bas.
        float height = PanelHeightOf(PanelKind.System, g, driveCount);
        float graphHeight = height - graphTopOffset - 68f;

        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, height);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font valueFont = Ui.Value12;
        Font scaleFont = Ui.Scale;

        SolidBrush headerBrush = Ui.Header;
        SolidBrush cpuBrush = Ui.Cpu;
        SolidBrush ramBrush = Ui.Ram;
        SolidBrush diskBrush = Ui.Disk;
        SolidBrush gpuBrush = Ui.Gpu;
        SolidBrush scaleBrush = Ui.ScaleBrush;

        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };

        DrawPanelText(g, "Système", titleFont, headerBrush,
            new RectangleF(20, top + 6, CompactPanels ? 130 : 90, 18), near);

        var graph = new RectangleF(graphLeft, top + graphTopOffset, graphWidth, graphHeight);

        Pen grid = Ui.GridPen;
        {
            for (int line = 1; line <= 3; line++)
            {
                float y = graph.Bottom - graph.Height * line / 4f;
                g.DrawLine(grid, graph.Left, y, graph.Right, y);
            }
            g.DrawLine(grid, graph.Left, graph.Bottom, graph.Right, graph.Bottom);
        }

        int count = system?.Count ?? 0;
        if (count > 1)
        {
            DrawPercentCurve(g, graph, count, Ui.CpuPen, i => system!.At(i).Cpu);
            DrawPercentCurve(g, graph, count, Ui.RamPen, i => system!.At(i).Ram);
            DrawPercentCurve(g, graph, count, Ui.DiskPen, i => system!.At(i).Disk);
            DrawPercentCurve(g, graph, count, Ui.GpuPen, i => system!.At(i).Gpu);
        }
        else
        {
            Pen flat = Ui.FlatPen;
            g.DrawLine(flat, graph.Left, graph.Bottom - 1, graph.Right, graph.Bottom - 1);
        }

        float scaleWidth = CompactPanels ? 100f : 60f;
        DrawPanelText(g, "100 %", scaleFont, scaleBrush,
            new RectangleF(graph.Right - scaleWidth, graph.Top + 1, scaleWidth, 10), right);

        // Légende sous le graphique (trois lignes) : pourcentages puis débit disque.
        float legendY = top + height - 64f;
        DrawPanelText(g, "CPU " + FormatPercent(system?.CpuNow ?? 0), valueFont, cpuBrush,
            new RectangleF(20, legendY, 145, 18), near);
        DrawPanelText(g, "RAM " + FormatPercent(system?.RamNow ?? 0), valueFont, ramBrush,
            new RectangleF(175, legendY, 145, 18), near);
        DrawPanelText(g, (CompactPanels ? "Disq. " : "DISK ") + FormatPercent(system?.DiskNow ?? 0), valueFont, diskBrush,
            new RectangleF(20, legendY + 20, 145, 18), near);
        DrawPanelText(g, "GPU " + FormatPercent(system?.GpuNow ?? 0), valueFont, gpuBrush,
            new RectangleF(175, legendY + 20, 145, 18), near);
        string read = "L " + FormatRate(system?.DiskReadNow ?? 0);
        string write = "É " + FormatRate(system?.DiskWriteNow ?? 0);
        if (CompactPanels)
        {
            DrawPanelText(g, read, Ui.Small, diskBrush, new RectangleF(20, legendY + 40, 156, 18), near);
            DrawPanelText(g, write, Ui.Small, diskBrush, new RectangleF(182, legendY + 40, 158, 18), near);
        }
        else
        {
            DrawPanelText(g, read + " · " + write, Ui.Regular11, diskBrush,
                new RectangleF(20, legendY + 40, 320, 18), near);
        }
    }

    // Panneau « Températures » : CPU, GPU et SSD, avec une jauge dont la
    // couleur passe du vert (20 °C) au rouge (90 °C).
    private static void DrawTemperaturePanel(Graphics g, float top)
    {
        const float height = TemperaturePanelHeight;

        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, height);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font labelFont = Ui.Regular12;
        Font valueFont = Ui.Value12_5;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;
        SolidBrush trackBrush = Ui.Track;

        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };

        bool compact = CompactPanels;
        DrawPanelText(g, "Températures", titleFont, headerBrush,
            new RectangleF(20, top + 7, compact ? 220 : 110, 16), near);

        IReadOnlyList<ThermalInfo.Row> rows = ThermalInfo.Rows;
        if (rows.Count == 0)
        {
            DrawPanelText(g, "Indisponible", labelFont, emptyBrush,
                new RectangleF(20, top + 30, compact ? 260 : 120, 14), near);
            return;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            ThermalInfo.Row row = rows[i];
            float y = top + 30 + i * 26;
            Color color = TemperatureColor(row.Value);

            SolidBrush valueBrush = Ui.Mutable;
            valueBrush.Color = color;
            string value = Math.Round(row.Value).ToString("0", CultureInfo.InvariantCulture) + " °C";
            if (compact)
            {
                DrawPanelText(g, row.Label + " " + value, valueFont, valueBrush,
                    new RectangleF(20, y, 220, 18), near);
            }
            else
            {
                DrawPanelText(g, row.Label, labelFont, headerBrush, new RectangleF(20, y, 42, 14), near);
                DrawPanelText(g, value, valueFont, valueBrush, new RectangleF(62, y, 62, 14), near);
            }

            // Jauge : fond sombre + remplissage proportionnel (20 °C -> 90 °C).
            float trackLeft = compact ? 246f : 140f;
            float trackWidth = 332f - trackLeft;
            float trackY = y + 7f;
            g.FillRectangle(trackBrush, trackLeft, trackY, trackWidth, 4f);

            double ratio = Math.Clamp((row.Value - 20.0) / 70.0, 0.0, 1.0);
            SolidBrush fillBrush = Ui.MutableAlt;
            fillBrush.Color = color;
            g.FillRectangle(fillBrush, trackLeft, trackY, (float)(trackWidth * ratio), 4f);
        }
    }

    private static void DrawFrequencyPanel(Graphics g, float top)
    {
        DrawPanelBackground(g, new RectangleF(PanelLeft, top, PanelWidthPx, FrequencyGauge.PanelHeight));
        using var near = new StringFormat { LineAlignment = StringAlignment.Center };
        DrawPanelText(g, "Fréquences CPU / GPU", Ui.Regular, Ui.Header,
            new RectangleF(20, top + 7, 320, 16), near);

        using var center = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        DrawFrequencyGauge(18, FrequencyGauge.Cpu, ThermalInfo.CpuClockMhz);
        DrawFrequencyGauge(184, FrequencyGauge.Gpu, ThermalInfo.GpuCoreClockMhz);

        void DrawFrequencyGauge(float left, FrequencyGauge.Scale scale, double mhz)
        {
            float y = top + 28;
            var bounds = new RectangleF(left, y, 158, 118);
            FrequencyGauge.DrawDial(g, bounds, scale, mhz);
            DrawPanelText(g, scale.Label, Ui.Bold10_5, Ui.Header,
                new RectangleF(left, y + 6, bounds.Width, 16), center);
            DrawPanelText(g, "0", Ui.Small, Ui.Header,
                new RectangleF(left + 8, y + 81, 35, 18), center);
            DrawPanelText(g, scale.MaximumLabel, Ui.Small, Ui.Header,
                new RectangleF(bounds.Right - 43, y + 81, 35, 18), center);
            SolidBrush accent = Ui.Mutable;
            accent.Color = scale.Color;
            DrawPanelText(g, FrequencyGauge.FormatReading(mhz, CultureInfo.CurrentCulture),
                Ui.Value12_5, FrequencyGauge.HasReading(mhz) ? accent : Ui.Empty,
                new RectangleF(left, y + 95, bounds.Width, 18), center);
        }
    }

    // Panneau « Mise en veille » : délai restant avant extinction des écrans.
    private static void DrawSleepPanel(Graphics g, SleepStatus sleep, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, SleepPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font valueFont = Ui.Value15;
        Font smallFont = Ui.Small;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush trackBrush = Ui.Track;

        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        DrawPanelText(g, CompactPanels ? "Veille" : "Mise en veille", titleFont, headerBrush,
            new RectangleF(20, top + 6, 150, 16), near);
        DrawPanelText(g, SleepTargetLabel(sleep.Target), smallFont, headerBrush,
            new RectangleF(190, top + 6, 130, 16), right);

        string text;
        Color color;
        double ratio = 0;
        if (!sleep.Enabled)
        {
            text = "Désactivée";
            color = Theme.Current.Header;
        }
        else if (!sleep.InWindow)
        {
            text = "Hors plage · de 21h à 7h";
            color = Theme.Current.Header;
        }
        else if (sleep.Sleeping)
        {
            text = "Écran en veille";
            color = Theme.Current.Accent2;
            ratio = 1;
        }
        else
        {
            var remaining = TimeSpan.FromSeconds(Math.Max(0, sleep.RemainingSeconds));
            text = remaining.TotalHours >= 1
                ? $"{(int)remaining.TotalHours}:{remaining.Minutes:00}:{remaining.Seconds:00}"
                : $"{remaining.Minutes:00}:{remaining.Seconds:00}";
            color = sleep.RemainingSeconds <= 60 ? Color.FromArgb(239, 68, 68)
                : sleep.RemainingSeconds <= 300 ? Theme.Current.Accent2
                : Theme.Current.Accent1;
            ratio = sleep.TotalSeconds > 0 ? 1.0 - (double)sleep.RemainingSeconds / sleep.TotalSeconds : 0;
        }

        SolidBrush valueBrush = Ui.Mutable;
        valueBrush.Color = color;
        DrawPanelText(g, text, valueFont, valueBrush,
            new RectangleF(20, top + 22, 300, 24), near);

        // Barre de progression : temps écoulé depuis la dernière activité.
        const float barLeft = 20f;
        const float barWidth = 300f;
        float barY = top + 50f;
        g.FillRectangle(trackBrush, barLeft, barY, barWidth, 4f);
        SolidBrush fillBrush = Ui.MutableAlt;
        fillBrush.Color = color;
        g.FillRectangle(fillBrush, barLeft, barY, (float)(barWidth * Math.Clamp(ratio, 0, 1)), 4f);
    }

    private static string SleepTargetLabel(SleepTarget target) => target switch
    {
        SleepTarget.Case => "boîtier",
        SleepTarget.Computer => "PC",
        _ => "boîtier + PC",
    };

    // Panneau « Matériel » : OS, CPU, GPU et mémoire (informations statiques).
    private static void DrawHardwarePanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, HardwarePanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font lineFont = Ui.Regular12;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush textBrush = Ui.Value;
        using var near = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };

        DrawPanelText(g, "Matériel", titleFont, headerBrush, new RectangleF(20, top + 6, 120, 16), near);

        IReadOnlyList<HardwareInfo.Line> lines = HardwareInfo.Lines;
        for (int i = 0; i < lines.Count; i++)
        {
            float y = top + 28 + i * 20;
            SolidBrush dot = Ui.Mutable;
            dot.Color = lines[i].Color;
            g.FillEllipse(dot, 20f, y + 6f, 7f, 7f);
            DrawPanelText(g, lines[i].Text, lineFont, textBrush, new RectangleF(32, y, 308, 18), near);
        }
    }


    // Panneau « Ventilateurs » : pompe, boîtier et GPU (tr/min).
    private static void DrawFansPanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, FansPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font labelFont = Ui.Regular12;
        Font valueFont = Ui.Value11_5;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;
        SolidBrush trackBrush = Ui.Track;

        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        DrawPanelText(g, "Ventilateurs", titleFont, headerBrush,
            new RectangleF(20, top + 6, 150, 16), near);

        IReadOnlyList<ThermalInfo.FanReading> fans = ThermalInfo.Fans;
        if (fans.Count == 0)
        {
            DrawPanelText(g, "Indisponible", labelFont, emptyBrush,
                new RectangleF(20, top + 30, 160, 14), near);
            return;
        }

        var (pumpRpm, caseRpm, gpuRpm) = ThermalInfo.ReadFanSpeeds();
        (string Label, double? Rpm)[] rows =
        {
            ("Pompe", pumpRpm), ("Boîtier", caseRpm), ("GPU", gpuRpm),
        };

        for (int i = 0; i < rows.Length; i++)
        {
            float y = top + 28 + i * 21;
            DrawPanelText(g, rows[i].Label, labelFont, headerBrush,
                new RectangleF(20, y, 100, 14), near);

            string text = rows[i].Rpm is double rpm
                ? Math.Round(rpm).ToString("0", CultureInfo.InvariantCulture) + " tr/min"
                : "—";
            Color color = rows[i].Rpm is double value && value > 0
                ? Theme.Current.Accent1
                : Theme.Current.Header;
            SolidBrush valueBrush = Ui.Mutable;
            valueBrush.Color = color;
            DrawPanelText(g, text, valueFont, valueBrush,
                CompactPanels ? new RectangleF(208, y, 136, 14) : new RectangleF(250, y, 94, 14), right);

            const float barLeft = 130f;
            float barWidth = CompactPanels ? 72f : 130f;
            float barY = y + 7f;
            g.FillRectangle(trackBrush, barLeft, barY, barWidth, 3f);
            if (rows[i].Rpm is double current && current > 0)
            {
                double ratio = Math.Clamp(current / 2500.0, 0.0, 1.0);
                SolidBrush fill = Ui.MutableAlt;
                fill.Color = color;
                g.FillRectangle(fill, barLeft, barY, (float)(barWidth * ratio), 3f);
            }
        }
    }

    // Panneau « Alimentation » : puissances CPU/GPU, total estimé et tensions.
    private static void DrawPowerPanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, PowerPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font labelFont = Ui.Regular11;
        Font valueFont = Ui.Value12_5;
        Font smallFont = Ui.Scale;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;

        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        DrawPanelText(g, "Alimentation", titleFont, headerBrush,
            new RectangleF(20, top + 6, 150, 16), near);

        if (ThermalInfo.CpuPowerWatts <= 0 && ThermalInfo.GpuPowerWatts <= 0)
        {
            DrawPanelText(g, "Indisponible", labelFont, emptyBrush,
                new RectangleF(20, top + 30, 160, 14), near);
            return;
        }

        float rowY = top + 28;
        SolidBrush cpuBrush = Ui.Cpu;
        SolidBrush gpuBrush = Ui.Gpu;
        string cpu = FormatWatts(ThermalInfo.CpuPowerWatts);
        string gpu = FormatWatts(ThermalInfo.GpuPowerWatts);
        if (CompactPanels)
        {
            DrawPanelText(g, "CPU " + cpu, valueFont, cpuBrush, new RectangleF(20, rowY, 156, 18), near);
            DrawPanelText(g, "GPU " + gpu, valueFont, gpuBrush, new RectangleF(182, rowY, 158, 18), near);
        }
        else
        {
            DrawPanelText(g, "CPU", labelFont, headerBrush, new RectangleF(20, rowY, 40, 14), near);
            DrawPanelText(g, cpu, valueFont, cpuBrush, new RectangleF(62, rowY, 100, 18), near);
            DrawPanelText(g, "GPU", labelFont, headerBrush, new RectangleF(190, rowY, 40, 14), near);
            DrawPanelText(g, gpu, valueFont, gpuBrush, new RectangleF(232, rowY, 100, 18), near);
        }

        float totalY = top + 50;
        DrawPanelText(g, "Total estimé", labelFont, headerBrush,
            new RectangleF(20, totalY, CompactPanels ? 180 : 120, 14), near);
        SolidBrush totalBrush = Ui.Mutable;
        totalBrush.Color = Theme.Current.Accent2;
        DrawPanelText(g, FormatWatts(ThermalInfo.PowerEstimate(
                ThermalInfo.CpuPowerWatts, ThermalInfo.GpuPowerWatts)), valueFont, totalBrush,
            CompactPanels ? new RectangleF(204, totalY, 136, 18) : new RectangleF(140, totalY, 180, 18), right);

        var parts = new List<string>();
        if (ThermalInfo.CpuCoreVoltage > 0)
            parts.Add("CPU " + FormatDecimal(ThermalInfo.CpuCoreVoltage, "0.00") + " V");
        if (ThermalInfo.GpuCoreVoltage > 0)
            parts.Add("GPU " + FormatDecimal(ThermalInfo.GpuCoreVoltage, "0.00") + " V");
        if (ThermalInfo.Board3V3 is double v33)
            parts.Add("+3,3 V " + FormatDecimal(v33, "0.00") + " V");
        if (ThermalInfo.Board3VStandby is double vstby)
            parts.Add("Veille " + FormatDecimal(vstby, "0.00") + " V");
        if (ThermalInfo.Board5V is double v5)
            parts.Add("+5 V " + FormatDecimal(v5, "0.00") + " V");
        if (ThermalInfo.Board12V is double v12)
            parts.Add("+12 V " + FormatDecimal(v12, "0.00") + " V");

        DrawPanelText(g, parts.Count > 0 ? string.Join(" · ", parts) : "Tensions indisponibles",
            smallFont, Ui.ScaleBrush, new RectangleF(20, top + 76, 320, 14), near);
    }

    // Panneau « GPU avancé » : hotspot, mémoire, VRM, horloges, ventilateur et VRAM.
    private static void DrawGpuAdvancedPanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, GpuAdvancedPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font labelFont = Ui.Scale;
        Font valueFont = Ui.Value12_5;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;
        SolidBrush trackBrush = Ui.Track;

        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        DrawPanelText(g, "GPU avancé", titleFont, headerBrush,
            new RectangleF(20, top + 6, 150, 16), near);

        if (ThermalInfo.GpuCoreClockMhz <= 0 && ThermalInfo.GpuHotSpotTemp <= 0)
        {
            DrawPanelText(g, "Indisponible", labelFont, emptyBrush,
                new RectangleF(20, top + 30, 160, 14), near);
            return;
        }

        void Temperature(string label, double value, float x)
        {
            DrawPanelText(g, label, labelFont, headerBrush, new RectangleF(x, top + 24, 100, 12), near);
            SolidBrush brush = Ui.Mutable;
            brush.Color = value > 0 ? TemperatureColor(value) : Theme.Current.Header;
            DrawPanelText(g, value > 0
                    ? Math.Round(value).ToString("0", CultureInfo.InvariantCulture) + " °C"
                    : "—",
                valueFont, brush, new RectangleF(x, top + 36, 100, 16), near);
        }

        Temperature("Coeur", ThermalInfo.GpuCoreTemp, 20);
        Temperature("Hotspot", ThermalInfo.GpuHotSpotTemp, 130);
        Temperature("Mémoire", ThermalInfo.GpuMemoryTemp, 240);

        float row2 = top + 58;
        DrawPanelText(g, "VRM", labelFont, headerBrush, new RectangleF(20, row2, 100, 12), near);
        SolidBrush vrmBrush = Ui.Mutable;
        vrmBrush.Color = ThermalInfo.GpuVrmTemp > 0 ? TemperatureColor(ThermalInfo.GpuVrmTemp) : Theme.Current.Header;
        DrawPanelText(g, ThermalInfo.GpuVrmTemp > 0
                ? Math.Round(ThermalInfo.GpuVrmTemp).ToString("0", CultureInfo.InvariantCulture) + " °C"
                : "—",
            valueFont, vrmBrush, new RectangleF(20, row2 + 12, 100, 16), near);

        DrawPanelText(g, CompactPanels ? "Ventilo" : "Ventilateur", labelFont, headerBrush,
            new RectangleF(130, row2, 100, 12), near);
        DrawPanelText(g, Math.Round(ThermalInfo.GpuFanRpm).ToString("0", CultureInfo.InvariantCulture)
                + (CompactPanels ? " rpm" : " tr/min"),
            valueFont, Ui.Value, new RectangleF(130, row2 + 12, 110, 16), near);

        DrawPanelText(g, "Charge", labelFont, headerBrush, new RectangleF(240, row2, 100, 12), near);
        DrawPanelText(g, FormatPercent(ThermalInfo.GpuLoadPercent),
            valueFont, Ui.Gpu, new RectangleF(240, row2 + 12, 100, 16), near);

        float row3 = top + 90;
        DrawPanelText(g, "Coeur " + Math.Round(ThermalInfo.GpuCoreClockMhz).ToString("0", CultureInfo.InvariantCulture)
                + " MHz", valueFont, Ui.Cpu, new RectangleF(20, row3, 160, 16), near);
        DrawPanelText(g, "Mém. " + Math.Round(ThermalInfo.GpuMemoryClockMhz).ToString("0", CultureInfo.InvariantCulture)
                + " MHz", valueFont, Ui.Ram, new RectangleF(190, row3, 150, 16), near);

        double totalGb = ThermalInfo.GpuMemoryBytes / 1073741824.0;
        double usedGb = ThermalInfo.GpuMemoryUsedBytes / 1073741824.0;
        float vramY = top + 110;
        DrawPanelText(g, "VRAM " + FormatDecimal(usedGb, "0.0") + " / " + FormatDecimal(totalGb, "0.0") + " Go",
            labelFont, Ui.ScaleBrush, new RectangleF(20, vramY, CompactPanels ? 320 : 180, 12), near);
        float barLeft = CompactPanels ? 20f : 200f;
        float barWidth = CompactPanels ? 320f : 120f;
        float barY = vramY + (CompactPanels ? 14f : 5f);
        g.FillRectangle(trackBrush, barLeft, barY, barWidth, 3f);
        if (totalGb > 0)
        {
            double ratio = Math.Clamp(usedGb / totalGb, 0.0, 1.0);
            SolidBrush fill = Ui.MutableAlt;
            fill.Color = ratio > 0.9 ? Color.FromArgb(239, 68, 68) : Theme.Current.Gpu;
            g.FillRectangle(fill, barLeft, barY, (float)(barWidth * ratio), 3f);
        }
    }

    // Panneau « SSD » : température, usure, heures et erreurs SMART.
    private static void DrawStoragePanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, StoragePanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font nameFont = Ui.Regular11;
        Font valueFont = Ui.Value11_5;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;

        using var near = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        bool compact = CompactPanels;
        DrawPanelText(g, "SSD", titleFont, headerBrush, new RectangleF(20, top + 6, 60, 16), near);
        if (!compact)
        {
            DrawPanelText(g, "Temp", Ui.Small, Ui.ScaleBrush, new RectangleF(140, top + 7, 44, 14), right);
            DrawPanelText(g, "Usure", Ui.Small, Ui.ScaleBrush, new RectangleF(190, top + 7, 48, 14), right);
            DrawPanelText(g, "Heures", Ui.Small, Ui.ScaleBrush, new RectangleF(244, top + 7, 60, 14), right);
            DrawPanelText(g, "Err", Ui.Small, Ui.ScaleBrush, new RectangleF(310, top + 7, 30, 14), right);
        }

        IReadOnlyList<ThermalInfo.StorageReading> storages = ThermalInfo.Storages;
        if (storages.Count == 0)
        {
            DrawPanelText(g, "Indisponible", nameFont, emptyBrush,
                new RectangleF(20, top + 30, 160, 14), near);
            return;
        }

        if (storages.Count > 3)
            DrawPanelText(g, "+" + (storages.Count - 3), Ui.Small, Ui.ScaleBrush,
                new RectangleF(80, top + 7, compact ? 100 : 50, 14), near);

        int count = Math.Min(3, storages.Count);
        for (int i = 0; i < count; i++)
        {
            ThermalInfo.StorageReading disk = storages[i];
            string temperature = disk.Temperature > 0
                ? Math.Round(disk.Temperature).ToString("0", CultureInfo.InvariantCulture) + " °C" : "—";
            string wear = disk.WearPercent >= 0
                ? Math.Round(disk.WearPercent).ToString("0", CultureInfo.InvariantCulture) + " %" : "—";
            string hours = disk.PowerOnHours >= 0
                ? Math.Round(disk.PowerOnHours).ToString("0", CultureInfo.InvariantCulture) + " h" : "—";
            string errors = disk.MediaErrors is double value
                ? Math.Round(value).ToString("0", CultureInfo.InvariantCulture) : "—";
            SolidBrush tempBrush = Ui.Mutable;
            tempBrush.Color = disk.Temperature > 0 ? TemperatureColor(disk.Temperature) : Theme.Current.Header;
            SolidBrush wearBrush = Ui.MutableAlt;
            wearBrush.Color = WearColor(disk.WearPercent);
            if (compact)
            {
                float y = top + 22 + i * 24;
                DrawPanelText(g, disk.Name, Ui.Small, Ui.Value, new RectangleF(20, y, 226, 12), near);
                DrawPanelText(g, temperature, Ui.Small, tempBrush, new RectangleF(246, y, 94, 12), right);
                DrawPanelText(g, wear, Ui.Small, wearBrush, new RectangleF(20, y + 12, 82, 12), near);
                DrawPanelText(g, hours, Ui.Small, Ui.Value, new RectangleF(106, y + 12, 108, 12), right);
                DrawPanelText(g, "Err " + errors, Ui.Small, Ui.Value, new RectangleF(218, y + 12, 122, 12), right);
            }
            else
            {
                float y = top + 28 + i * 21;
                DrawPanelText(g, disk.Name, nameFont, Ui.Value, new RectangleF(20, y, 118, 16), near);
                DrawPanelText(g, temperature, valueFont, tempBrush, new RectangleF(140, y, 44, 16), right);
                DrawPanelText(g, wear, valueFont, wearBrush, new RectangleF(190, y, 48, 16), right);
                DrawPanelText(g, hours, valueFont, Ui.Value, new RectangleF(244, y, 60, 16), right);
                DrawPanelText(g, errors, valueFont, Ui.Value, new RectangleF(310, y, 30, 16), right);
            }
        }
    }

    private static Color WearColor(double wearPercent) => wearPercent switch
    {
        < 0 => Theme.Current.Header,
        < 80 => Color.FromArgb(52, 211, 153),
        < 90 => Color.FromArgb(251, 191, 36),
        _ => Color.FromArgb(239, 68, 68),
    };

    // Panneau « Mémoire » : occupation, modules, vitesse et slots.
    private static void DrawMemoryPanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, MemoryPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font labelFont = Ui.Regular11;
        Font smallFont = Ui.Scale;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;
        SolidBrush trackBrush = Ui.Track;

        using var near = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        DrawPanelText(g, "Mémoire", titleFont, headerBrush,
            new RectangleF(20, top + 6, CompactPanels ? 150 : 100, 16), near);

        (double UsedGb, double TotalGb, int Percent) usage = MemoryInfo.Usage();
        if (usage.TotalGb <= 0)
        {
            DrawPanelText(g, "Indisponible", labelFont, emptyBrush,
                new RectangleF(20, top + 28, 160, 14), near);
            return;
        }

        DrawPanelText(g, FormatDecimal(usage.UsedGb, "0.0") + " / " + FormatDecimal(usage.TotalGb, "0.0")
                + " Go · " + usage.Percent + " %",
            labelFont, Ui.Value, new RectangleF(20, top + 24, CompactPanels ? 320 : 260, 16), near);

        IReadOnlyList<MemoryInfo.Module> modules = MemoryInfo.Modules;
        int speed = modules.Count > 0 ? modules.Max(module => module.SpeedMt) : 0;
        string type = modules.Count > 0 ? MemoryInfo.DdrTypeName(modules[0].SmbiosType) : "";
        string slotsUsed = MemoryInfo.SlotCount > 0
            ? " · " + modules.Count + "/" + MemoryInfo.SlotCount + " slots"
            : "";
        string summary = modules.Count > 0
            ? modules.Count + " × " + Program.FormatSize(modules[0].CapacityBytes) + " " + type
                + (speed > 0 ? "-" + speed : "") + slotsUsed
            : "Modules non détectés";
        DrawPanelText(g, summary, smallFont, Ui.ScaleBrush, new RectangleF(20, top + 44, 320, 12), near);

        const float barLeft = 20f;
        const float barWidth = 300f;
        float barY = top + 62f;
        g.FillRectangle(trackBrush, barLeft, barY, barWidth, 4f);
        SolidBrush fill = Ui.Mutable;
        fill.Color = usage.Percent >= 90 ? Color.FromArgb(239, 68, 68)
            : usage.Percent >= 75 ? Theme.Current.Accent2
            : Theme.Current.Ram;
        g.FillRectangle(fill, barLeft, barY, (float)(barWidth * Math.Clamp(usage.Percent / 100.0, 0, 1)), 4f);

        string slots = modules.Count > 0
            ? string.Join(" · ", modules
                .GroupBy(module => ShortSlot(module.Slot))
                .Select(group => group.Count() > 1
                    ? group.Key + " × " + group.Count()
                    : group.Key))
            : "Modules non détectés";
        DrawPanelText(g, slots, smallFont, Ui.ScaleBrush,
            new RectangleF(20, top + 72, CompactPanels ? 320 : 250, 12), near);
        if (!CompactPanels)
            DrawPanelText(g, "Timings n/d", smallFont, Ui.ScaleBrush, new RectangleF(250, top + 72, 90, 12), right);
    }

    private static string ShortSlot(string slot)
    {
        int index = slot.LastIndexOf('-');
        return index >= 0 && index + 1 < slot.Length ? slot[(index + 1)..] : slot;
    }

    // Panneau « Réseau avancé » : interface, IP, passerelle, latence, gigue et pertes.
    private static void DrawNetworkAdvancedPanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, NetworkAdvancedPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font lineFont = Ui.Regular11;
        Font valueFont = Ui.Value11_5;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;

        using var near = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        NetworkAdvancedInfo.Snapshot snapshot = NetworkAdvancedInfo.Current;
        bool compact = CompactPanels;
        DrawPanelText(g, "Réseau avancé", titleFont, headerBrush,
            new RectangleF(20, top + 6, compact ? 218 : 160, 16), near);
        DrawPanelText(g, snapshot.Kind, Ui.Small, Ui.ScaleBrush,
            new RectangleF(compact ? 240 : 250, top + 7, compact ? 100 : 90, 14), right);

        if (!snapshot.Available || snapshot.Samples == 0)
        {
            DrawPanelText(g, snapshot.Available ? snapshot.InterfaceName : "En attente de mesures…",
                lineFont, emptyBrush, new RectangleF(20, top + 28, 300, 14), near);
            return;
        }

        DrawPanelText(g, snapshot.InterfaceName, lineFont, Ui.Value,
            new RectangleF(20, top + (compact ? 23 : 26), compact ? 320 : 185, 16), near);
        DrawPanelText(g, compact ? "IP " + snapshot.LocalIp : snapshot.LocalIp, valueFont, Ui.Accent2,
            compact ? new RectangleF(20, top + 39, 320, 14) : new RectangleF(210, top + 26, 130, 16),
            compact ? near : right);

        string link = snapshot.Kind == "Wi-Fi"
            ? (snapshot.Ssid.Length > 0 ? snapshot.Ssid : "SSID n/d")
                + (snapshot.SignalPercent >= 0 ? " · " + snapshot.SignalPercent + " %" : "")
            : snapshot.LinkMbps > 0 ? Math.Round(snapshot.LinkMbps).ToString("0", CultureInfo.InvariantCulture) + " Mb/s"
            : "débit n/d";
        DrawPanelText(g, (compact ? "GW " : "Passerelle ") + (snapshot.Gateway.Length > 0 ? snapshot.Gateway : "n/d")
                + " · " + link,
            Ui.Scale, Ui.ScaleBrush, new RectangleF(20, top + (compact ? 55 : 46), 320, 12), near);

        Color latencyColor = snapshot.LossPercent > 0 ? Color.FromArgb(239, 68, 68)
            : snapshot.LatencyMs <= 20 ? Color.FromArgb(52, 211, 153)
            : snapshot.LatencyMs <= 60 ? Color.FromArgb(251, 191, 36)
            : Color.FromArgb(239, 68, 68);
        SolidBrush latencyBrush = Ui.Mutable;
        latencyBrush.Color = latencyColor;
        string latency = Math.Round(snapshot.LatencyMs).ToString("0", CultureInfo.InvariantCulture);
        string jitter = Math.Round(snapshot.JitterMs).ToString("0", CultureInfo.InvariantCulture);
        string loss = Math.Round(snapshot.LossPercent).ToString("0", CultureInfo.InvariantCulture);
        string quality = compact
            ? $"{latency}/{jitter} ms · Pertes {loss} %"
            : $"Latence {latency} ms · Gigue {jitter} ms · Perte {loss} %";
        DrawPanelText(g, quality, valueFont, latencyBrush,
            new RectangleF(20, top + (compact ? 71 : 66), 320, 16), near);
    }

    private static void DrawDailyTrafficPanel(Graphics g, long? bytes, float top)
    {
        DrawPanelBackground(g, new RectangleF(PanelLeft, top, PanelWidthPx, DailyTrafficPanelHeight));
        using var format = new StringFormat { LineAlignment = StringAlignment.Center };
        DrawPanelText(g, "Trafic du jour", Ui.Regular, Ui.Header,
            new RectangleF(20, top + 6, 320, 18), format);
        DrawPanelText(g, TaskbarMonitorForm.FormatDailyBytes(bytes), Ui.Value15, Ui.Value,
            new RectangleF(20, top + 24, 320, 27), format);
    }

    // Panneau « Audio » : périphérique de sortie par défaut, volume et sourdine.
    private static void DrawAudioPanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, AudioPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font nameFont = Ui.Regular11;
        Font valueFont = Ui.Value12_5;
        SolidBrush headerBrush = Ui.Header;
        SolidBrush emptyBrush = Ui.Empty;
        SolidBrush trackBrush = Ui.Track;

        using var near = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        AudioInfo.Snapshot audio = AudioInfo.Current;
        DrawPanelText(g, "Audio", titleFont, headerBrush, new RectangleF(20, top + 6, 80, 16), near);

        if (!audio.Available)
        {
            DrawPanelText(g, "Indisponible", nameFont, emptyBrush,
                new RectangleF(20, top + 26, 160, 14), near);
            return;
        }

        bool compact = CompactPanels;
        DrawPanelText(g, audio.DeviceName, nameFont, Ui.Value,
            new RectangleF(20, top + 24, compact ? 320 : 260, 16), near);
        SolidBrush volumeBrush = Ui.Mutable;
        volumeBrush.Color = audio.Muted ? Color.FromArgb(239, 68, 68) : Theme.Current.Accent2;
        DrawPanelText(g, Math.Round(audio.VolumePercent).ToString("0", CultureInfo.InvariantCulture) + " %",
            valueFont, volumeBrush, compact ? new RectangleF(220, top + 4, 120, 18)
                : new RectangleF(280, top + 22, 60, 18), right);

        const float barLeft = 20f;
        const float barWidth = 300f;
        float barY = top + 52f;
        g.FillRectangle(trackBrush, barLeft, barY, barWidth, 4f);
        SolidBrush fill = Ui.MutableAlt;
        fill.Color = volumeBrush.Color;
        g.FillRectangle(fill, barLeft, barY,
            (float)(barWidth * Math.Clamp(audio.VolumePercent / 100.0, 0, 1)), 4f);

        DrawPanelText(g, audio.Muted ? "Muet" : "Sortie par défaut", Ui.Small,
            audio.Muted ? volumeBrush : Ui.ScaleBrush, new RectangleF(20, top + 58, 200, 12), near);
    }

    private static string FormatWatts(double watts) =>
        FormatDecimal(watts, "0.0") + " W";

    private static string FormatDecimal(double value, string format) =>
        value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',');

    // Panneau « Processus » : les trois applications les plus gourmandes en CPU.
    private static void DrawProcessPanel(Graphics g, float top)
    {
        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, ProcessesPanelHeight);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font rowFont = Ui.Regular11;
        Font valueFont = Ui.Value11_5;

        SolidBrush headerBrush = Ui.Header;
        SolidBrush nameBrush = Ui.Primary;
        SolidBrush cpuBrush = Ui.Cpu;
        SolidBrush ramBrush = Ui.Ram;

        using var right = new StringFormat
        {
            Alignment = StringAlignment.Far,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        using var near = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };

        bool compact = CompactPanels;
        float cpuLeft = compact ? 146 : 204;
        float cpuRight = compact ? 220 : 264;
        float ramLeft = cpuRight + 4;
        DrawPanelText(g, "Processus", titleFont, headerBrush,
            new RectangleF(20, top + 6, compact ? cpuLeft - 20 : 150, 18), near);
        DrawPanelText(g, "CPU", titleFont, headerBrush, new RectangleF(cpuLeft, top + 6, cpuRight - cpuLeft, 18), right);
        DrawPanelText(g, "RAM", titleFont, headerBrush, new RectangleF(ramLeft, top + 6, 344 - ramLeft, 18), right);

        IReadOnlyList<ProcessSampler.Entry> rows = ProcessSampler.Top;
        for (int i = 0; i < rows.Count; i++)
        {
            float y = top + 30 + i * 22;
            DrawPanelText(g, rows[i].Name, rowFont, nameBrush,
                new RectangleF(20, y, cpuLeft - 28, 18), near);
            DrawPanelText(g, rows[i].Cpu.ToString("0", CultureInfo.InvariantCulture) + " %",
                valueFont, cpuBrush, new RectangleF(cpuLeft, y, cpuRight - cpuLeft, 18), right);
            DrawPanelText(g, rows[i].Ram.ToString("0", CultureInfo.InvariantCulture) + " Mo",
                valueFont, ramBrush, new RectangleF(ramLeft, y, 344 - ramLeft, 18), right);
        }
    }

    // Panneau « Processeurs logiques » : une courbe 0-100 % sur 60 s par processeur
    // logique, réparties sur toute la hauteur de l'écran. Exclusif : il remplace
    // tous les autres tableaux quand il est sélectionné.
    private static void DrawCpuCoresPanel(Graphics g, CpuCoreSampler? cores, float top)
    {
        const float height = StackAvailableHeight;
        const float headerHeight = 34f;
        const float bottomPad = 8f;
        const float textHeight = 14f;

        var panel = new RectangleF(PanelLeft, top, PanelWidthPx, height);
        DrawPanelBackground(g, panel);

        Font titleFont = Ui.Regular;
        Font labelFont = Ui.Scale;
        Font valueFont = Ui.Bold10_5;

        SolidBrush headerBrush = Ui.Header;
        SolidBrush labelBrush = Ui.Primary;
        SolidBrush valueBrush = Ui.Value;

        using var near = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        int coreCount = Math.Max(1, cores?.CoreCount ?? Environment.ProcessorCount);
        int columns = Math.Clamp(Program.CpuCoresColumns, Program.MinCpuCoresColumns,
            Program.MaxCpuCoresColumns);
        int rowCount = (coreCount + columns - 1) / columns;
        bool compact = CompactPanels;
        DrawPanelText(g, compact ? "CPU logiques" : "Processeurs logiques", titleFont, headerBrush,
            new RectangleF(20, top + 8, compact ? 168 : 210, 18), near);
        DrawPanelText(g, "moy. " + FormatPercent(cores?.AverageNow ?? 0), valueFont, valueBrush,
            new RectangleF(compact ? 190 : 230, top + 8, compact ? 150 : 110, 18), right);

        float rowsTop = top + headerHeight;
        float rowsHeight = height - headerHeight - bottomPad;
        float rowHeight = rowsHeight / rowCount;
        int history = cores?.Count ?? 0;

        const float innerLeft = 20f;
        const float innerWidth = 320f;
        float columnGap = columns > 1 ? 12f : 0f;
        float cellWidth = (innerWidth - columnGap * (columns - 1)) / columns;

        Pen curvePen = Ui.CpuPen;
        Pen grid = Ui.GridPen;
        for (int core = 0; core < coreCount; core++)
        {
            // Remplissage ligne par ligne : CPU 0 | CPU 1, puis CPU 2 | CPU 3…
            int column = core % columns;
            int row = core / columns;
            float cellLeft = innerLeft + column * (cellWidth + columnGap);
            float rowTop = rowsTop + row * rowHeight;
            float valueWidth = compact ? 78f : 52f;
            string label = (compact && columns > 1 ? "#" : "CPU ") + core.ToString(CultureInfo.InvariantCulture);
            DrawPanelText(g, label, labelFont, labelBrush,
                new RectangleF(cellLeft, rowTop, cellWidth - valueWidth, textHeight), near);
            DrawPanelText(g, FormatPercent(cores?.Now(core) ?? 0), valueFont, valueBrush,
                new RectangleF(cellLeft + cellWidth - valueWidth, rowTop, valueWidth, textHeight), right);

            var graph = new RectangleF(cellLeft, rowTop + textHeight + 1, cellWidth,
                Math.Max(8f, rowHeight - textHeight - 4f));
            float mid = graph.Top + graph.Height / 2f;
            g.DrawLine(grid, graph.Left, mid, graph.Right, mid);
            g.DrawLine(grid, graph.Left, graph.Bottom, graph.Right, graph.Bottom);
            if (history > 1)
            {
                DrawPercentCurve(g, graph, history, curvePen, i => cores!.At(core, i));
            }
            else
            {
                g.DrawLine(Ui.FlatPen, graph.Left, graph.Bottom - 1, graph.Right, graph.Bottom - 1);
            }
        }
    }

    private static Color TemperatureColor(double temp)
    {
        // 20 °C -> vert, 55 °C -> ambre, 90 °C -> rouge.
        double f = Math.Clamp((temp - 20.0) / 70.0, 0.0, 1.0);
        Color start = Color.FromArgb(52, 211, 153);
        Color middle = Color.FromArgb(251, 191, 36);
        Color end = Color.FromArgb(239, 68, 68);
        Color from = f < 0.5 ? start : middle;
        Color to = f < 0.5 ? middle : end;
        double t = f < 0.5 ? f * 2 : (f - 0.5) * 2;

        return Color.FromArgb(
            (int)Math.Round(from.R + (to.R - from.R) * t),
            (int)Math.Round(from.G + (to.G - from.G) * t),
            (int)Math.Round(from.B + (to.B - from.B) * t));
    }

    private static void DrawPercentCurve(Graphics g, RectangleF graph, int count, Pen pen, Func<int, double> value)
    {
        var points = new PointF[count];
        float step = (graph.Width - 1f) / (count - 1);
        for (int i = 0; i < count; i++)
        {
            float x = graph.Left + i * step;
            float y = graph.Bottom - (float)(Math.Clamp(value(i), 0, 100) / 100.0 * (graph.Height - 2));
            points[i] = new PointF(x, Math.Min(y, graph.Bottom - 1f));
        }

        g.DrawLines(pen, points);
    }

    private static string FormatPercent(double value)
    {
        int percent = (int)Math.Round(Math.Clamp(value, 0, 100));
        return percent.ToString("0", CultureInfo.InvariantCulture) + " %";
    }

    // Échelles de couleur des débits : 100 Mo/s en réception, 150 Mo/s en émission.
    private const double DownColorScale = 100 * 1024 * 1024;
    private const double UpColorScale = 150 * 1024 * 1024;

    // Remplit l'aire sous une courbe (descendant ou montant) puis trace la courbe,
    // colorée progressivement selon le débit.
    private static void DrawArea(Graphics g, TrafficSampler traffic, int count,
        RectangleF graph, double max, bool down)
    {
        var points = new PointF[count];
        var values = new double[count];
        float step = count > 1 ? (graph.Width - 1f) / (count - 1) : 0f;
        for (int i = 0; i < count; i++)
        {
            (double d, double u) = traffic.At(i);
            double v = down ? d : u;
            values[i] = v;
            float x = graph.Left + i * step;
            float y = graph.Bottom - (float)(v / max * (graph.Height - 2));
            points[i] = new PointF(x, Math.Min(y, graph.Bottom - 1f));
        }

        double scale = down ? DownColorScale : UpColorScale;
        Color peakColor = SpeedColor(values.Max() / scale, down);

        using (var area = new GraphicsPath())
        {
            area.AddLines(points);
            area.AddLine(points[count - 1].X, graph.Bottom, points[0].X, graph.Bottom);
            area.CloseFigure();

            using var gradient = new LinearGradientBrush(
                new RectangleF(graph.Left, graph.Top, graph.Width, graph.Height),
                Color.FromArgb(down ? 90 : 70, peakColor),
                Color.FromArgb(0, peakColor),
                LinearGradientMode.Vertical);
            g.FillPath(gradient, area);
        }

        for (int i = 1; i < count; i++)
            g.DrawLine(SpeedPen((values[i - 1] + values[i]) / 2, scale, down),
                points[i - 1], points[i]);
    }

    // Stylo du débit : couleur du dégradé au niveau donné, quantifiée en 12 niveaux
    // pour réutiliser les stylos existants.
    private static Pen SpeedPen(double value, double scale, bool down)
    {
        int level = (int)Math.Round(Math.Clamp(value / scale, 0, 1) * 11);
        lock (SpeedPens)
        {
            if (SpeedPens.TryGetValue((level, down), out Pen? pen))
                return pen;
            pen = new Pen(SpeedColor(level / 11.0, down), 2f) { LineJoin = LineJoin.Round };
            SpeedPens[(level, down)] = pen;
            return pen;
        }
    }

    private static readonly Dictionary<(int Level, bool Down), Pen> SpeedPens = new();

    // Dégradés des débits, de familles distinctes pour que les deux courbes restent
    // discernables : froid (vert → cyan → bleu) en réception, chaud (ambre → orange
    // → rouge) en émission.
    private static readonly Color[] DownRamp =
    {
        Color.FromArgb(52, 211, 153), Color.FromArgb(34, 211, 238), Color.FromArgb(96, 165, 250),
    };

    private static readonly Color[] UpRamp =
    {
        Color.FromArgb(251, 191, 36), Color.FromArgb(249, 115, 22), Color.FromArgb(239, 68, 68),
    };

    private static Color SpeedColor(double t, bool down)
    {
        Color[] ramp = down ? DownRamp : UpRamp;
        double position = Math.Clamp(t, 0, 1) * (ramp.Length - 1);
        int index = Math.Min((int)position, ramp.Length - 2);
        Color from = ramp[index];
        Color to = ramp[index + 1];
        double f = position - index;

        return Color.FromArgb(
            (int)Math.Round(from.R + (to.R - from.R) * f),
            (int)Math.Round(from.G + (to.G - from.G) * f),
            (int)Math.Round(from.B + (to.B - from.B) * f));
    }

    private static double NiceCeiling(double value)
    {
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(value)));
        foreach (double step in new[] { 1.0, 2.0, 2.5, 5.0, 10.0 })
        {
            double candidate = step * magnitude;
            if (value <= candidate)
                return candidate;
        }
        return 10 * magnitude;
    }

    private static string FormatRate(double bytesPerSecond)
    {
        if (bytesPerSecond < 1024)
            return Math.Round(bytesPerSecond).ToString("0", CultureInfo.InvariantCulture) + " o/s";
        if (bytesPerSecond < 1048576)
            return (bytesPerSecond / 1024).ToString("0", CultureInfo.InvariantCulture) + " Ko/s";
        return (bytesPerSecond / 1048576).ToString("0.0", CultureInfo.InvariantCulture)
            .Replace('.', ',') + " Mo/s";
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal const int CompactPanelWidthPercent = 75;
    private static bool CompactPanels => PanelWidthPercent <= CompactPanelWidthPercent;

    private static float PanelWidthScale => PanelWidthPercent / (float)MaxPanelWidthPercent;

    // Met à l'échelle les tableaux autour du centre horizontal, après le dessin du fond.
    private static GraphicsState? BeginPanelWidthTransform(Graphics g)
    {
        if (PanelWidthPercent == MaxPanelWidthPercent)
            return null;

        GraphicsState state = g.Save();
        float center = PanelWidth / 2f;
        g.TranslateTransform(center, 0);
        g.ScaleTransform(PanelWidthScale, 1);
        g.TranslateTransform(-center, 0);
        return state;
    }

    private static void EndPanelWidthTransform(Graphics g, GraphicsState? state)
    {
        if (state is not null)
            g.Restore(state);
    }

    // Convertit la cellule en largeur réelle sans déformer ses caractères.
    private static void DrawPanelText(Graphics g, string text, Font font, Brush brush,
        RectangleF cell, StringFormat format)
    {
        if (PanelWidthPercent == MaxPanelWidthPercent)
        {
            g.DrawString(text, font, brush, cell, format);
            return;
        }

        float scale = PanelWidthScale;
        GraphicsState state = g.Save();
        try
        {
            g.ScaleTransform(1f / scale, 1f);
            cell.X *= scale;
            cell.Width *= scale;
            using var singleLine = (StringFormat)format.Clone();
            singleLine.FormatFlags |= StringFormatFlags.NoWrap;
            singleLine.Trimming = StringTrimming.EllipsisCharacter;
            if (font.SizeInPoints > Ui.Small.SizeInPoints
                && g.MeasureString(text, font, PointF.Empty, singleLine).Width > cell.Width)
                font = Ui.Small;
            g.DrawString(text, font, brush, cell, singleLine);
        }
        finally
        {
            g.Restore(state);
        }
    }

    // Fond translucide + liseré du thème courant.
    private static void DrawPanelBackground(Graphics g, RectangleF panel)
    {
        using GraphicsPath path = RoundedRect(panel, Theme.Current.CornerRadius);
        g.FillPath(Ui.Panel, path);
        g.DrawPath(Ui.BorderPen, path);
    }

    internal static string FormatSize(long bytes)
    {
        double go = bytes / 1073741824.0; // 1024^3
        if (go >= 1000)
            return (go / 1024.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " To";
        if (go >= 1)
            return Math.Round(go).ToString("0", CultureInfo.InvariantCulture) + " Go";
        return Math.Round(bytes / 1048576.0).ToString("0", CultureInfo.InvariantCulture) + " Mo";
    }

    private static ImageCodecInfo? _jpegCodec;
    private static EncoderParameters? _jpegParameters;
    private static int _jpegQuality = -1;
    private static readonly object EncodeGate = new();

    // L'encodeur et ses paramètres sont réutilisés : GetImageEncoders() parcourt
    // le registre à chaque appel, ce qui coûtait plus cher que l'encodage lui-même.
    internal static byte[] EncodeJpeg(Bitmap bitmap, int quality)
    {
        lock (EncodeGate)
        {
            _jpegCodec ??= ImageCodecInfo.GetImageEncoders()
                .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            _jpegParameters ??= new EncoderParameters(1);
            quality = Math.Clamp(quality, 1, 100);
            if (quality != _jpegQuality)
            {
                _jpegParameters.Param[0] = new EncoderParameter(
                    System.Drawing.Imaging.Encoder.Quality, (long)quality);
                _jpegQuality = quality;
            }

            using var ms = new MemoryStream(180_000);
            bitmap.Save(ms, _jpegCodec, _jpegParameters);
            return ms.ToArray();
        }
    }

    internal static string? FindPanelPort()
    {
        using RegistryKey? usb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB");
        const uint DeviceStarted = 0x8;
        return FindPanelPort(usb, instance =>
            CM_Locate_DevNode(out uint device, instance, 0) == 0
            && CM_Get_DevNode_Status(out uint status, out _, device, 0) == 0
            && (status & DeviceStarted) != 0);
    }

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Locate_DevNodeW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint CM_Locate_DevNode(out uint device, string instanceId, uint flags);

    [DllImport("cfgmgr32.dll", ExactSpelling = true)]
    private static extern uint CM_Get_DevNode_Status(out uint status, out uint problem, uint device, uint flags);

    internal static string? FindPanelPort(RegistryKey? usb, Func<string, bool> isPresent)
    {
        if (usb is null)
            return null;

        foreach (string vidKeyName in usb.GetSubKeyNames()
                     .Where(n => n.StartsWith("VID_33C3&", StringComparison.OrdinalIgnoreCase)))
        {
            using RegistryKey? vidKey = usb.OpenSubKey(vidKeyName);
            if (vidKey is null)
                continue;
            foreach (string instance in vidKey.GetSubKeyNames())
            {
                using RegistryKey? instanceKey = vidKey.OpenSubKey(instance);
                using RegistryKey? parameters = instanceKey?.OpenSubKey("Device Parameters");
                if (parameters?.GetValue("PortName") is string name && !string.IsNullOrWhiteSpace(name)
                    && isPresent(@"USB\" + vidKeyName + "\\" + instance))
                    return name;
            }
        }

        // Ne jamais deviner : écrire des trames LCD sur un autre périphérique série
        // peut le perturber. L'appelant affiche alors « aucun port série détecté ».
        return null;
    }

    internal const string SettingsKeyPath = @"Software\EcranLCD";
    private const string DefaultImageFileName = "defaut.png";
    private const string LegacyImageFileName = "image.jpg";

    internal static string ResolveDefaultImage(string? directory = null)
    {
        directory ??= AppContext.BaseDirectory;
        string image = Path.Combine(directory, DefaultImageFileName);
        string legacyImage = Path.Combine(directory, LegacyImageFileName);
        return File.Exists(image) || !File.Exists(legacyImage) ? image : legacyImage;
    }

    // Chemin de l'image choisie via le menu (mémorisé pour les démarrages suivants).
    internal static string? LoadImagePath()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("ImagePath") as string is { Length: > 0 } path ? path : null;
    }

    internal static void SaveImagePath(string path)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("ImagePath", path, RegistryValueKind.String);
    }

    // Diaporama : dossier d'images, durée d'affichage et activation, mémorisés.
    internal const int MinSlideshowSeconds = 2;
    internal const int MaxSlideshowSeconds = 3600;
    internal const int DefaultSlideshowSeconds = 30;

    internal static int NormalizeSlideshowSeconds(int seconds) =>
        Math.Clamp(seconds, MinSlideshowSeconds, MaxSlideshowSeconds);

    // Dossier par défaut des captures et du diaporama, à côté de l'exécutable.
    internal static string DefaultSlideshowFolder => Path.Combine(AppContext.BaseDirectory, "Diaporama");

    internal static string LoadSlideshowFolder()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("SlideshowFolder") as string is { Length: > 0 } folder
            ? folder
            : DefaultSlideshowFolder;
    }

    internal static void SaveSlideshowFolder(string? folder)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        if (string.IsNullOrWhiteSpace(folder) || string.Equals(Path.TrimEndingDirectorySeparator(folder),
                DefaultSlideshowFolder, StringComparison.OrdinalIgnoreCase))
            key.DeleteValue("SlideshowFolder", false);
        else
            key.SetValue("SlideshowFolder", folder, RegistryValueKind.String);
    }

    // Capture d'écran F7 (cadre 360 × 960 déplaçable), désactivée par défaut.
    internal static bool LoadCaptureHotkeyEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("CaptureHotkeyEnabled") is int value && value != 0;
    }

    internal static void SaveCaptureHotkeyEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("CaptureHotkeyEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    // Nom de fichier unique : Capture_AAAA-MM-JJ_HH-MM-SS.png (suffixe _2, _3… si besoin).
    internal static string NextCapturePath(string folder, DateTime time)
    {
        string stem = "Capture_" + time.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
        string path = Path.Combine(folder, stem + ".png");
        for (int suffix = 2; File.Exists(path); suffix++)
            path = Path.Combine(folder, stem + "_" + suffix + ".png");
        return path;
    }

    // Enregistre la capture en PNG 360 × 960 dans le dossier du diaporama.
    internal static string SaveCaptureImage(Bitmap bitmap, string folder)
    {
        Directory.CreateDirectory(folder);
        string path = NextCapturePath(folder, DateTime.Now);
        bitmap.Save(path, ImageFormat.Png);
        return path;
    }

    internal static int LoadSlideshowSeconds()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("SlideshowSeconds") is int seconds
            ? NormalizeSlideshowSeconds(seconds)
            : DefaultSlideshowSeconds;
    }

    internal static void SaveSlideshowSeconds(int seconds)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("SlideshowSeconds", NormalizeSlideshowSeconds(seconds), RegistryValueKind.DWord);
    }

    internal static bool LoadSlideshowEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("SlideshowEnabled") is int value && value != 0;
    }

    internal static void SaveSlideshowEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("SlideshowEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    // Position suivante dans le dossier : le diaporama reprend où il s'était arrêté.
    internal static int LoadSlideshowIndex()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("SlideshowIndex") is int index && index >= 0 ? index : 0;
    }

    internal static void SaveSlideshowIndex(int index)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("SlideshowIndex", Math.Max(0, index), RegistryValueKind.DWord);
    }

    // Images du dossier (dossier seul, sans les sous-dossiers), triées naturellement :
    // image2.jpg avant image10.jpg.
    internal static string[] ListSlideshowImages(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            return Array.Empty<string>();

        try
        {
            return Directory.EnumerateFiles(folder)
                .Where(IsSlideshowImage)
                .OrderBy(Path.GetFileName, Comparer<string?>.Create(
                    (left, right) => CompareSlideshowNames(left ?? string.Empty, right ?? string.Empty)))
                .ToArray();
        }
        catch (Exception ex)
        {
            WriteLog("diaporama (dossier) : " + ex.Message);
            return Array.Empty<string>();
        }
    }

    internal static bool IsSlideshowImage(string path) => Path.GetExtension(path).ToLowerInvariant()
        is ".jpg" or ".jpeg" or ".png" or ".bmp" or ".gif";

    // Comparaison « naturelle » des noms de fichiers : les nombres sont comparés
    // par leur valeur, le reste sans tenir compte de la casse.
    internal static int CompareSlideshowNames(string left, string right)
    {
        int i = 0;
        int j = 0;
        while (i < left.Length && j < right.Length)
        {
            if (char.IsAsciiDigit(left[i]) && char.IsAsciiDigit(right[j]))
            {
                int startLeft = i;
                int startRight = j;
                while (i < left.Length && char.IsAsciiDigit(left[i]))
                    i++;
                while (j < right.Length && char.IsAsciiDigit(right[j]))
                    j++;

                string a = left[startLeft..i].TrimStart('0');
                string b = right[startRight..j].TrimStart('0');
                if (a.Length != b.Length)
                    return a.Length - b.Length;
                int digits = string.CompareOrdinal(a, b);
                if (digits != 0)
                    return digits;
                continue;
            }

            int letters = char.ToUpperInvariant(left[i]).CompareTo(char.ToUpperInvariant(right[j]));
            if (letters != 0)
                return letters;
            i++;
            j++;
        }

        return (left.Length - i) - (right.Length - j);
    }

    // Zone de chaque image (fractions), mémorisée par chemin complet.
    internal static ImageCrop? LoadImageCrop(string path, string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveSettingsPath(root));
        string identity = CropIdentity(path);
        if (key?.GetValue(CropValueName(identity)) is string saved
            && ImageCrop.TryParse(saved, out ImageCrop specificCrop))
            return specificCrop;

        // Les profils des anciennes versions ne contiennent qu'un seul cadrage.
        if (key?.GetValue("CropPath") is not string cropPath
            || !string.Equals(CropIdentity(cropPath), identity, StringComparison.Ordinal))
            return null;
        return key.GetValue("CropRect") is string text && ImageCrop.TryParse(text, out ImageCrop crop)
            ? crop
            : null;
    }

    internal static void SaveImageCrop(string path, ImageCrop? crop, string? root = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
        string identity = CropIdentity(path);
        if (crop is { IsValid: true } value)
        {
            key.SetValue(CropValueName(identity), value.ToString(), RegistryValueKind.String);
            return;
        }

        key.DeleteValue(CropValueName(identity), false);
        if (key.GetValue("CropPath") is string cropPath
            && string.Equals(CropIdentity(cropPath), identity, StringComparison.Ordinal))
        {
            key.DeleteValue("CropPath", false);
            key.DeleteValue("CropRect", false);
        }
    }

    private static string CropIdentity(string path)
    {
        try
        {
            return Path.GetFullPath(path).ToUpperInvariant();
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // Un ancien profil peut contenir un chemin qui n'est plus valide.
            return path.ToUpperInvariant();
        }
    }

    private static string CropValueName(string identity) =>
        "Crop_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));

    // Dernière couleur choisie (0xRRGGBB), réappliquée au démarrage et au rallumage.
    internal static int? LoadArgbColor()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("ArgbColor") is int value ? value : null;
    }

    internal static void SaveArgbColor(int packed)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("ArgbColor", packed, RegistryValueKind.DWord);
    }

    // Couleurs propres aux zones ARGB (format « board:2=FF0000;gpu:6=00FF00 »).
    internal static IReadOnlyDictionary<string, int> LoadArgbZoneColors()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return ArgbLighting.ParseZoneColors(key?.GetValue("ArgbZones") as string);
    }

    internal static void SaveArgbZoneColor(string zoneId, int packed)
    {
        if (!ArgbZone.TryParse(zoneId, out ArgbZone zone))
            return;
        var colors = new Dictionary<string, int>(LoadArgbZoneColors(), StringComparer.OrdinalIgnoreCase);
        colors[zone.Id] = packed & 0xFFFFFF;
        SaveArgbZoneColors(colors);
    }

    internal static void SaveArgbZoneColors(IReadOnlyDictionary<string, int> colors)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        string text = ArgbLighting.FormatZoneColors(colors);
        if (text.Length > 0)
            key.SetValue("ArgbZones", text, RegistryValueKind.String);
        else
            key.DeleteValue("ArgbZones", false);
    }

    internal static void ClearArgbZoneColors()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath, writable: true);
        key?.DeleteValue("ArgbZones", false);
        key?.DeleteValue("ArgbPalette", false);
    }

    // Palette de référence de la dernière image choisie.
    // Sans ArgbPalette (version précédente), reprend les couleurs propres aux zones.
    internal static IReadOnlyList<int> LoadArgbPalette()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        IReadOnlyList<int> palette = ArgbImagePalette.ParsePalette(key?.GetValue("ArgbPalette") as string);
        if (palette.Count > 0)
            return palette;
        var colors = ArgbLighting.ParseZoneColors(key?.GetValue("ArgbZones") as string);
        return colors.Values.Distinct().Take(8).ToList();
    }

    internal static void SaveArgbPalette(IReadOnlyList<int> palette)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        string text = ArgbImagePalette.FormatPalette(palette);
        if (text.Length > 0)
            key.SetValue("ArgbPalette", text, RegistryValueKind.String);
        else
            key.DeleteValue("ArgbPalette", false);
    }

    // Voyant d'activité disque sur la zone ARGB choisie (Top Side du GPU par défaut).
    internal static bool LoadDiskActivityLight()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("DiskActivityLight") is int value && value != 0;
    }

    internal static void SaveDiskActivityLight(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("DiskActivityLight", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    // Zone utilisée par le voyant d'activité disque (par défaut le « Top Side » du GPU).
    internal static string LoadDiskLightZone()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return ArgbLighting.NormalizeDiskLightZone(key?.GetValue("DiskLightZone") as string);
    }

    internal static void SaveDiskLightZone(string zoneId)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("DiskLightZone", ArgbLighting.NormalizeDiskLightZone(zoneId),
            RegistryValueKind.String);
    }

    // Couleurs du voyant disque : lecture, écriture et lecture/écriture simultanées.
    internal static int LoadDiskLightColor(DiskLightColorSlot slot)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        int fallback = slot switch
        {
            DiskLightColorSlot.Read => ArgbLighting.DefaultDiskReadPacked,
            DiskLightColorSlot.Write => ArgbLighting.DefaultDiskWritePacked,
            _ => ArgbLighting.DefaultDiskBothPacked,
        };
        return key?.GetValue(DiskLightColorValueName(slot)) is int value ? value & 0xFFFFFF : fallback;
    }

    internal static void SaveDiskLightColor(DiskLightColorSlot slot, int packed)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue(DiskLightColorValueName(slot), packed & 0xFFFFFF, RegistryValueKind.DWord);
    }

    private static string DiskLightColorValueName(DiskLightColorSlot slot) => slot switch
    {
        DiskLightColorSlot.Read => "DiskLightReadColor",
        DiskLightColorSlot.Write => "DiskLightWriteColor",
        _ => "DiskLightBothColor",
    };

    // Alarme de surchauffe : activée ou non, et seuil de déclenchement (60-100 °C).
    internal static bool LoadAlarmEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("AlarmEnabled") is not int value || value != 0;
    }

    internal static void SaveAlarmEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("AlarmEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    // Seuils de l'alarme par composant (l'ancienne valeur unique sert de repli).
    internal static (int Cpu, int Gpu, int Ssd) LoadAlarmThresholds()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        int legacy = key?.GetValue("AlarmThreshold") is int old ? old : -1;

        int Read(string name, int fallback)
        {
            int value = key?.GetValue(name) is int stored ? stored
                : legacy > 0 ? legacy
                : fallback;
            return Math.Clamp(value, ThermalInfo.MinThreshold, ThermalInfo.MaxThreshold);
        }

        return (Read("AlarmCpu", ThermalInfo.DefaultCpuThreshold),
            Read("AlarmGpu", ThermalInfo.DefaultGpuThreshold),
            Read("AlarmSsd", ThermalInfo.DefaultSsdThreshold));
    }

    internal static void SaveAlarmThresholds(int cpu, int gpu, int ssd)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("AlarmCpu", Math.Clamp(cpu,
            ThermalInfo.MinThreshold, ThermalInfo.MaxThreshold), RegistryValueKind.DWord);
        key.SetValue("AlarmGpu", Math.Clamp(gpu,
            ThermalInfo.MinThreshold, ThermalInfo.MaxThreshold), RegistryValueKind.DWord);
        key.SetValue("AlarmSsd", Math.Clamp(ssd,
            ThermalInfo.MinThreshold, ThermalInfo.MaxThreshold), RegistryValueKind.DWord);
        key.DeleteValue("AlarmThreshold", false); // remplacé par les trois seuils
    }

    internal const double MinRefreshIntervalSeconds = 0.1;
    internal const double MaxRefreshIntervalSeconds = 60.0;

    internal static double NormalizeRefreshInterval(double seconds) =>
        double.IsFinite(seconds)
            ? Math.Clamp(seconds, MinRefreshIntervalSeconds, MaxRefreshIntervalSeconds)
            : 0.5;

    internal static int RefreshIntervalMilliseconds(double seconds) =>
        (int)Math.Round(NormalizeRefreshInterval(seconds) * 1000);

    // Fréquence de rafraîchissement (en secondes), mémorisée dans le registre.
    internal static double LoadRefreshInterval()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        if (key?.GetValue("RefreshInterval") is string value
            && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds))
            return NormalizeRefreshInterval(seconds);
        return 0.5;
    }

    internal static void SaveRefreshInterval(double seconds)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("RefreshInterval", Math.Round(seconds, 2).ToString("0.##", CultureInfo.InvariantCulture),
            RegistryValueKind.String);
    }

    // Alignement de la pile de tableaux (haut ou bas), mémorisé dans le registre.
    internal static PanelAlignment LoadPanelAlignment()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("PanelAlignment") as string == "Bottom"
            ? PanelAlignment.Bottom
            : PanelAlignment.Top;
    }

    internal static void SavePanelAlignment(PanelAlignment alignment)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("PanelAlignment", alignment == PanelAlignment.Bottom ? "Bottom" : "Top",
            RegistryValueKind.String);
    }

    internal static int ParsePanelWidthPercent(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
            ? Math.Clamp(width, MinPanelWidthPercent, MaxPanelWidthPercent)
            : MaxPanelWidthPercent;
    }

    internal static int LoadPanelWidthPercent()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return ParsePanelWidthPercent(key?.GetValue("PanelWidthPercent")?.ToString());
    }

    internal static void SavePanelWidthPercent(int widthPercent)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("PanelWidthPercent",
            Math.Clamp(widthPercent, MinPanelWidthPercent, MaxPanelWidthPercent), RegistryValueKind.DWord);
    }

    internal static int ParsePanelTransparency(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int transparency)
            ? Math.Clamp(transparency, MinPanelTransparency, MaxPanelTransparency)
            : MinPanelTransparency;
    }

    internal static int LoadPanelTransparency()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return ParsePanelTransparency(key?.GetValue("PanelTransparency")?.ToString());
    }

    internal static void SavePanelTransparency(int transparency)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("PanelTransparency",
            Math.Clamp(transparency, MinPanelTransparency, MaxPanelTransparency), RegistryValueKind.DWord);
    }

    // Tableaux affichés, mémorisés dans le registre (liste de noms séparés par des virgules).
    internal static PanelKind LoadVisiblePanels()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        if (key?.GetValue("VisiblePanels") is not string value)
            return DefaultVisiblePanels; // le tableau FPS et les capteurs optionnels sont masqués par défaut

        PanelKind panels = PanelKind.None;
        foreach (string name in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Enum.TryParse(name, true, out PanelKind kind))
                panels |= kind;
        }
        // Le FPS est réservé au mode performance : il n'est plus un tableau à part.
        return NormalizeVisiblePanels(panels & ~PanelKind.Fps);
    }

    // Ordre des tableaux, mémorisé dans le registre ; le bandeau du mode performance
    // reste toujours en tête.
    internal static PanelKind[] LoadPanelOrder()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        var order = new List<PanelKind>();
        if (key?.GetValue("PanelOrder") is string text)
        {
            foreach (string name in text.Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (Enum.TryParse(name, true, out PanelKind kind))
                    order.Add(kind);
            }
        }

        PanelKind[] complete = CompletePanelOrder(order);
        return [PanelKind.Performance, .. complete.Where(kind => kind != PanelKind.Performance)];
    }

    private static PanelKind[] CompletePanelOrder(IEnumerable<PanelKind> savedOrder)
    {
        var order = savedOrder.Where(kind => DefaultPanelOrder.Contains(kind)).Distinct().ToList();
        foreach (PanelKind kind in DefaultPanelOrder)
        {
            if (order.Contains(kind))
                continue;
            // Insère le tableau manquant après son prédécesseur par défaut le plus proche.
            int insert = 0;
            for (int i = Array.IndexOf(DefaultPanelOrder, kind) - 1; i >= 0; i--)
            {
                int position = order.IndexOf(DefaultPanelOrder[i]);
                if (position >= 0)
                {
                    insert = position + 1;
                    break;
                }
            }
            order.Insert(insert, kind);
        }

        return order.ToArray();
    }

    internal static PanelLayout? LoadGameLayout(string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveSettingsPath(root));
        if (key?.GetValue("GameLayout") is not string stored)
            return null;

        try
        {
            PanelLayout? layout = JsonSerializer.Deserialize<PanelLayout>(stored);
            return layout?.Order is { Length: > 0 } ? NormalizePanelLayout(layout, gaming: true) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static PanelLayout SaveGameLayout(PanelLayout layout, string? root = null)
    {
        PanelLayout normalized = NormalizePanelLayout(layout, gaming: true);
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
        key.SetValue("GameLayout", JsonSerializer.Serialize(normalized), RegistryValueKind.String);
        return normalized;
    }

    private static PanelLayout NormalizePanelLayout(PanelLayout layout, bool gaming) => layout with
    {
        Order = CompletePanelOrder(layout.Order),
        Visible = NormalizeVisiblePanels(layout.Visible & (gaming
            ? PanelKind.All | PanelKind.Performance | PanelKind.CpuCores
            : (PanelKind.All & ~PanelKind.Fps) | PanelKind.CpuCores)),
        AutoHeight = layout.AutoHeight & DefaultAutoHeightPanels,
        CpuCoresColumns = Math.Clamp(layout.CpuCoresColumns, MinCpuCoresColumns, MaxCpuCoresColumns),
        Alignment = layout.Alignment == PanelAlignment.Bottom ? PanelAlignment.Bottom : PanelAlignment.Top,
        WidthPercent = Math.Clamp(layout.WidthPercent, MinPanelWidthPercent, MaxPanelWidthPercent),
        Transparency = Math.Clamp(layout.Transparency, MinPanelTransparency, MaxPanelTransparency),
    };

    internal static ScreenRotation.Screen[] DefaultScreens(PanelLayout desktop,
        bool rotate = false, int seconds = ScreenRotation.DefaultSeconds)
    {
        return
        [
            new(desktop, true, seconds),
            new(WithPanels(desktop, PanelKind.Network, PanelKind.NetworkAdvanced, PanelKind.DailyTraffic),
                rotate, seconds),
            new(WithPanels(desktop, PanelKind.Temperature, PanelKind.Fans, PanelKind.Storage),
                rotate, seconds),
        ];

        static PanelLayout WithPanels(PanelLayout layout, params PanelKind[] panels)
        {
            PanelKind visible = panels.Aggregate(PanelKind.None, (set, panel) => set | panel);
            PanelKind[] order = panels.Concat(DefaultPanelOrder.Where(kind => !panels.Contains(kind))).ToArray();
            return layout with { Order = order, Visible = visible, AutoHeight = layout.AutoHeight & visible };
        }
    }

    internal static ScreenRotation.Screen[] LoadScreens(PanelLayout desktop, string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveSettingsPath(root));
        if (key?.GetValue("LcdScreens") is string stored)
        {
            try
            {
                var screens = JsonSerializer.Deserialize<ScreenRotation.Screen[]>(stored);
                if (screens is { Length: ScreenRotation.ScreenCount }
                    && screens.All(screen => screen?.Layout?.Order is { Length: > 0 }))
                    return screens.Select(NormalizeScreen).ToArray();
            }
            catch (JsonException)
            {
                // Une valeur illisible ne doit pas empêcher l'affichage du bureau.
            }
        }

        bool legacyRotation = key?.GetValue("SceneRotationEnabled") is 1;
        int seconds = key?.GetValue("SceneRotationSeconds") is int previous
            ? previous : ScreenRotation.DefaultSeconds;
        return DefaultScreens(desktop, legacyRotation, seconds).Select(NormalizeScreen).ToArray();
    }

    internal static ScreenRotation.Screen[] SaveScreens(ScreenRotation.Screen[] screens, string? root = null)
    {
        if (screens.Length != ScreenRotation.ScreenCount)
            throw new ArgumentException("Il faut exactement trois écrans.", nameof(screens));

        ScreenRotation.Screen[] normalized = screens.Select(NormalizeScreen).ToArray();
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
        key.SetValue("LcdScreens", JsonSerializer.Serialize(normalized), RegistryValueKind.String);
        key.DeleteValue("SceneRotationEnabled", throwOnMissingValue: false);
        key.DeleteValue("SceneRotationSeconds", throwOnMissingValue: false);
        return normalized;
    }

    private static ScreenRotation.Screen NormalizeScreen(ScreenRotation.Screen screen) => screen with
    {
        Layout = NormalizePanelLayout(screen.Layout, gaming: false),
        Seconds = Math.Clamp(screen.Seconds, ScreenRotation.MinSeconds, ScreenRotation.MaxSeconds),
    };

    internal static void SavePanelOrder(IEnumerable<PanelKind> order)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("PanelOrder",
            string.Join(",", order.Where(kind => kind != PanelKind.Performance)
                .Select(kind => kind.ToString())),
            RegistryValueKind.String);
    }

    // Tableaux concernés par la hauteur automatique (étirement pour occuper l'écran).
    internal const PanelKind DefaultAutoHeightPanels = PanelKind.Network | PanelKind.System;

    internal static bool IsAutoHeightPanel(PanelKind kind) =>
        kind == PanelKind.Network || kind == PanelKind.System;

    // Lecture de la valeur AutoHeightPanels : absente = comportement par défaut,
    // vide = aucun tableau étiré, sinon les noms des tableaux activés.
    internal static PanelKind ParseAutoHeightPanels(string? value)
    {
        if (value is null)
            return DefaultAutoHeightPanels;

        PanelKind panels = PanelKind.None;
        foreach (string name in value.Split(',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Enum.TryParse(name, true, out PanelKind kind) && IsAutoHeightPanel(kind))
                panels |= kind;
        }
        return panels;
    }

    internal static PanelKind LoadAutoHeightPanels()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return ParseAutoHeightPanels(key?.GetValue("AutoHeightPanels") as string);
    }

    internal static void SaveAutoHeightPanels(PanelKind panels)
    {
        var names = new List<string>();
        if ((panels & PanelKind.Network) != 0)
            names.Add(nameof(PanelKind.Network));
        if ((panels & PanelKind.System) != 0)
            names.Add(nameof(PanelKind.System));

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("AutoHeightPanels", string.Join(",", names), RegistryValueKind.String);
    }

    // Lecture de CpuCoresColumns : 1 par défaut, 2 accepté, le reste est borné.
    internal static int ParseCpuCoresColumns(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int columns)
            ? Math.Clamp(columns, MinCpuCoresColumns, MaxCpuCoresColumns)
            : MinCpuCoresColumns;
    }

    internal static int LoadCpuCoresColumns()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return ParseCpuCoresColumns(key?.GetValue("CpuCoresColumns")?.ToString());
    }

    internal static void SaveCpuCoresColumns(int columns)
    {
        columns = Math.Clamp(columns, MinCpuCoresColumns, MaxCpuCoresColumns);
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("CpuCoresColumns", columns.ToString(CultureInfo.InvariantCulture),
            RegistryValueKind.String);
    }

    internal static void SaveVisiblePanels(PanelKind panels)
    {
        panels = NormalizeVisiblePanels(panels);
        var names = new List<string>();
        foreach (PanelKind kind in PanelOrder)
        {
            if ((panels & kind) != 0)
                names.Add(kind.ToString());
        }

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("VisiblePanels", string.Join(",", names), RegistryValueKind.String);
    }

    // Mode performance pendant les parties (actif par défaut).
    internal static bool LoadPerformanceMode()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("PerformanceMode") is not int value || value != 0;
    }

    internal static void SavePerformanceMode(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("PerformanceMode", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    internal const int MaxSleepMinutes = 7 * 24 * 60; // une semaine, sans débordement int

    internal static int NormalizeSleepMinutes(int minutes) =>
        Math.Clamp(minutes, 0, MaxSleepMinutes);

    // Délai de mise en veille en minutes (0 = désactivé, 1 h par défaut).
    internal static int LoadSleepMinutes()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("MonitorSleepMinutes") is int minutes
            ? NormalizeSleepMinutes(minutes)
            : 60;
    }

    internal static void SaveSleepMinutes(int minutes)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("MonitorSleepMinutes", NormalizeSleepMinutes(minutes), RegistryValueKind.DWord);
    }

    // Écran(s) concerné(s) par la mise en veille : boîtier, ordinateur ou les deux.
    internal static SleepTarget LoadSleepTarget()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return (key?.GetValue("SleepTarget") as string) switch
        {
            nameof(SleepTarget.Case) => SleepTarget.Case,
            nameof(SleepTarget.Computer) => SleepTarget.Computer,
            _ => SleepTarget.Both,
        };
    }

    internal static void SaveSleepTarget(SleepTarget target)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("SleepTarget", target.ToString(), RegistryValueKind.String);
    }

    // Plage horaire de la mise en veille : 24 h sur 24 h ou seulement de 21 h à 7 h.
    internal static SleepWindow LoadSleepWindow()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("SleepWindow") as string == nameof(SleepWindow.Always)
            ? SleepWindow.Always
            : SleepWindow.Night;
    }

    internal static void SaveSleepWindow(SleepWindow window)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("SleepWindow", window.ToString(), RegistryValueKind.String);
    }

    // Thème d'affichage mémorisé (Classique, Néon, Néon rose, Hologramme).
    internal static string LoadThemeName()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("Theme") as string ?? "Classique";
    }

    internal static void SaveThemeName(string name)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("Theme", name, RegistryValueKind.String);
    }

    // Éclairage ARGB : état « coupé » mémorisé, et présence du profil de restauration.
    internal static bool LoadArgbOff()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        return key?.GetValue("ArgbOff") is int value && value != 0;
    }

    internal static void SaveArgbOff(bool off)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("ArgbOff", off ? 1 : 0, RegistryValueKind.DWord);
    }

    // Choix de l'utilisateur pour l'éclairage : "On", "Off" ou "Auto".
    internal static string LoadArgbMode()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath);
        if (key?.GetValue("ArgbMode") is string mode && ArgbModes.Contains(mode))
            return mode;
        return LoadArgbOff() ? "Off" : "On";
    }

    internal static void SaveArgbMode(string mode)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath);
        key.SetValue("ArgbMode", mode, RegistryValueKind.String);
    }

    private static readonly string[] ArgbModes = { "On", "Off", "Auto" };

    // Démarrage avec Windows : réglage de profil, synchronisé avec la clé Run.
    internal static bool? LoadStartupEnabled(string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveSettingsPath(root));
        return key?.GetValue("StartupEnabled") is int value ? value != 0 : null;
    }

    internal static void SaveStartupEnabled(bool enabled, string? root = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
        key.SetValue("StartupEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    internal static void ApplyStartupSetting(bool enabled)
    {
        if (IsStartupInstalled() == enabled)
            return;
        if (enabled)
            InstallStartup(null);
        else
            UninstallStartup();
    }

    // Consigne manuelle du refroidissement par canal (absente = automatique).
    internal static int? LoadCoolingSpeed(string channel, string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveSettingsPath(root));
        return key?.GetValue("Cooling" + channel + "Speed") is int percent
            && percent is >= 1 and <= 100
            ? percent
            : null;
    }

    internal static void SaveCoolingSpeed(string channel, int? percent, string? root = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
        string name = "Cooling" + channel + "Speed";
        if (percent is int value)
            key.SetValue(name, Math.Clamp(value, 1, 100), RegistryValueKind.DWord);
        else
            key.DeleteValue(name, throwOnMissingValue: false);
    }

    // Plage de l'extinction automatique de l'éclairage : 21 h → 7 h.
    internal static bool IsWithinArgbAutoWindow()
    {
        int hour = DateTime.Now.Hour;
        return hour >= 21 || hour < 7;
    }

    // Temps d'inactivité (souris + clavier), en millisecondes.
    internal static uint GetIdleMilliseconds()
    {
        var info = new NativeMethods.LastInputInfo
        {
            Size = (uint)Marshal.SizeOf<NativeMethods.LastInputInfo>(),
        };
        if (!NativeMethods.GetLastInputInfo(ref info))
            return 0;
        return unchecked((uint)Environment.TickCount - info.Time);
    }

    // Éteint l'écran du PC (il se rallume au prochain mouvement de souris ou frappe).
    internal static void TurnOffMonitor()
    {
        const uint wmSysCommand = 0x0112;
        const int scMonitorPower = 0xF170;
        NativeMethods.SendMessage(new IntPtr(0xFFFF), wmSysCommand,
            new IntPtr(scMonitorPower), new IntPtr(2));
    }

    // Rallume l'écran du PC (utilisé par l'alarme de surchauffe).
    internal static void TurnOnMonitor()
    {
        const uint wmSysCommand = 0x0112;
        const int scMonitorPower = 0xF170;
        NativeMethods.SendMessage(new IntPtr(0xFFFF), wmSysCommand,
            new IntPtr(scMonitorPower), new IntPtr(-1));
    }

    internal static bool IsWithinSleepWindow(SleepWindow window)
    {
        if (window == SleepWindow.Always)
            return true;
        int hour = DateTime.Now.Hour;
        return hour >= 21 || hour < 7;
    }

    internal static SleepStatus BuildSleepStatus(int minutes, SleepTarget target, SleepWindow window,
        bool sleeping)
    {
        bool inWindow = IsWithinSleepWindow(window);
        int total = minutes * 60;
        int remaining = 0;
        if (minutes > 0 && inWindow && !sleeping)
        {
            uint idle = GetIdleMilliseconds();
            remaining = Math.Max(0, total - (int)(idle / 1000));
        }

        return new SleepStatus(minutes > 0, inWindow, sleeping, remaining, total, target);
    }

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "EcranLCD";

    // Les profils personnalisés sont copiés sous HKCU\Software\EcranLCD\Profiles.
    // Le profil « Par défaut » est défini par l'application et ne peut pas être écrasé.
    internal const string DefaultProfileName = "Par défaut";
    private const string ProfilesKeyName = "Profiles";

    private static string ResolveSettingsPath(string? root) => root ?? SettingsKeyPath;

    internal static bool IsDefaultProfile(string name) =>
        string.Equals(name, DefaultProfileName, StringComparison.OrdinalIgnoreCase);

    internal static string? ValidateProfileName(string? name, string? sourceProfile = null)
    {
        string value = name?.Trim() ?? string.Empty;
        if (value.Length == 0)
            return "Indiquez un nom de profil.";
        if (IsDefaultProfile(value))
            return "Le nom « Par défaut » est réservé au profil en lecture seule.";
        if (value.Length > 60)
            return "Nom trop long (60 caractères maximum).";
        if (value.Contains('\\'))
            return "Le nom ne peut pas contenir de barre oblique inversée.";
        if (value.EndsWith('.') || value.EndsWith(' '))
            return "Le nom ne peut pas se terminer par un point ou une espace.";
        if (string.Equals(value, sourceProfile, StringComparison.OrdinalIgnoreCase))
            return "Choisissez un nom différent de celui du profil en cours.";
        return null;
    }

    internal static string LoadProfileName(string? root = null)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ResolveSettingsPath(root));
        return key?.GetValue("ProfileName") as string is { Length: > 0 } name
            ? name
            : DefaultProfileName;
    }

    internal static void SaveProfileName(string name, string? root = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
        key.SetValue("ProfileName", name, RegistryValueKind.String);
    }

    internal static void RenameCurrentProfile(string name, string? root = null)
    {
        string current = LoadProfileName(root);
        if (IsDefaultProfile(current))
            throw new InvalidOperationException("Le profil « Par défaut » est en lecture seule.");
        if (ValidateProfileName(name) is { } error)
            throw new ArgumentException(error, nameof(name));
        name = name.Trim();
        if (string.Equals(name, current, StringComparison.Ordinal))
            return;
        if (!string.Equals(name, current, StringComparison.OrdinalIgnoreCase) && ProfileExists(name, root))
            throw new IOException("Un profil porte déjà le nom « " + name + " ».");

        SnapshotActiveToProfile(current, root);
        using RegistryKey profiles = Registry.CurrentUser.OpenSubKey(
            ResolveSettingsPath(root) + "\\" + ProfilesKeyName, writable: true)
            ?? throw new IOException("Les profils sont introuvables dans le registre.");
        string original = profiles.GetSubKeyNames().FirstOrDefault(candidate =>
            string.Equals(candidate, current, StringComparison.OrdinalIgnoreCase))
            ?? throw new IOException("Le profil en cours est introuvable.");

        RenameProfileKey(profiles.Handle, original, name);
        try
        {
            SaveProfileName(name, root);
        }
        catch (Exception failure)
        {
            try
            {
                RenameProfileKey(profiles.Handle, name, original);
            }
            catch (Exception rollback)
            {
                throw new AggregateException("Le nom d’origine du profil n’a pas pu être rétabli.", failure, rollback);
            }
            throw;
        }
    }

    private static void RenameProfileKey(SafeRegistryHandle profiles, string current, string name)
    {
        if (string.Equals(current, name, StringComparison.Ordinal))
            return;
        if (!string.Equals(current, name, StringComparison.OrdinalIgnoreCase))
        {
            RenameRegistryKey(profiles, current, name);
            return;
        }

        // Windows refuse de renommer directement une clé si seule la casse change.
        string temporary = ".renommage-" + Guid.NewGuid().ToString("N");
        RenameRegistryKey(profiles, current, temporary);
        try
        {
            RenameRegistryKey(profiles, temporary, name);
        }
        catch (Exception failure)
        {
            try
            {
                RenameRegistryKey(profiles, temporary, current);
            }
            catch (Exception rollback)
            {
                throw new AggregateException("Le nom d’origine du profil n’a pas pu être rétabli.", failure, rollback);
            }
            throw;
        }
    }

    private static void RenameRegistryKey(SafeRegistryHandle profiles, string current, string name)
    {
        int error = RegRenameKey(profiles, current, name);
        if (error != 0)
            throw new System.ComponentModel.Win32Exception(error);
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int RegRenameKey(SafeRegistryHandle key, string subKey, string newName);

    internal static bool ProfileExists(string name, string? root = null)
    {
        if (IsDefaultProfile(name))
            return true;
        string path = ResolveSettingsPath(root);
        using RegistryKey? profiles = Registry.CurrentUser.OpenSubKey(path + "\\" + ProfilesKeyName);
        using RegistryKey? profile = profiles?.OpenSubKey(name);
        return profile is not null;
    }

    internal static string[] ListProfiles(string? root = null)
    {
        string path = ResolveSettingsPath(root);
        var names = new List<string> { DefaultProfileName };
        string current = LoadProfileName(root);
        if (!names.Contains(current, StringComparer.OrdinalIgnoreCase))
            names.Add(current);
        using (RegistryKey? profiles = Registry.CurrentUser.OpenSubKey(path + "\\" + ProfilesKeyName))
        {
            if (profiles is not null)
            {
                foreach (string name in profiles.GetSubKeyNames())
                {
                    if (!names.Contains(name, StringComparer.OrdinalIgnoreCase))
                        names.Add(name);
                }
            }
        }

        return names
            .OrderBy(name => IsDefaultProfile(name) ? 0 : 1)
            .ThenBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    // Copie toutes les valeurs et sous-clés de réglage actifs dans le profil
    // (ProfileName, Profiles et Stats exclus). Les valeurs sont lues sans expansion
    // et la destination est restaurée sur erreur.
    internal static void SnapshotActiveToProfile(string name, string? root = null)
    {
        if (IsDefaultProfile(name))
            return;
        string path = ResolveSettingsPath(root);
        using RegistryKey active = Registry.CurrentUser.CreateSubKey(path);
        SaveProfileSnapshot(name, ReadProfileSnapshot(active, root: true), root);
    }

    internal static void CreateAndActivateProfile(string name, string? root = null, bool duplicateCurrent = false)
    {
        string current = LoadProfileName(root);
        if (ValidateProfileName(name, duplicateCurrent ? current : null) is { } error)
            throw new ArgumentException(error, nameof(name));
        name = name.Trim();

        ProfileSnapshot snapshot = DefaultProfileSettings();
        if (!IsDefaultProfile(current))
        {
            using RegistryKey active = Registry.CurrentUser.CreateSubKey(ResolveSettingsPath(root));
            ProfileSnapshot currentSettings = ReadProfileSnapshot(active, root: true);
            SaveProfileSnapshot(current, currentSettings, root);
            if (duplicateCurrent)
                snapshot = currentSettings;
        }
        SaveProfileSnapshot(name, snapshot, root);
        if (!LoadProfileIntoActive(name, root, activate: true))
            throw new IOException("Impossible de charger le nouveau profil « " + name + " ».");
    }

    private static void SaveProfileSnapshot(string name, ProfileSnapshot snapshot, string? root)
    {
        string path = ResolveSettingsPath(root);
        bool existed = ProfileExists(name, root);

        try
        {
            using RegistryKey profile = Registry.CurrentUser.CreateSubKey(
                path + "\\" + ProfilesKeyName + "\\" + name);
            ReplaceProfileSnapshot(profile, snapshot, preserveProfileName: false,
                preserveSharedSubKeys: false);
        }
        catch (Exception error)
        {
            if (existed)
                throw;

            // ReplaceActiveProfileValues restaure les valeurs. Si la clé était
            // nouvelle, on retire aussi la coquille vide laissée par l'échec.
            try
            {
                using RegistryKey? profiles = Registry.CurrentUser.OpenSubKey(
                    path + "\\" + ProfilesKeyName, writable: true);
                profiles?.DeleteSubKey(name, throwOnMissingSubKey: false);
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException(
                    "La copie du profil a échoué et le profil incomplet n'a pas pu être supprimé.",
                    error, cleanupError);
            }
            throw;
        }
    }

    // Remplace les valeurs actives par celles du profil. Le nom actif ne change
    // que si l'appelant demande de basculer vers ce profil.
    internal static bool LoadProfileIntoActive(string name, string? root = null, bool activate = false)
    {
        if (IsDefaultProfile(name))
        {
            ResetSettingsToDefaults(root, activate);
            return true;
        }
        string path = ResolveSettingsPath(root);
        using RegistryKey? profile = Registry.CurrentUser.OpenSubKey(
            path + "\\" + ProfilesKeyName + "\\" + name);
        if (profile is null)
            return false;

        ProfileSnapshot snapshot = ReadProfileSnapshot(profile, root: true);
        if (activate)
            snapshot.Values["ProfileName"] = (name, RegistryValueKind.String);

        using RegistryKey active = Registry.CurrentUser.CreateSubKey(path);
        ReplaceProfileSnapshot(active, snapshot, preserveProfileName: true,
            preserveSharedSubKeys: true, preserveStartup: true);
        return true;
    }

    // Les réglages imbriqués (bandeau système, animation) suivent le profil ;
    // Profiles et Stats restent communs à toutes les sessions.
    private sealed class ProfileSnapshot
    {
        internal Dictionary<string, (object Value, RegistryValueKind Kind)> Values { get; } =
            new(StringComparer.OrdinalIgnoreCase);

        internal Dictionary<string, ProfileSnapshot> SubKeys { get; } =
            new(StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsSharedSubKey(string name) =>
        name.Equals(ProfilesKeyName, StringComparison.OrdinalIgnoreCase)
        || name.Equals("Stats", StringComparison.OrdinalIgnoreCase);

    private static ProfileSnapshot ReadProfileSnapshot(RegistryKey key, bool root,
        bool skipLegacyTraffic = false, bool filterSettings = true)
    {
        var snapshot = new ProfileSnapshot();
        foreach (string name in key.GetValueNames())
        {
            if (filterSettings && (name.Equals("ProfileName", StringComparison.OrdinalIgnoreCase)
                || (root && name.Equals("StartupEnabled", StringComparison.OrdinalIgnoreCase))
                || (skipLegacyTraffic && name.Equals("DailyTraffic", StringComparison.OrdinalIgnoreCase))))
                continue;
            object value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)
                ?? throw new IOException("Impossible de lire la valeur de profil « " + name + " ».");
            snapshot.Values.Add(name, (value, key.GetValueKind(name)));
        }

        foreach (string name in key.GetSubKeyNames())
        {
            if (filterSettings && root && IsSharedSubKey(name))
                continue;
            using RegistryKey? child = key.OpenSubKey(name);
            if (child is not null)
            {
                bool skipTraffic = root
                    && name.Equals("TaskbarMonitor", StringComparison.OrdinalIgnoreCase);
                snapshot.SubKeys.Add(name, ReadProfileSnapshot(child, root: false, skipTraffic, filterSettings));
            }
        }
        return snapshot;
    }

    private static void ReplaceProfileSnapshot(RegistryKey key, ProfileSnapshot snapshot,
        bool preserveProfileName, bool preserveSharedSubKeys, bool preserveStartup = false)
    {
        ReplaceActiveProfileValues(key, snapshot.Values, preserveProfileName, preserveStartup,
            () => ReplaceProfileSubKeys(key, snapshot.SubKeys, preserveSharedSubKeys ? IsSharedSubKey : null));
    }

    private static void ReplaceProfileSubKeys(RegistryKey key,
        IReadOnlyDictionary<string, ProfileSnapshot> desired, Func<string, bool>? preserveSubKey)
    {
        var previous = new Dictionary<string, ProfileSnapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in key.GetSubKeyNames())
        {
            if (preserveSubKey?.Invoke(name) == true)
                continue;
            using RegistryKey? child = key.OpenSubKey(name);
            if (child is not null)
                previous.Add(name, ReadProfileSnapshot(child, root: false, filterSettings: false));
        }

        try
        {
            foreach (string name in previous.Keys)
            {
                if (!desired.ContainsKey(name))
                    key.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
            }
            foreach ((string name, ProfileSnapshot child) in desired)
            {
                if (previous.ContainsKey(name))
                    key.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
                WriteProfileSnapshot(key, name, child);
            }
        }
        catch (Exception error)
        {
            var errors = new List<Exception> { error };
            foreach (string name in key.GetSubKeyNames().ToArray())
            {
                if (preserveSubKey?.Invoke(name) == true)
                    continue;
                if (!previous.ContainsKey(name) && !desired.ContainsKey(name))
                    continue;
                try
                {
                    key.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
                }
                catch (Exception restoreError)
                {
                    errors.Add(restoreError);
                }
            }
            foreach ((string name, ProfileSnapshot child) in previous)
            {
                try
                {
                    WriteProfileSnapshot(key, name, child);
                }
                catch (Exception restoreError)
                {
                    errors.Add(restoreError);
                }
            }
            if (errors.Count > 1)
                throw new AggregateException("La restauration des sous-clés du profil a échoué.", errors);
            throw;
        }
    }

    private static void WriteProfileSnapshot(RegistryKey parent, string name, ProfileSnapshot snapshot)
    {
        using RegistryKey child = parent.CreateSubKey(name);
        foreach ((string valueName, (object value, RegistryValueKind kind)) in snapshot.Values)
            child.SetValue(valueName, value, kind);
        foreach ((string subName, ProfileSnapshot sub) in snapshot.SubKeys)
            WriteProfileSnapshot(child, subName, sub);
    }

    private static Dictionary<string, (object Value, RegistryValueKind Kind)> ReadProfileValues(
        RegistryKey key, bool includeProfileName, bool preserveStartup = false)
    {
        var values = new Dictionary<string, (object, RegistryValueKind)>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in key.GetValueNames())
        {
            if (!includeProfileName && name.Equals("ProfileName", StringComparison.OrdinalIgnoreCase))
                continue;
            if (preserveStartup && name.Equals("StartupEnabled", StringComparison.OrdinalIgnoreCase))
                continue;
            object value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)
                ?? throw new IOException("Impossible de lire la valeur de profil « " + name + " ».");
            values.Add(name, (value, key.GetValueKind(name)));
        }
        return values;
    }

    internal static void ReplaceActiveProfileValues(RegistryKey active,
        Dictionary<string, (object Value, RegistryValueKind Kind)> values,
        bool preserveProfileName = true, bool preserveStartup = false, Action? replaceSubKeys = null)
    {
        var previous = ReadProfileValues(active,
            includeProfileName: !preserveProfileName || values.ContainsKey("ProfileName"), preserveStartup);
        var written = new List<string>();
        try
        {
            foreach (var (name, value) in values)
            {
                active.SetValue(name, value.Value, value.Kind);
                written.Add(name);
            }

            foreach (string name in previous.Keys)
            {
                if (values.ContainsKey(name))
                    continue;
                active.DeleteValue(name, throwOnMissingValue: false);
                written.Add(name);
            }
            replaceSubKeys?.Invoke();
        }
        catch (Exception error)
        {
            var errors = new List<Exception> { error };
            foreach (string name in Enumerable.Reverse(written))
            {
                try
                {
                    if (previous.TryGetValue(name, out var saved))
                        active.SetValue(name, saved.Value, saved.Kind);
                    else
                        active.DeleteValue(name, throwOnMissingValue: false);
                }
                catch (Exception restoreError)
                {
                    errors.Add(restoreError);
                }
            }
            if (errors.Count > 1)
                throw new AggregateException("La restauration des réglages actifs a échoué.", errors);
            throw;
        }
    }

    internal static void DeleteProfile(string name, string? root = null)
    {
        if (IsDefaultProfile(name))
            return;
        string path = ResolveSettingsPath(root);
        using RegistryKey? profiles = Registry.CurrentUser.OpenSubKey(
            path + "\\" + ProfilesKeyName, writable: true);
        profiles?.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
    }

    // Rétablit les réglages d'origine, dont un éclairage rouge uniforme.
    // Les profils enregistrés sont conservés.
    internal static void ResetSettingsToDefaults(string? root = null, bool activate = true)
    {
        string path = ResolveSettingsPath(root);
        using RegistryKey active = Registry.CurrentUser.CreateSubKey(path);
        ProfileSnapshot defaults = DefaultProfileSettings();
        if (activate)
            defaults.Values["ProfileName"] = (DefaultProfileName, RegistryValueKind.String);
        // Le lancement avec Windows est une option globale, hors profils.
        ReplaceProfileSnapshot(active, defaults, preserveProfileName: true,
            preserveSharedSubKeys: true, preserveStartup: true);
    }

    private static ProfileSnapshot DefaultProfileSettings()
    {
        var defaults = new ProfileSnapshot();
        defaults.Values["ArgbMode"] = ("On", RegistryValueKind.String);
        defaults.Values["ArgbColor"] = (0xFF0000, RegistryValueKind.DWord);
        return defaults;
    }

    // Enregistre le profil personnalisé actif à la sortie.
    internal static bool SnapshotActiveProfileOnExit(string? root = null)
    {
        string name = LoadProfileName(root);
        if (IsDefaultProfile(name))
            return false;
        SnapshotActiveToProfile(name, root);
        return true;
    }

    // Écoute le démarrage d'une nouvelle instance après un changement de profil.
    internal static bool WaitForSingleInstance(Mutex mutex, TimeSpan timeout)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < timeout)
        {
            try
            {
                if (mutex.WaitOne(200))
                    return true;
            }
            catch (AbandonedMutexException)
            {
                return true;
            }
        }
        return false;
    }

    internal static bool IsStartupInstalled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(RunValueName) is string { Length: > 0 };
    }

    internal static void InstallStartup(string? imagePath)
    {
        string exe = Environment.ProcessPath
            ?? throw new InvalidOperationException("Chemin de l'exécutable introuvable.");
        string command = imagePath is null
            ? $"\"{exe}\""
            : $"\"{exe}\" \"{Path.GetFullPath(imagePath)}\"";

        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            key.SetValue(RunValueName, command);

        DeleteLegacyLauncher();
    }

    internal static void UninstallStartup()
    {
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            key.DeleteValue(RunValueName, throwOnMissingValue: false);

        DeleteLegacyLauncher();
    }

    // L'ancienne version console utilisait un lanceur VBScript.
    private static void DeleteLegacyLauncher()
    {
        try
        {
            string vbs = Path.Combine(AppContext.BaseDirectory, "EcranLCD.vbs");
            if (File.Exists(vbs))
                File.Delete(vbs);
        }
        catch
        {
            // sans importance
        }
    }
}

// Mesure l'usage CPU, mémoire et disque (0-100 %), une fois par seconde,
// et conserve les 60 dernières secondes pour les courbes.
internal sealed class SystemSampler : IDisposable
{
    private readonly TimeHistory _history = new();

    private readonly double[] _cpu = new double[TimeHistory.Capacity];
    private readonly double[] _ram = new double[TimeHistory.Capacity];
    private readonly double[] _disk = new double[TimeHistory.Capacity];
    private readonly double[] _gpu = new double[TimeHistory.Capacity];

    private ulong _idle;
    private ulong _kernel;
    private ulong _user;
    private bool _cpuReady;
    private readonly DiskActivityMeter _diskMeter = new();

    public double CpuNow { get; private set; }
    public double RamNow { get; private set; }
    public double DiskNow { get; private set; }
    public double GpuNow { get; private set; }
    public double DiskReadNow { get; private set; }
    public double DiskWriteNow { get; private set; }
    internal bool DiskRatesAvailable => _diskMeter.RatesAvailable;
    public long? MemoryUsedBytes { get; private set; }
    public int Count => _history.Count;

    public void Sample()
    {
        double disk = _diskMeter.TryReadPercent();
        DiskReadNow = _diskMeter.ReadNow;
        DiskWriteNow = _diskMeter.WriteNow;
        (double ram, long? bytes) = ReadMemory();
        MemoryUsedBytes = bytes;
        Push(ReadCpu(), ram, disk, ThermalInfo.GpuLoadPercent);
    }

    public void Push(double cpu, double ram, double disk, double gpu)
    {
        CpuNow = Math.Clamp(cpu, 0, 100);
        RamNow = Math.Clamp(ram, 0, 100);
        DiskNow = Math.Clamp(disk, 0, 100);
        GpuNow = Math.Clamp(gpu, 0, 100);

        int index = _history.Add(Environment.TickCount64);
        _cpu[index] = CpuNow;
        _ram[index] = RamNow;
        _disk[index] = DiskNow;
        _gpu[index] = GpuNow;
    }

    // index 0 = le plus ancien échantillon conservé.
    public (double Cpu, double Ram, double Disk, double Gpu) At(int index)
    {
        int i = _history.Index(index);
        return (_cpu[i], _ram[i], _disk[i], _gpu[i]);
    }

    private double ReadCpu()
    {
        if (!NativeMethods.GetSystemTimes(out NativeMethods.FileTime idle,
                out NativeMethods.FileTime kernel, out NativeMethods.FileTime user))
            return 0;

        ulong idleTicks = idle.ToUInt64();
        ulong kernelTicks = kernel.ToUInt64();
        ulong userTicks = user.ToUInt64();

        double percent = 0;
        if (_cpuReady)
        {
            ulong idleDelta = idleTicks - _idle;
            ulong totalDelta = (kernelTicks - _kernel) + (userTicks - _user);
            if (totalDelta > 0)
                percent = (1.0 - (double)idleDelta / totalDelta) * 100.0;
        }

        _idle = idleTicks;
        _kernel = kernelTicks;
        _user = userTicks;
        _cpuReady = true;
        return percent;
    }

    private static (double Percent, long? UsedBytes) ReadMemory()
    {
        var status = new NativeMethods.MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<NativeMethods.MemoryStatusEx>(),
        };
        if (!NativeMethods.GlobalMemoryStatusEx(ref status) || status.TotalPhys == 0
            || status.AvailPhys > status.TotalPhys)
            return (0, null);

        return (status.MemoryLoad, (long)(status.TotalPhys - status.AvailPhys));
    }

    public void Dispose() => _diskMeter.Dispose();
}

// Usage de chaque processeur logique (0-100 %), mesuré avec
// NtQuerySystemInformation et conservé sur 60 secondes pour tracer une courbe
// par processeur. Comme SystemSampler, les appels sont sérialisés par le moteur
// de rendu (verrou _frameGate).
internal sealed class CpuCoreSampler : IDisposable
{
    private const int SystemProcessorPerformanceInformation = 8;

    private readonly TimeHistory _history = new();
    private double[][] _values = Array.Empty<double[]>();
    private double[] _now = Array.Empty<double>();
    private long[] _idle = Array.Empty<long>();
    private long[] _kernel = Array.Empty<long>();
    private long[] _user = Array.Empty<long>();
    private bool _ready;
    private IntPtr _buffer;
    private int _bufferSize;

    public CpuCoreSampler() : this(Math.Max(1, Environment.ProcessorCount))
    {
    }

    internal CpuCoreSampler(int coreCount)
    {
        Allocate(Math.Max(1, coreCount));
    }

    public int CoreCount => _now.Length;
    public int Count => _history.Count;

    public double Now(int core) =>
        core >= 0 && core < _now.Length ? _now[core] : 0;

    // index 0 = le plus ancien échantillon conservé.
    public double At(int core, int index)
    {
        if (core < 0 || core >= _values.Length)
            return 0;
        return _values[core][_history.Index(index)];
    }

    public double AverageNow
    {
        get
        {
            if (_now.Length == 0)
                return 0;
            double sum = 0;
            for (int i = 0; i < _now.Length; i++)
                sum += _now[i];
            return sum / _now.Length;
        }
    }

    public void Sample()
    {
        int size = Marshal.SizeOf<NativeMethods.ProcessorPerformanceInfo>();
        EnsureBuffer(CoreCount * size);

        int status = NativeMethods.NtQuerySystemInformation(
            SystemProcessorPerformanceInformation, _buffer, _bufferSize, out int returned);
        if (status != 0 && returned > _bufferSize)
        {
            EnsureBuffer(returned);
            status = NativeMethods.NtQuerySystemInformation(
                SystemProcessorPerformanceInformation, _buffer, _bufferSize, out returned);
        }

        double[] values;
        if (status == 0)
        {
            int available = _bufferSize / size;
            int count = returned >= size ? returned / size : CoreCount;
            count = Math.Clamp(count, 1, Math.Max(1, available));
            if (count != CoreCount)
                Allocate(count);
            values = new double[CoreCount];

            bool first = !_ready;
            for (int core = 0; core < CoreCount; core++)
            {
                var info = Marshal.PtrToStructure<NativeMethods.ProcessorPerformanceInfo>(
                    IntPtr.Add(_buffer, core * size));
                double percent = 0;
                if (!first)
                {
                    long idleDelta = info.IdleTime - _idle[core];
                    long totalDelta = (info.KernelTime - _kernel[core]) + (info.UserTime - _user[core]);
                    if (totalDelta > 0)
                        percent = Math.Clamp((1.0 - (double)idleDelta / totalDelta) * 100.0, 0, 100);
                }
                _idle[core] = info.IdleTime;
                _kernel[core] = info.KernelTime;
                _user[core] = info.UserTime;
                values[core] = percent;
            }
            _ready = true;
        }
        else
        {
            // API indisponible : on pousse des zéros pour ne pas figer les courbes.
            values = new double[CoreCount];
        }

        Push(values);
    }

    // Ajoute un échantillon déjà calculé (aperçu simulé et tests).
    public void Push(IReadOnlyList<double> values)
    {
        if (values.Count <= 0)
            return;
        if (values.Count != CoreCount)
            Allocate(values.Count);

        int index = _history.Add(Environment.TickCount64);
        for (int core = 0; core < CoreCount; core++)
        {
            double value = Math.Clamp(values[core], 0, 100);
            _now[core] = value;
            _values[core][index] = value;
        }
    }

    private void Allocate(int coreCount)
    {
        _values = new double[coreCount][];
        for (int i = 0; i < coreCount; i++)
            _values[i] = new double[TimeHistory.Capacity];
        _now = new double[coreCount];
        _idle = new long[coreCount];
        _kernel = new long[coreCount];
        _user = new long[coreCount];
        _ready = false;
        _history.Clear();
    }

    private void EnsureBuffer(int bytes)
    {
        if (_buffer != IntPtr.Zero && _bufferSize >= bytes)
            return;
        if (_buffer != IntPtr.Zero)
            Marshal.FreeHGlobal(_buffer);
        _bufferSize = Math.Max(bytes, Marshal.SizeOf<NativeMethods.ProcessorPerformanceInfo>());
        _buffer = Marshal.AllocHGlobal(_bufferSize);
    }

    public void Dispose()
    {
        if (_buffer == IntPtr.Zero)
            return;
        Marshal.FreeHGlobal(_buffer);
        _buffer = IntPtr.Zero;
        _bufferSize = 0;
    }
}

// Activité réelle des disques physiques, lue avec IOCTL_DISK_PERFORMANCE
// (les compteurs de performance Windows sont inutilisables sur certains PC).
internal sealed class DiskActivityMeter : IDisposable
{
    private const uint IoctlDiskPerformance = 0x00070020;
    private const int BytesReadOffset = 0;
    private const int BytesWrittenOffset = 8;
    private const int IdleTimeOffset = 32; // BytesRead, BytesWritten, ReadTime, WriteTime, puis IdleTime

    private readonly List<IntPtr> _handles = new();
    private readonly List<long> _lastIdle = new();
    private readonly List<long> _lastRead = new();
    private readonly List<long> _lastWritten = new();
    private readonly List<long> _lastStamps = new();
    private IntPtr _buffer;
    private bool _disposed;

    // Débits cumulés de tous les disques physiques (octets par seconde).
    public double ReadNow { get; private set; }
    public double WriteNow { get; private set; }
    internal bool RatesAvailable { get; private set; }

    public DiskActivityMeter()
    {
        _buffer = Marshal.AllocHGlobal(128);

        long openedAt = Environment.TickCount64;
        for (int index = 0; index < 16; index++)
        {
            IntPtr handle = NativeMethods.CreateFile(@"\\.\PhysicalDrive" + index,
                0, 3 /* FILE_SHARE_READ|WRITE */, IntPtr.Zero, 3 /* OPEN_EXISTING */, 0, IntPtr.Zero);
            if (handle == new IntPtr(-1))
                continue;
            if (!TryRead(handle, out long idle, out long read, out long written))
            {
                NativeMethods.CloseHandle(handle);
                continue;
            }

            _handles.Add(handle);
            _lastIdle.Add(idle);
            _lastRead.Add(read);
            _lastWritten.Add(written);
            _lastStamps.Add(openedAt);
        }
    }

    public double TryReadPercent()
    {
        long now = Environment.TickCount64;
        ReadNow = 0;
        WriteNow = 0;

        double idleTotal = 0;
        double capacity = 0;
        double readRate = 0;
        double writeRate = 0;
        int measured = 0;
        for (int i = 0; i < _handles.Count; i++)
        {
            // En cas d'échec, la référence et son horodatage sont conservés :
            // le prochain delta couvrira toute la période depuis la dernière lecture valide.
            if (!TryRead(_handles[i], out long idle, out long read, out long written))
                continue;

            long elapsedMs = now - _lastStamps[i];
            long idleDelta = idle - _lastIdle[i];
            long readDelta = read - _lastRead[i];
            long writtenDelta = written - _lastWritten[i];
            _lastIdle[i] = idle;
            _lastRead[i] = read;
            _lastWritten[i] = written;
            _lastStamps[i] = now;

            // Une remise à zéro des compteurs invalide seulement cet intervalle.
            if (elapsedMs <= 0 || idleDelta < 0 || readDelta < 0 || writtenDelta < 0)
                continue;

            double seconds = elapsedMs / 1000.0;
            idleTotal += idleDelta;
            capacity += elapsedMs * 10_000.0;
            readRate += readDelta / seconds;
            writeRate += writtenDelta / seconds;
            measured++;
        }

        RatesAvailable = measured > 0 && capacity > 0;
        if (!RatesAvailable)
            return 0;

        ReadNow = readRate;
        WriteNow = writeRate;
        double percent = (1.0 - idleTotal / capacity) * 100.0;
        return double.IsFinite(percent) ? Math.Clamp(percent, 0, 100) : 0;
    }

    private bool TryRead(IntPtr handle, out long idle, out long read, out long written)
    {
        idle = 0;
        read = 0;
        written = 0;
        if (_disposed || _buffer == IntPtr.Zero)
            return false;
        if (!NativeMethods.DeviceIoControl(handle, IoctlDiskPerformance, IntPtr.Zero, 0,
                _buffer, 128, out uint bytesReturned, IntPtr.Zero)
            || bytesReturned < IdleTimeOffset + sizeof(long))
            return false;

        read = Marshal.ReadInt64(_buffer, BytesReadOffset);
        written = Marshal.ReadInt64(_buffer, BytesWrittenOffset);
        idle = Marshal.ReadInt64(_buffer, IdleTimeOffset);
        return true;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        foreach (IntPtr handle in _handles)
            NativeMethods.CloseHandle(handle);
        _handles.Clear();
        if (_buffer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_buffer);
            _buffer = IntPtr.Zero;
        }
    }
}

internal static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct FileTime
    {
        public uint Low;
        public uint High;

        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime,
        out FileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr CreateFile(string name, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeviceIoControl(IntPtr deviceHandle, uint controlCode, IntPtr inputBuffer,
        uint inputBufferLength, IntPtr outputBuffer, uint outputBufferLength, out uint bytesReturned,
        IntPtr overlapped);

    [StructLayout(LayoutKind.Sequential)]
    internal struct ProcessorPerformanceInfo
    {
        public long IdleTime;
        public long KernelTime;
        public long UserTime;
        public long DpcTime;
        public long InterruptTime;
        public uint InterruptCount;
    }

    [DllImport("ntdll.dll")]
    internal static extern int NtQuerySystemInformation(int systemInformationClass,
        IntPtr systemInformation, int systemInformationLength, out int returnLength);

    [StructLayout(LayoutKind.Sequential)]
    internal struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetLastInputInfo(ref LastInputInfo info);

    [DllImport("user32.dll")]
    internal static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(IntPtr handle);

    [StructLayout(LayoutKind.Sequential)]
    internal struct WindowRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    internal static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetWindowRect(IntPtr window, out WindowRect rect);
}

// Contrôle de confiance du dossier d'installation avant toute opération élevée.
// Les binaires et bibliothèques chargés dans un processus élevé ne doivent pas
// pouvoir être remplacés par un utilisateur non privilégié.
internal static class InstallationSecurity
{
    private const string SystemSid = "S-1-5-18";
    private const string AdministratorsSid = "S-1-5-32-544";
    private const string CreatorOwnerSid = "S-1-3-0";
    private const string TrustedInstallerSid =
        "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";

    private const long DangerousRights = (long)(
        FileSystemRights.WriteData
        | FileSystemRights.AppendData
        | FileSystemRights.WriteExtendedAttributes
        | FileSystemRights.WriteAttributes
        | FileSystemRights.Delete
        | FileSystemRights.DeleteSubdirectoriesAndFiles
        | FileSystemRights.ChangePermissions
        | FileSystemRights.TakeOwnership
        | (FileSystemRights)0x10000000 // GENERIC_ALL
        | (FileSystemRights)0x40000000); // GENERIC_WRITE

    // Sur un parent, seule la suppression/renommage de l'enfant existant ou la
    // modification de ses ACL permet de remplacer l'installation. La création de
    // nouveaux enfants (droits standard de C:\) ne suffit pas.
    private const long ParentDangerousRights = (long)(
        FileSystemRights.Delete
        | FileSystemRights.DeleteSubdirectoriesAndFiles
        | FileSystemRights.ChangePermissions
        | FileSystemRights.TakeOwnership
        | (FileSystemRights)0x10000000); // GENERIC_ALL

    internal static void EnsureTrustedForElevation()
    {
        string exe = Environment.ProcessPath
            ?? throw new InvalidOperationException("Chemin de l'exécutable introuvable.");
        string directory = Path.GetDirectoryName(exe)
            ?? throw new InvalidOperationException("Dossier d'installation introuvable.");

        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        bool currentUserIsAdmin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        string? currentUserSid = identity.User?.Value;

        EnsureDirectoryTrusted(directory, currentUserSid, currentUserIsAdmin);
        EnsureFileTrusted(exe, currentUserSid, currentUserIsAdmin);
        foreach (string file in Directory.EnumerateFiles(directory))
        {
            string extension = Path.GetExtension(file);
            if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".dll", StringComparison.OrdinalIgnoreCase))
                EnsureFileTrusted(file, currentUserSid, currentUserIsAdmin);
        }
    }

    private static void EnsureDirectoryTrusted(string directory, string? currentUserSid,
        bool currentUserIsAdmin)
    {
        var info = new DirectoryInfo(directory);
        if (!info.Exists)
            throw new InvalidOperationException("Dossier d'installation introuvable : " + directory);
        DirectorySecurity security = info.GetAccessControl(
            AccessControlSections.Access | AccessControlSections.Owner);
        EnsureSecurityTrusted(security, "Le dossier d'installation", directory,
            currentUserSid, currentUserIsAdmin);

        // Un parent insécure peut renommer le dossier sain puis le remplacer par
        // une copie piégée, sans modifier les ACL du dossier lui-même.
        for (DirectoryInfo? parent = info.Parent; parent is not null; parent = parent.Parent)
        {
            DirectorySecurity parentSecurity = parent.GetAccessControl(
                AccessControlSections.Access | AccessControlSections.Owner);
            EnsureSecurityTrusted(parentSecurity, "Le dossier parent", parent.FullName,
                currentUserSid, currentUserIsAdmin, parent: true);
        }
    }

    private static void EnsureFileTrusted(string file, string? currentUserSid, bool currentUserIsAdmin)
    {
        var info = new FileInfo(file);
        if (!info.Exists)
            throw new InvalidOperationException("Fichier d'installation introuvable : " + file);
        FileSecurity security = info.GetAccessControl(
            AccessControlSections.Access | AccessControlSections.Owner);
        EnsureSecurityTrusted(security, "Le fichier", file, currentUserSid, currentUserIsAdmin);
    }

    internal static void EnsureSecurityTrusted(FileSystemSecurity security, string kind, string path,
        string? currentUserSid, bool currentUserIsAdmin, bool parent = false)
    {
        long dangerousRights = parent ? ParentDangerousRights : DangerousRights;
        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner
            || !IsTrusted(owner, currentUserSid, currentUserIsAdmin))
            throw new InvalidOperationException(
                kind + " « " + path + " » appartient à un compte non fiable pour une opération élevée.");

        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (rule.AccessControlType != AccessControlType.Allow
                || (parent && (rule.PropagationFlags & PropagationFlags.InheritOnly) != 0)
                || ((long)rule.FileSystemRights & dangerousRights) == 0)
                continue;
            if (rule.IdentityReference is SecurityIdentifier sid
                && IsTrusted(sid, currentUserSid, currentUserIsAdmin))
                continue;
            throw new InvalidOperationException(
                kind + " « " + path + " » accorde des droits d'écriture à un compte non fiable ("
                + rule.IdentityReference + ").");
        }
    }

    private static bool IsTrusted(SecurityIdentifier sid, string? currentUserSid, bool currentUserIsAdmin)
    {
        string value = sid.Value;
        if (value == SystemSid || value == AdministratorsSid
            || value == CreatorOwnerSid || value == TrustedInstallerSid)
            return true;
        return currentUserIsAdmin && currentUserSid is not null && value == currentUserSid;
    }
}

// Règles de pare-feu bloquant tout trafic entrant et sortant de l'application.
// La lecture ne demande aucun droit particulier ; la création exige l'élévation.
internal static class FirewallBlock
{
    internal const string Group = "EcranLCD";
    internal const string InboundName = "EcranLCD - bloquer entrant";
    internal const string OutboundName = "EcranLCD - bloquer sortant";

    // Les anciens noms sont conservés pour migrer les règles existantes. Les
    // nouvelles règles portent un identifiant stable du chemin de l'installation.
    internal static string GetInstallId(string exePath)
    {
        string normalized = NormalizePath(exePath).ToUpperInvariant();
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash.AsSpan(0, 8));
    }

    internal static string GetRuleName(string exePath, int direction)
    {
        string baseName = direction switch
        {
            1 => InboundName,
            2 => OutboundName,
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };
        return baseName + " [" + GetInstallId(exePath) + "]";
    }

    internal static bool IsElevated()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    // null : indéterminable (droits insuffisants) ; sinon les deux règles effectives
    // bloquent-elles bien cet exécutable ?
    internal static bool? RulesPresent(string exePath)
    {
        try
        {
            dynamic policy = CreatePolicy();
            if (!IsFirewallEnabled(policy,
                    Convert.ToInt32(policy.CurrentProfileTypes, CultureInfo.InvariantCulture)))
                return false;

            bool inbound = false;
            bool outbound = false;
            string expectedPath = NormalizePath(exePath);
            string inboundName = GetRuleName(exePath, 1);
            string outboundName = GetRuleName(exePath, 2);
            foreach (dynamic rule in (System.Collections.IEnumerable)policy.Rules)
            {
                try
                {
                    if (!string.Equals(NormalizePath((string?)rule.ApplicationName), expectedPath,
                            StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (RuleMatches(rule, inboundName, 1 /* entrant */))
                        inbound = true;
                    else if (RuleMatches(rule, outboundName, 2 /* sortant */))
                        outbound = true;
                }
                catch
                {
                    // règle illisible : on l'ignore
                }
            }

            return inbound && outbound;
        }
        catch
        {
            return null;
        }
    }

    internal static bool IsFirewallEnabled(dynamic policy, int profileTypes)
    {
        foreach (int profile in new[] { 1, 2, 4 } /* domaine, privé, public */)
        {
            if ((profileTypes & profile) == 0)
                continue;
            if (!Convert.ToBoolean(policy.FirewallEnabled[profile], CultureInfo.InvariantCulture))
                return false;
        }
        return true;
    }

    private static bool IsUnrestricted(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim() == "*";

    internal static bool RuleMatches(dynamic rule, string name, int direction)
    {
        if (!string.Equals((string?)rule.Name, name, StringComparison.OrdinalIgnoreCase))
            return false;
        try
        {
            if (!Convert.ToBoolean(rule.Enabled, CultureInfo.InvariantCulture))
                return false;
            if (Convert.ToInt32(rule.Direction, CultureInfo.InvariantCulture) != direction)
                return false;
            if (Convert.ToInt32(rule.Action, CultureInfo.InvariantCulture) != 0 /* bloquer */)
                return false;
            if (Convert.ToInt32(rule.Protocol, CultureInfo.InvariantCulture) != 256 /* tous */)
                return false;
            if ((Convert.ToInt32(rule.Profiles, CultureInfo.InvariantCulture) & 0x7FFFFFFF) != 0x7FFFFFFF)
                return false;
            if (!IsUnrestricted((string?)rule.LocalPorts)
                || !IsUnrestricted((string?)rule.RemotePorts)
                || !IsUnrestricted((string?)rule.LocalAddresses)
                || !IsUnrestricted((string?)rule.RemoteAddresses)
                || !IsUnrestricted((string?)rule.IcmpTypesAndCodes))
                return false;
            if (!string.Equals((string?)rule.InterfaceTypes, "All", StringComparison.OrdinalIgnoreCase))
                return false;
            if (Convert.ToBoolean(rule.EdgeTraversal, CultureInfo.InvariantCulture))
                return false;
            if (!string.IsNullOrEmpty((string?)rule.ServiceName))
                return false;
            return string.Equals((string?)rule.Grouping, Group, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "";
        try
        {
            return Path.GetFullPath(path);
        }
        catch
        {
            return path;
        }
    }

    internal static void CreateRules(string exePath)
    {
        dynamic policy = CreatePolicy();
        string inboundName = GetRuleName(exePath, 1);
        string outboundName = GetRuleName(exePath, 2);

        RemoveRule(policy, inboundName, exePath);
        RemoveRule(policy, outboundName, exePath);
        // Migration : ne supprimer les anciens noms que s'ils ciblent ce chemin.
        RemoveRule(policy, InboundName, exePath);
        RemoveRule(policy, OutboundName, exePath);

        AddRule(policy, inboundName,
            "Bloque tout trafic entrant vers EcranLCD (règle créée automatiquement par EcranLCD).",
            exePath, 1 /* entrant */);
        AddRule(policy, outboundName,
            "Bloque tout trafic sortant depuis EcranLCD (règle créée automatiquement par EcranLCD).",
            exePath, 2 /* sortant */);
    }

    private static dynamic CreatePolicy() =>
        Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2")
            ?? throw new InvalidOperationException("Pare-feu Windows indisponible."))!;

    private static void RemoveRule(dynamic policy, string name, string exePath)
    {
        try
        {
            string expectedPath = NormalizePath(exePath);
            foreach (dynamic rule in (System.Collections.IEnumerable)policy.Rules)
            {
                if (!string.Equals((string?)rule.Name, name, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(NormalizePath((string?)rule.ApplicationName), expectedPath,
                        StringComparison.OrdinalIgnoreCase))
                    continue;
                policy.Rules.Remove(name);
                break;
            }
        }
        catch
        {
            // Règle absente ou illisible : RulesPresent effectuera le contrôle final.
        }
    }

    private static void AddRule(dynamic policy, string name, string description,
        string exePath, int direction)
    {
        dynamic rule = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FWRule")!)!;
        rule.Name = name;
        rule.Description = description;
        rule.ApplicationName = exePath;
        rule.Protocol = 256;       // tous les protocoles
        rule.Direction = direction; // 1 = entrant, 2 = sortant
        rule.Action = 0;           // 0 = bloquer
        rule.Enabled = true;
        rule.Profiles = 0x7FFFFFFF; // tous les profils
        rule.Grouping = Group;
        policy.Rules.Add(rule);
    }
}

// Températures, ventilateurs, puissances, tensions, GPU avancé et santé des SSD
// lus via LibreHardwareMonitor (PawnIO). Un seul relevé par seconde alimente
// tous les tableaux de capteurs.
internal static class ThermalInfo
{
    internal readonly record struct Row(string Label, double Value);

    internal readonly record struct FanReading(string Label, double Rpm);

    internal sealed record StorageReading(string Name, double Temperature, double WearPercent,
        double PowerOnHours, double? MediaErrors);

    // Instantané immutable d'une carte graphique. Chaque carte est lue avec ses
    // propres valeurs. Le capteur de secours sert à la sélection et à l'alarme
    // si le cœur est indisponible, sans se substituer à une mesure affichée.
    internal sealed record GpuSnapshot
    {
        internal double CoreTemp { get; init; }
        internal double HotSpotTemp { get; init; }
        internal double MemoryTemp { get; init; }
        internal double VrmTemp { get; init; }
        internal double FallbackTemperature { get; init; }
        internal double AlarmTemperature => CoreTemp > 0 ? CoreTemp : FallbackTemperature;
        internal double MemoryBytes { get; init; }
        internal double MemoryUsedBytes { get; init; }
        internal bool HasMemoryUsage { get; init; }
        internal double LoadPercent { get; init; }
        internal double PowerWatts { get; init; }
        internal double CoreVoltage { get; init; }
        internal double CoreClockMhz { get; init; }
        internal double MemoryClockMhz { get; init; }
        internal double FanRpm { get; init; }
        internal bool FanFound { get; init; }
        internal bool HasReadings { get; init; }
    }

    private static IReadOnlyList<Row> _rows = Array.Empty<Row>();
    private static readonly List<FanReading> _fans = new();
    private static readonly List<StorageReading> _storages = new();
    private static Computer? _computer;
    private static long _nextOpenAttempt;
    private static long _lastSample = -100_000;
    internal const long OpenRetryIntervalMs = 30_000;

    // Dernières mesures connues (0 = inconnue), protégées avec l'alarme par _overheatGate.
    private static double _cpuTemp;
    private static double _gpuTemp;
    private static double _ssdTemp;
    private static long _measuredAt;
    private static TrayTemperatures _trayTemperatures;
    private const long MaxMeasurementAgeMs = 5000;

    // Toutes les valeurs sont relues une fois par seconde : les variations
    // peuvent être rapides. Le relevé du processeur coûte ~220 ms via PawnIO,
    // celui du GPU ~8 ms et celui des disques ~10 ms.
    private const long SampleIntervalMs = 1000;

    // Alarme de surchauffe : seuil dépassé pendant 5 s (CPU, GPU ou SSD).
    internal sealed record OverheatInfo(string Component, double Temperature, int Threshold);

    // Réglages modifiables depuis le menu (seuil entre 60 et 100 °C).
    public const int MinThreshold = 60;
    public const int MaxThreshold = 100;
    public const int DefaultCpuThreshold = 95;
    public const int DefaultGpuThreshold = 85;
    public const int DefaultSsdThreshold = 70;

    private const long OverheatDelayMs = 5000;

    // Configuration, températures et état de l'alarme sont lus et écrits sous _overheatGate.
    private static readonly object _overheatGate = new();
    private static bool _alarmEnabled = true;
    private static int _cpuThreshold = DefaultCpuThreshold;
    private static int _gpuThreshold = DefaultGpuThreshold;
    private static int _ssdThreshold = DefaultSsdThreshold;
    private static OverheatInfo? _overheat;
    private static long _cpuHotSince;
    private static long _gpuHotSince;
    private static long _ssdHotSince;
    private static bool _cpuOverheatActive;
    private static bool _gpuOverheatActive;
    private static bool _ssdOverheatActive;

    // Applique les réglages de l'alarme (seuils par composant, mémorisés dans le registre).
    public static void ConfigureAlarm(bool enabled, int cpu, int gpu, int ssd)
    {
        lock (_overheatGate)
        {
            _alarmEnabled = enabled;
            _cpuThreshold = Math.Clamp(cpu, MinThreshold, MaxThreshold);
            _gpuThreshold = Math.Clamp(gpu, MinThreshold, MaxThreshold);
            _ssdThreshold = Math.Clamp(ssd, MinThreshold, MaxThreshold);
            ResetOverheatLocked();
        }
    }

    internal const string TrayCpuName = "Intel Core i5-14600K";
    internal const string CpuPackageSensor = "CPU Package";
    internal readonly record struct TrayTemperatures(double? CpuPackage, double? RadeonCore);
    internal readonly record struct HealthSnapshot(bool IsUnavailable, OverheatInfo? Overheat,
        TrayTemperatures Tray);

    public static OverheatInfo? Overheat => GetHealth(Environment.TickCount64).Overheat;

    internal static HealthSnapshot GetHealth(long now)
    {
        lock (_overheatGate)
        {
            bool stale = _measuredAt == 0 || now - _measuredAt > MaxMeasurementAgeMs;
            bool unavailable = stale || (_cpuTemp == 0 && _gpuTemp == 0 && _ssdTemp == 0);
            return new HealthSnapshot(unavailable, unavailable ? null : _overheat,
                stale ? default : _trayTemperatures);
        }
    }

    public static IReadOnlyList<Row> Rows => Volatile.Read(ref _rows);

    public static IReadOnlyList<FanReading> Fans => _fans;

    internal static (double? Pump, double? Case, double? Gpu) ReadFanSpeeds() =>
        (Rpm("Pompe"), _fans.Where(fan => fan.Label.StartsWith("Boîtier", StringComparison.Ordinal))
            .Max(fan => (double?)fan.Rpm), Rpm("GPU"));

    private static double? Rpm(string label) =>
        _fans.Where(fan => fan.Label == label).Select(fan => (double?)fan.Rpm).FirstOrDefault();

    public static IReadOnlyList<StorageReading> Storages => _storages;

    // Vitesse actuelle moyenne des cœurs (MHz), mémoire totale du GPU (octets) et charge GPU (%).
    public static double CpuClockMhz { get; private set; }
    internal static double? CpuPackageTemperature { get; private set; }
    public static double GpuMemoryBytes { get; private set; }
    public static double GpuMemoryUsedBytes { get; private set; }
    internal static double? AvailableGpuMemoryUsedBytes { get; private set; }
    public static double GpuLoadPercent { get; private set; }

    // Puissances et tensions.
    public static double CpuPowerWatts { get; private set; }
    public static double GpuPowerWatts { get; private set; }
    public static double CpuCoreVoltage { get; private set; }
    public static double GpuCoreVoltage { get; private set; }
    public static double? Board3V3 { get; private set; }
    public static double? Board3VStandby { get; private set; }
    public static double? Board5V { get; private set; }
    public static double? Board12V { get; private set; }

    // GPU avancé.
    public static double GpuCoreTemp { get; private set; }
    public static double GpuHotSpotTemp { get; private set; }
    public static double GpuMemoryTemp { get; private set; }
    public static double GpuVrmTemp { get; private set; }
    public static double GpuCoreClockMhz { get; private set; }
    public static double GpuMemoryClockMhz { get; private set; }
    public static double GpuFanRpm { get; private set; }

    // Estimation volontairement simple : CPU + GPU + 60 W pour la carte mère,
    // la mémoire, les disques et les ventilateurs.
    internal static double PowerEstimate(double cpu, double gpu) =>
        cpu <= 0 && gpu <= 0 ? 0 : cpu + gpu + 60;

    // Correspondance des canaux du SuperIO Nuvoton avec les en-têtes de la
    // carte mère ASRock (CPU_FAN1, CHA_FAN1/WP, CPU_FAN2/WP, CHA_FAN2 à CHA_FAN5/WP).
    internal static string FanLabel(int index) => index switch
    {
        1 => "CPU",
        2 => "Boîtier 1",
        3 => "Pompe",
        4 => "Boîtier 2",
        5 => "Boîtier 3",
        6 => "Boîtier 4",
        7 => "Boîtier 5",
        _ => "Ventilateur " + index,
    };

    // Relève les capteurs au plus toutes les secondes. Les valeurs précédentes
    // sont conservées entre deux relevés.
    public static void Sample(bool force = false)
    {
        if (!EnsureOpen())
        {
            InvalidateMeasurements();
            CoolingHardware.Sample(null, 0);
            return;
        }

        long now = Environment.TickCount64;
        if (!force && now - _lastSample < SampleIntervalMs)
            return;
        _lastSample = now;
        double cpuTemp = 0;
        try
        {
            double clockSum = 0;
            int clockCount = 0;
            double ssdTemp = 0;
            double? cpuPackage = null;
            double? packageTemperature = null;
            double? radeonCore = null;
            double cpuPower = 0;
            double cpuVoltage = 0;
            double? board33 = null;
            double? board3Standby = null;
            double? board5 = null;
            double? board12 = null;
            GpuSnapshot? gpuSnapshot = null;
            var fans = new List<FanReading>();
            var storages = new List<StorageReading>();

            foreach (IHardware hardware in _computer!.Hardware)
            {
                HardwareType type = hardware.HardwareType;
                if (type is not (HardwareType.Cpu or HardwareType.Storage or HardwareType.Motherboard
                    or HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel))
                {
                    continue;
                }

                hardware.Update();
                foreach (IHardware sub in hardware.SubHardware)
                    sub.Update();

                if (type == HardwareType.Motherboard)
                {
                    foreach (IHardware sub in hardware.SubHardware)
                    {
                        foreach (ISensor sensor in sub.Sensors)
                        {
                            if (sensor.Value is not float raw || float.IsNaN(raw))
                                continue;
                            if (sensor.SensorType == SensorType.Fan)
                            {
                                int index = ParseFanIndex(sensor.Name);
                                if (index > 0)
                                    fans.Add(new FanReading(FanLabel(index), raw));
                            }
                            else if (sensor.SensorType == SensorType.Voltage)
                            {
                                if (sensor.Name == "+3.3V")
                                    board33 = raw;
                                else if (sensor.Name == "+3V Standby")
                                    board3Standby = raw;
                                else if (sensor.Name == "+5V")
                                    board5 = raw;
                                else if (sensor.Name == "+12V")
                                    board12 = raw;
                            }
                        }
                    }
                    continue;
                }

                var temperatures = new List<(string Name, double Value)>();
                double storageTemp = 0;
                double storageLife = -1;
                double storageWear = -1;
                double storageHours = -1;
                double? storageErrors = null;

                // Ces relevés appartiennent à ce matériel uniquement. Ils sont recréés
                // à chaque itération pour éviter toute fuite de valeurs entre GPU.
                double gpuMemory = 0;
                bool gpuMemoryFound = false;
                double gpuMemoryUsed = 0;
                bool gpuMemoryUsedFound = false;
                bool gpuMemoryUsageFallbackFound = false;
                double gpuLoadCore = 0;
                bool gpuLoadCoreFound = false;
                double gpuLoadMax = 0;
                double gpuPower = 0;
                double gpuVoltage = 0;
                double gpuCoreClock = 0;
                double gpuMemoryClock = 0;
                double gpuFan = 0;
                bool gpuFanFound = false;

                foreach (ISensor sensor in hardware.Sensors)
                {
                    if (sensor.Value is not float raw || float.IsNaN(raw))
                        continue;

                    if (type == HardwareType.Cpu)
                    {
                        if (sensor.SensorType == SensorType.Clock &&
                            (sensor.Name.StartsWith("P-Core", StringComparison.Ordinal) ||
                             sensor.Name.StartsWith("E-Core", StringComparison.Ordinal)))
                        {
                            clockSum += raw;
                            clockCount++;
                        }
                        else if (sensor.SensorType == SensorType.Temperature)
                        {
                            temperatures.Add((sensor.Name, raw));
                        }
                        else if (sensor.SensorType == SensorType.Power)
                        {
                            if (sensor.Name == "CPU Package")
                                cpuPower = raw;
                            else if (cpuPower <= 0 && sensor.Name == "CPU Cores")
                                cpuPower = raw;
                        }
                        else if (sensor.SensorType == SensorType.Voltage && sensor.Name == "CPU Core")
                        {
                            cpuVoltage = raw;
                        }
                    }
                    else if (type is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel)
                    {
                        if (sensor.SensorType == SensorType.Data)
                        {
                            if (sensor.Name == "GPU Memory Total")
                            {
                                gpuMemory = raw;
                                gpuMemoryFound = true;
                            }
                            else if (!gpuMemoryFound && sensor.Name == "D3D Dedicated Memory Total")
                            {
                                gpuMemory = raw;
                            }
                            else if (sensor.Name == "GPU Memory Used")
                            {
                                gpuMemoryUsed = raw;
                                gpuMemoryUsedFound = true;
                            }
                            else if (!gpuMemoryUsedFound && sensor.Name == "D3D Dedicated Memory Used")
                            {
                                gpuMemoryUsed = raw;
                                gpuMemoryUsageFallbackFound = true;
                            }
                        }
                        else if (sensor.SensorType == SensorType.Load)
                        {
                            gpuLoadMax = Math.Max(gpuLoadMax, raw);
                            if (sensor.Name == "GPU Core")
                            {
                                gpuLoadCore = raw;
                                gpuLoadCoreFound = true;
                            }
                        }
                        else if (sensor.SensorType == SensorType.Temperature)
                        {
                            temperatures.Add((sensor.Name, raw));
                        }
                        else if (sensor.SensorType == SensorType.Power)
                        {
                            if (sensor.Name == "GPU Package" || sensor.Name == "GPU Board Power")
                                gpuPower = Math.Max(gpuPower, raw);
                        }
                        else if (sensor.SensorType == SensorType.Voltage && sensor.Name == "GPU Core")
                        {
                            gpuVoltage = raw;
                        }
                        else if (sensor.SensorType == SensorType.Clock)
                        {
                            if (sensor.Name == "GPU Core")
                                gpuCoreClock = raw;
                            else if (sensor.Name == "GPU Memory")
                                gpuMemoryClock = raw;
                        }
                        else if (sensor.SensorType == SensorType.Fan && sensor.Name == "GPU Fan")
                        {
                            gpuFan = raw;
                            gpuFanFound = true;
                        }
                    }
                    else if (type == HardwareType.Storage)
                    {
                        if (sensor.SensorType == SensorType.Temperature &&
                            sensor.Name.StartsWith("Temperature", StringComparison.Ordinal) &&
                            !sensor.Name.Contains("Warning", StringComparison.OrdinalIgnoreCase) &&
                            !sensor.Name.Contains("Critical", StringComparison.OrdinalIgnoreCase))
                        {
                            storageTemp = Math.Max(storageTemp, raw);
                            temperatures.Add((sensor.Name, raw));
                        }
                        else if (sensor.SensorType == SensorType.Level)
                        {
                            if (sensor.Name == "Percentage Used")
                                storageWear = raw;
                            else if (sensor.Name == "Life")
                                storageLife = raw;
                        }
                        else if (sensor.SensorType == SensorType.Factor && sensor.Name == "Power On Hours")
                        {
                            storageHours = raw;
                        }
                        else if (sensor.Name.Contains("Error", StringComparison.OrdinalIgnoreCase))
                        {
                            storageErrors = storageErrors is double current ? Math.Max(current, raw) : raw;
                        }
                    }
                }

                temperatures.RemoveAll(entry => entry.Value <= 0 || entry.Value > 125);
                temperatures.RemoveAll(entry => entry.Name.Contains("Distance", StringComparison.OrdinalIgnoreCase)
                    || entry.Name.Contains("TjMax", StringComparison.OrdinalIgnoreCase));

                switch (type)
                {
                    case HardwareType.Cpu:
                        if ((FindPreferredTemperature(temperatures, CpuPackageSensor, "Core Max")
                            ?? temperatures.Max(reading => (double?)reading.Value)) is double cpuValue)
                            cpuTemp = cpuValue;
                        if (FindExactTemperature(temperatures, CpuPackageSensor) is double package)
                        {
                            packageTemperature = Math.Max(packageTemperature ?? 0, package);
                            if (hardware.Name == TrayCpuName)
                                cpuPackage = package;
                        }
                        break;
                    case HardwareType.Storage:
                        // Maximum des SSD de ce relevé, sans conserver le maximum historique.
                        if (storageTemp > 0)
                            ssdTemp = Math.Max(ssdTemp, storageTemp);
                        if (storageWear < 0 && storageLife >= 0)
                            storageWear = 100 - storageLife;
                        if (storageTemp > 0 || storageWear >= 0 || storageHours >= 0)
                            storages.Add(new StorageReading(hardware.Name, storageTemp,
                                storageWear, storageHours, storageErrors));
                        break;
                    default:
                        if (type == HardwareType.GpuAmd && hardware.Name == CoolingHardware.RadeonName)
                            radeonCore = FindExactTemperature(temperatures, "GPU Core");

                        var readings = ReadGpuTemperatures(temperatures);
                        var currentGpu = new GpuSnapshot
                        {
                            CoreTemp = readings.Core,
                            HotSpotTemp = readings.HotSpot,
                            MemoryTemp = readings.Memory,
                            VrmTemp = readings.Vrm,
                            FallbackTemperature = readings.Fallback,
                            MemoryBytes = gpuMemory,
                            MemoryUsedBytes = gpuMemoryUsed,
                            HasMemoryUsage = gpuMemoryUsedFound || gpuMemoryUsageFallbackFound,
                            LoadPercent = gpuLoadCoreFound ? gpuLoadCore : gpuLoadMax,
                            PowerWatts = gpuPower,
                            CoreVoltage = gpuVoltage,
                            CoreClockMhz = gpuCoreClock,
                            MemoryClockMhz = gpuMemoryClock,
                            FanRpm = gpuFan,
                            FanFound = gpuFanFound,
                            HasReadings = temperatures.Count > 0
                                || gpuMemoryFound || gpuMemory > 0
                                || gpuMemoryUsedFound || gpuMemoryUsageFallbackFound
                                || gpuLoadCoreFound || gpuLoadMax > 0
                                || gpuPower > 0 || gpuVoltage > 0
                                || gpuCoreClock > 0 || gpuMemoryClock > 0 || gpuFanFound,
                        };
                        gpuSnapshot = SelectGpuSnapshot(gpuSnapshot, currentGpu);
                        break;
                }
            }

            ApplySystemMeasurements(clockCount > 0 ? clockSum / clockCount : 0,
                cpuPower, cpuVoltage, board33, board3Standby, board5, board12, packageTemperature);
            ApplyGpuSnapshot(gpuSnapshot);
            double gpuTemp = gpuSnapshot?.AlarmTemperature ?? 0;
            if (gpuSnapshot?.FanFound == true)
                fans.Add(new FanReading("GPU", gpuSnapshot.FanRpm));

            _fans.Clear();
            _fans.AddRange(fans.OrderBy(fan => FanOrder(fan.Label)));
            _storages.Clear();
            _storages.AddRange(storages);

            ApplyMeasurements(now, cpuTemp, gpuTemp, ssdTemp, new TrayTemperatures(cpuPackage, radeonCore),
                gpuCoreTemperature: gpuSnapshot?.CoreTemp ?? 0);
        }
        catch
        {
            InvalidateMeasurements();
            CoolingHardware.Sample(null, 0);
            return;
        }

        bool fresh = Environment.TickCount64 - now <= MaxMeasurementAgeMs;
        CoolingHardware.Sample(fresh ? _computer : null, cpuTemp);
    }

    // Publie un relevé CPU/carte mère complet : une valeur absente vaut zéro ou null,
    // jamais la valeur du relevé précédent.
    internal static void ApplySystemMeasurements(double clockMhz, double powerWatts,
        double coreVoltage, double? board33, double? board3Standby, double? board5, double? board12,
        double? packageTemperature = null)
    {
        CpuClockMhz = clockMhz;
        CpuPackageTemperature = packageTemperature;
        CpuPowerWatts = powerWatts;
        CpuCoreVoltage = coreVoltage;
        Board3V3 = board33;
        Board3VStandby = board3Standby;
        Board5V = board5;
        Board12V = board12;
    }

    // Publie toutes les propriétés du GPU retenu, y compris GpuCoreTemp.
    internal static void ApplyGpuSnapshot(GpuSnapshot? snapshot)
    {
        GpuCoreTemp = snapshot?.CoreTemp ?? 0;
        GpuHotSpotTemp = snapshot?.HotSpotTemp ?? 0;
        GpuMemoryTemp = snapshot?.MemoryTemp ?? 0;
        GpuVrmTemp = snapshot?.VrmTemp ?? 0;
        GpuMemoryBytes = snapshot?.MemoryBytes ?? 0;
        GpuMemoryUsedBytes = snapshot?.MemoryUsedBytes ?? 0;
        AvailableGpuMemoryUsedBytes = snapshot?.HasMemoryUsage == true ? GpuMemoryUsedBytes : null;
        GpuLoadPercent = snapshot?.LoadPercent ?? 0;
        GpuPowerWatts = snapshot?.PowerWatts ?? 0;
        GpuCoreVoltage = snapshot?.CoreVoltage ?? 0;
        GpuCoreClockMhz = snapshot?.CoreClockMhz ?? 0;
        GpuMemoryClockMhz = snapshot?.MemoryClockMhz ?? 0;
        GpuFanRpm = snapshot?.FanRpm ?? 0;
    }

    // Un relevé vide ne remplace jamais un relevé valide, même si sa température est élevée.
    internal static GpuSnapshot? SelectGpuSnapshot(GpuSnapshot? selected, GpuSnapshot current)
    {
        if (!current.HasReadings)
            return selected;
        if (selected is null || !selected.HasReadings || current.AlarmTemperature > selected.AlarmTemperature)
            return current;
        return selected;
    }

    internal static double? FindExactTemperature(IEnumerable<(string Name, double Value)> temperatures, string name) =>
        temperatures.Where(t => t.Name == name && t.Value is > 0 and <= 125)
            .Max(t => (double?)t.Value);

    internal static (double Core, double HotSpot, double Memory, double Vrm, double Fallback)
        ReadGpuTemperatures(IReadOnlyList<(string Name, double Value)> temperatures) => (
            FindPreferredTemperature(temperatures, "GPU Core") ?? 0,
            FindPreferredTemperature(temperatures, "GPU Hot Spot", "GPU Hotspot") ?? 0,
            FindPreferredTemperature(temperatures, "GPU Memory", "GPU Memory Junction") ?? 0,
            FindPreferredTemperature(temperatures, "GPU VRM", "GPU VR SoC", "GPU VRM Temperature") ?? 0,
            temperatures.Where(reading => reading.Value is > 0 and <= 125)
                .Max(reading => (double?)reading.Value) ?? 0);

    internal static void ApplyMeasurements(long now, double cpuTemp, double gpuTemp, double ssdTemp,
        TrayTemperatures tray = default, double? gpuCoreTemperature = null)
    {
        lock (_overheatGate)
        {
            // Un trou de mesure (veille, gel) ne doit pas servir de délai continu.
            if (_measuredAt != 0 && now - _measuredAt > MaxMeasurementAgeMs)
                ResetOverheatLocked();
            _cpuTemp = ValidTemperature(cpuTemp);
            _gpuTemp = ValidTemperature(gpuTemp);
            _ssdTemp = ValidTemperature(ssdTemp);
            _trayTemperatures = tray;
            _measuredAt = now;
            // Le tableau et la zone de notification affichent les mêmes
            // capteurs. Le relevé de l'alarme conserve ses propres priorités.
            var rows = new List<Row>(3);
            AddRow(rows, "CPU", tray.CpuPackage ?? _cpuTemp);
            AddRow(rows, "GPU", tray.RadeonCore ?? gpuCoreTemperature ?? _gpuTemp);
            AddRow(rows, "SSD", _ssdTemp);
            Volatile.Write(ref _rows, rows);
            UpdateOverheatLocked(now);
        }
    }

    private static double ValidTemperature(double value) => double.IsFinite(value) && value > 0 ? value : 0;

    // Une panne de lecture ne doit conserver aucune mesure ou alarme périmée.
    internal static void InvalidateMeasurements()
    {
        _fans.Clear();
        _storages.Clear();
        ResetSensorProperties();
        lock (_overheatGate)
        {
            _cpuTemp = 0;
            _gpuTemp = 0;
            _ssdTemp = 0;
            _trayTemperatures = default;
            _measuredAt = 0;
            Volatile.Write(ref _rows, Array.Empty<Row>());
            ResetOverheatLocked();
        }
    }

    private static void ResetSensorProperties()
    {
        ApplySystemMeasurements(0, 0, 0, null, null, null, null);
        ApplyGpuSnapshot(null);
    }

    private static void ResetOverheatLocked()
    {
        _cpuHotSince = 0;
        _gpuHotSince = 0;
        _ssdHotSince = 0;
        _cpuOverheatActive = false;
        _gpuOverheatActive = false;
        _ssdOverheatActive = false;
        _overheat = null;
    }

    private static int ParseFanIndex(string name)
    {
        int hash = name.IndexOf('#');
        return hash >= 0 && int.TryParse(name[(hash + 1)..], NumberStyles.Integer,
            CultureInfo.InvariantCulture, out int index) ? index : 0;
    }

    private static int FanOrder(string label) => label switch
    {
        "CPU" => 0,
        "Pompe" => 1,
        "GPU" => 8,
        _ => 2,
    };

    // Met à jour l'alarme de surchauffe, sous _overheatGate : un composant reste
    // au-dessus du seuil pendant 5 s avant de déclencher le message (hystérésis de 2 °C).
    private static void UpdateOverheatLocked(long now)
    {
        if (!_alarmEnabled)
        {
            ResetOverheatLocked();
            return;
        }

        bool cpu = Track(_cpuTemp, ref _cpuHotSince, ref _cpuOverheatActive, now, _cpuThreshold);
        bool gpu = Track(_gpuTemp, ref _gpuHotSince, ref _gpuOverheatActive, now, _gpuThreshold);
        bool ssd = Track(_ssdTemp, ref _ssdHotSince, ref _ssdOverheatActive, now, _ssdThreshold);

        OverheatInfo? info = null;
        void Consider(bool active, string name, double temperature, int threshold)
        {
            // Le composant le plus au-delà de son seuil est affiché en priorité.
            if (active && (info is null || temperature - threshold > info.Temperature - info.Threshold))
                info = new OverheatInfo(name, temperature, threshold);
        }

        Consider(cpu, "CPU", _cpuTemp, _cpuThreshold);
        Consider(gpu, "GPU", _gpuTemp, _gpuThreshold);
        Consider(ssd, "SSD", _ssdTemp, _ssdThreshold);

        _overheat = info;
    }

    // Cinq secondes continues au-dessus du seuil avant le premier déclenchement.
    // Ensuite, l'épisode reste actif jusqu'à 2 °C sous le seuil (hystérésis).
    private static bool Track(double temperature, ref long since, ref bool active,
        long now, int threshold)
    {
        if (temperature <= 0 || temperature <= threshold - 2)
        {
            since = 0;
            active = false;
            return false;
        }

        // Avant le premier déclenchement, toute descente sous le seuil
        // recommence le délai. Après déclenchement, la bande d'hystérésis le conserve.
        if (temperature < threshold && !active)
        {
            since = 0;
            return false;
        }

        if (temperature >= threshold)
        {
            if (since == 0)
                since = now;
            if (now - since >= OverheatDelayMs)
                active = true;
        }
        return active;
    }

    internal static long ComputeNextOpenAttempt(long now) => now + OpenRetryIntervalMs;

    internal static bool IsOpenRetryDue(long now, long nextOpenAttempt) => now >= nextOpenAttempt;

    private static bool EnsureOpen()
    {
        if (_computer is not null)
            return true;

        long now = Environment.TickCount64;
        if (!IsOpenRetryDue(now, _nextOpenAttempt))
            return false;
        _nextOpenAttempt = ComputeNextOpenAttempt(now);

        // La carte mère est nécessaire aux ventilateurs et aux tensions. Si le
        // SuperIO n'est pas accessible, on continue sans elle (températures et GPU).
        // Un échec transitoire est retesté après OpenRetryIntervalMs, pas après
        // chaque rendu, et ne reste pas acquis pour toute la session.
        if (TryOpen(motherboard: true))
            return true;
        if (TryOpen(motherboard: false))
            return true;
        return false;
    }

    private static bool TryOpen(bool motherboard)
    {
        var computer = new Computer(new CoolingHardware.HardwareSettings())
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsStorageEnabled = true,
            IsMotherboardEnabled = motherboard,
        };
        try
        {
            computer.Open();
            _computer = computer;
            return true;
        }
        catch
        {
            try
            {
                computer.Close();
            }
            catch
            {
                // sans importance
            }
            return false;
        }
    }

    private static double? FindPreferredTemperature(IReadOnlyList<(string Name, double Value)> values,
        params string[] preferred)
    {
        foreach (string name in preferred)
        {
            foreach ((string sensorName, double value) in values)
            {
                if (value is > 0 and <= 125
                    && string.Equals(sensorName, name, StringComparison.OrdinalIgnoreCase))
                    return value;
            }
        }

        return null;
    }

    private static void AddRow(List<Row> rows, string label, double value)
    {
        if (value > 0)
            rows.Add(new Row(label, value));
    }

    public static void Dispose()
    {
        Computer? computer = _computer;
        _computer = null;
        _nextOpenAttempt = 0;
        try
        {
            CoolingHardware.Close();
        }
        finally
        {
            computer?.Close();
        }
    }
}

// Modules mémoire et occupation courante (WMI Win32_PhysicalMemory).
internal static class MemoryInfo
{
    internal sealed record Module(string Slot, long CapacityBytes, int SpeedMt, int SmbiosType);

    private static readonly object Gate = new();
    private static Module[]? _modules;
    private static long _loadedAt;
    private const long RefreshMs = 5 * 60 * 1000;

    // Nombre total d'emplacements mémoire de la carte mère (0 = inconnu).
    internal static int SlotCount { get; private set; }

    internal static IReadOnlyList<Module> Modules
    {
        get
        {
            EnsureModules();
            return _modules!;
        }
    }

    private static void EnsureModules()
    {
        lock (Gate)
        {
            long now = Environment.TickCount64;
            if (_modules is not null && now - _loadedAt < RefreshMs)
                return;

            var modules = new List<Module>();
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Capacity, Speed, ConfiguredClockSpeed, " +
                    "DeviceLocator, BankLabel, SMBIOSMemoryType FROM Win32_PhysicalMemory");
                using ManagementObjectCollection results = searcher.Get();
                foreach (ManagementObject item in results)
                {
                    using (item)
                    {
                        long capacity = Long(item["Capacity"]);
                        int speed = Int(item["ConfiguredClockSpeed"]);
                        if (speed <= 0)
                            speed = Int(item["Speed"]);
                        string slot = Text(item["DeviceLocator"]);
                        if (slot.Length == 0)
                            slot = Text(item["BankLabel"]);
                        modules.Add(new Module(slot, capacity, speed, Int(item["SMBIOSMemoryType"])));
                    }
                }
            }
            catch
            {
                // WMI indisponible : le tableau affiche seulement l'occupation.
            }

            int slotCount = 0;
            try
            {
                using var arraySearcher = new ManagementObjectSearcher(
                    "SELECT MemoryDevices FROM Win32_PhysicalMemoryArray");
                using ManagementObjectCollection results = arraySearcher.Get();
                foreach (ManagementObject item in results)
                {
                    using (item)
                        slotCount = Math.Max(slotCount, Int(item["MemoryDevices"]));
                }
            }
            catch
            {
                // nombre d'emplacements inconnu
            }

            modules.Sort((left, right) => string.Compare(left.Slot, right.Slot, StringComparison.Ordinal));
            _modules = modules.ToArray();
            SlotCount = slotCount;
            _loadedAt = now;
        }
    }

    internal static (double UsedGb, double TotalGb, int Percent) Usage()
    {
        var status = new NativeMethods.MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<NativeMethods.MemoryStatusEx>(),
        };
        if (!NativeMethods.GlobalMemoryStatusEx(ref status) || status.TotalPhys == 0)
            return (0, 0, 0);

        double total = status.TotalPhys / 1073741824.0;
        double used = (status.TotalPhys - status.AvailPhys) / 1073741824.0;
        return (used, total, (int)status.MemoryLoad);
    }

    internal static string DdrTypeName(int smbiosType) => smbiosType switch
    {
        0x18 => "DDR3",
        0x1A => "DDR4",
        0x1B => "LPDDR4",
        0x1C => "LPDDR4X",
        0x22 => "DDR5",
        0x23 => "LPDDR5",
        0x24 => "LPDDR5X",
        _ => "RAM",
    };

    private static int Int(object? value) =>
        value is null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);

    private static long Long(object? value) =>
        value is null ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);

    private static string Text(object? value) =>
        value?.ToString()?.Trim() ?? "";
}

// Latence, gigue et pertes vers la passerelle locale (ICMP), sans trafic Internet.
internal static class NetworkAdvancedInfo
{
    internal sealed record Snapshot(bool Available, string InterfaceName, string Kind,
        string LocalIp, string Gateway, double LinkMbps, string Ssid, int SignalPercent,
        double LatencyMs, double JitterMs, double LossPercent, int Samples);

    private const int HistorySize = 30;
    private const long PingIntervalMs = 1000;
    private const long InfoIntervalMs = 5000;

    private static readonly object Gate = new();
    private static readonly Queue<double?> _history = new();
    private static volatile Snapshot _current = new(false, "", "", "", "", 0, "", -1, 0, 0, 0, 0);

    private static long _lastPing;
    private static long _lastInfo;
    private static int _pingBusy;
    private static int _infoBusy;

    private static string _interfaceName = "";
    private static string _kind = "";
    private static string _localIp = "";
    private static string _gateway = "";
    private static double _linkMbps;
    private static string _ssid = "";
    private static int _signal = -1;
    private static long _endpointVersion;

    internal static Snapshot Current => _current;

    internal static void Sample()
    {
        long now = Environment.TickCount64;
        if (now - _lastInfo >= InfoIntervalMs && Interlocked.Exchange(ref _infoBusy, 1) == 0)
        {
            _lastInfo = now;
            _ = Task.Run(() =>
            {
                try
                {
                    RefreshInfo();
                }
                finally
                {
                    Volatile.Write(ref _infoBusy, 0);
                }
            });
        }

        if (now - _lastPing >= PingIntervalMs && Interlocked.Exchange(ref _pingBusy, 1) == 0)
        {
            _lastPing = now;
            _ = Task.Run(() =>
            {
                try
                {
                    PingGateway(ReadGatewayLatency);
                }
                finally
                {
                    Volatile.Write(ref _pingBusy, 0);
                }
            });
        }
    }

    // Mesure immédiate pour le diagnostic en ligne de commande.
    internal static Snapshot RefreshForDiagnostics()
    {
        RefreshInfo();
        try
        {
            PingGateway(ReadGatewayLatency);
        }
        catch
        {
            // sans importance
        }
        return _current;
    }

    private static void RefreshInfo()
    {
        try
        {
            var candidates = NetworkInterface.GetAllNetworkInterfaces()
                .Where(net => net.OperationalStatus == OperationalStatus.Up
                    && net.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
                .Select(net => (Net: net, Props: net.GetIPProperties()))
                .Where(candidate => candidate.Props.UnicastAddresses.Any(address =>
                    address.Address.AddressFamily == AddressFamily.InterNetwork
                    && !IPAddress.IsLoopback(address.Address)))
                .OrderByDescending(candidate => candidate.Props.GatewayAddresses.Any(gateway =>
                    gateway.Address.AddressFamily == AddressFamily.InterNetwork))
                .ThenByDescending(candidate => candidate.Net.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                .ToList();

            if (candidates.Count == 0)
            {
                ClearInterface();
                return;
            }

            (NetworkInterface net, IPInterfaceProperties props) = candidates[0];
            string localIp = props.UnicastAddresses
                .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(address => address.Address.ToString())
                .FirstOrDefault(address => !address.StartsWith("169.254.", StringComparison.Ordinal)) ?? "";
            string gateway = props.GatewayAddresses
                .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(address => address.Address.ToString())
                .FirstOrDefault() ?? "";
            double link = 0;
            try
            {
                link = net.Speed / 1_000_000.0;
            }
            catch
            {
                // débit inconnu
            }

            string kind = net.NetworkInterfaceType == NetworkInterfaceType.Wireless80211
                ? "Wi-Fi"
                : net.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? "Ethernet"
                : net.NetworkInterfaceType.ToString();
            string ssid = "";
            int signal = -1;
            if (net.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                (ssid, signal) = ReadWifi();

            SetInterface(net.Name, kind, localIp, gateway, link, ssid, signal);
        }
        catch
        {
            // Ne conserver ni ancienne passerelle ni ancien historique après une erreur.
            ClearInterface();
        }
    }

    internal static void ClearInterface() =>
        SetInterface("", "", "", "", 0, "", -1);

    internal static void SetInterface(string name, string kind, string localIp, string gateway,
        double link, string ssid, int signal)
    {
        lock (Gate)
        {
            if (_interfaceName != name || _localIp != localIp || _gateway != gateway)
            {
                _endpointVersion++;
                _history.Clear();
            }

            _interfaceName = name;
            _kind = kind;
            _localIp = localIp;
            _gateway = gateway;
            _linkMbps = link;
            _ssid = ssid;
            _signal = signal;
            PublishLocked();
        }
    }

    private static (string Ssid, int Signal) ReadWifi()
    {
        try
        {
            var start = new ProcessStartInfo("netsh", "wlan show interfaces")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            };
            using Process? process = Process.Start(start);
            if (process is null)
                return ("", -1);
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            if (!process.WaitForExit(1500))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                    // processus déjà terminé
                }
                if (process.WaitForExit(1000))
                {
                    try
                    {
                        outputTask.GetAwaiter().GetResult();
                    }
                    catch
                    {
                        // flux interrompu par l'arrêt forcé
                    }
                }
                return ("", -1);
            }
            string output = outputTask.GetAwaiter().GetResult();

            string ssid = "";
            int signal = -1;
            foreach (string line in output.Split('\n'))
            {
                string text = line.Trim();
                if (text.StartsWith("SSID", StringComparison.OrdinalIgnoreCase)
                    && !text.StartsWith("BSSID", StringComparison.OrdinalIgnoreCase))
                {
                    int colon = text.IndexOf(':');
                    if (colon >= 0)
                        ssid = text[(colon + 1)..].Trim();
                }
                else if (text.StartsWith("Signal", StringComparison.OrdinalIgnoreCase))
                {
                    int percent = text.IndexOf('%');
                    if (percent > 0)
                    {
                        string digits = text[..percent].Trim().Split(' ').Last();
                        if (int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                            signal = Math.Clamp(value, 0, 100);
                    }
                }
            }
            return (ssid, signal);
        }
        catch
        {
            return ("", -1);
        }
    }

    internal static void PingGateway(Func<string, double?> measure)
    {
        string gateway;
        long endpointVersion;
        lock (Gate)
        {
            gateway = _gateway;
            endpointVersion = _endpointVersion;
        }
        if (gateway.Length == 0)
            return;

        double? sample = measure(gateway);
        lock (Gate)
        {
            // Une reconnexion à la même adresse invalide aussi le relevé précédent.
            if (endpointVersion != _endpointVersion)
                return;
            _history.Enqueue(sample);
            while (_history.Count > HistorySize)
                _history.Dequeue();
            PublishLocked();
        }
    }

    private static double? ReadGatewayLatency(string gateway)
    {
        double? sample = null;
        try
        {
            // WMI exécute le ping hors du processus bloqué par les règles pare-feu
            // de l'application. Seule la passerelle locale est interrogée.
            string address = gateway.Replace("'", "''");
            using var searcher = new ManagementObjectSearcher("root\\cimv2",
                "SELECT ResponseTime, StatusCode FROM Win32_PingStatus WHERE Address = '"
                + address + "' AND Timeout = 500");
            using ManagementObjectCollection results = searcher.Get();
            foreach (ManagementObject result in results)
            {
                using (result)
                {
                    if (Convert.ToUInt32(result["StatusCode"], CultureInfo.InvariantCulture) == 0)
                        sample = Convert.ToDouble(result["ResponseTime"], CultureInfo.InvariantCulture);
                }
            }
        }
        catch
        {
            sample = null;
        }

        return sample;
    }

    private static void PublishLocked()
    {
        double?[] samples = _history.ToArray();
        (double latency, double jitter, double loss) = ComputeStats(samples);
        _current = new Snapshot(_interfaceName.Length > 0, _interfaceName, _kind, _localIp,
            _gateway, _linkMbps, _ssid, _signal, latency, jitter, loss, samples.Length);
    }

    // Latence moyenne des cinq dernières réponses, gigue moyenne entre mesures
    // consécutives et pourcentage de paquets sans réponse.
    internal static (double Latency, double Jitter, double Loss) ComputeStats(
        IReadOnlyList<double?> samples)
    {
        if (samples.Count == 0)
            return (0, 0, 0);

        var valid = new List<double>();
        int lost = 0;
        foreach (double? sample in samples)
        {
            if (sample is double value)
                valid.Add(value);
            else
                lost++;
        }

        double loss = lost * 100.0 / samples.Count;
        if (valid.Count == 0)
            return (0, 0, loss);

        double latency = valid.Skip(Math.Max(0, valid.Count - 5)).Average();
        double jitter = 0;
        int pairs = 0;
        for (int i = 1; i < valid.Count; i++)
        {
            jitter += Math.Abs(valid[i] - valid[i - 1]);
            pairs++;
        }
        if (pairs > 0)
            jitter /= pairs;

        return (latency, jitter, loss);
    }
}

// Périphérique audio de sortie par défaut, volume et sourdine (Core Audio).
internal static class AudioInfo
{
    internal sealed record Snapshot(bool Available, string DeviceName,
        double VolumePercent, bool Muted);

    private static volatile Snapshot _current = new(false, "", 0, false);
    private static long _lastSample;
    private static int _busy;
    private static int _lastPropertyClearError;

    internal static Snapshot Current => _current;

    internal static void Sample()
    {
        long now = Environment.TickCount64;
        if (now - _lastSample < 1000 || Interlocked.Exchange(ref _busy, 1) != 0)
            return;
        _lastSample = now;
        _ = Task.Run(() =>
        {
            try
            {
                _current = ReadNow();
            }
            catch
            {
                _current = new Snapshot(false, "", 0, false);
            }
            finally
            {
                Volatile.Write(ref _busy, 0);
            }
        });
    }

    // Relevé synchrone pour l'aperçu hors écran et le diagnostic.
    internal static void RefreshNow()
    {
        try
        {
            _current = ReadNow();
        }
        catch
        {
            _current = new Snapshot(false, "", 0, false);
        }
    }

    internal static Snapshot ReadNow()
    {
        object? enumeratorObject = null;
        IMMDevice? device = null;
        IPropertyStore? store = null;
        object? volumeObject = null;
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MmDeviceEnumeratorComObject();
            enumeratorObject = enumerator;
            if (enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out device) != 0
                || device is null)
            {
                return new Snapshot(false, "", 0, false);
            }

            string name = "";
            if (device.OpenPropertyStore(0, out store) == 0 && store is not null)
            {
                var key = new PropertyKey
                {
                    FormatId = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
                    PropertyId = 14,
                };
                if (store.GetValue(ref key, out PropVariant value) == 0)
                {
                    try
                    {
                        if (value.Vt == 31)
                            name = Marshal.PtrToStringUni(value.PointerValue) ?? "";
                    }
                    finally
                    {
                        int result = PropVariantClear(ref value);
                        if (result < 0 && Interlocked.Exchange(ref _lastPropertyClearError, result) != result)
                        {
                            Program.WriteLog("Audio : impossible de libérer la propriété du périphérique (HRESULT 0x"
                                + result.ToString("X8", CultureInfo.InvariantCulture) + ").");
                        }
                    }
                }
            }

            Guid iid = typeof(IAudioEndpointVolume).GUID;
            if (device.Activate(ref iid, 0, IntPtr.Zero, out volumeObject) == 0
                && volumeObject is IAudioEndpointVolume volume
                && volume.GetMasterVolumeLevelScalar(out float level) >= 0
                && volume.GetMute(out bool muted) >= 0)
            {
                return new Snapshot(true, name.Length > 0 ? name : "Sortie audio",
                    Math.Clamp(level * 100.0, 0, 100), muted);
            }

            return new Snapshot(false, "", 0, false);
        }
        finally
        {
            Release(volumeObject);
            Release(store);
            Release(device);
            Release(enumeratorObject);
        }
    }

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
            Marshal.ReleaseComObject(value);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MmDeviceEnumeratorComObject
    {
    }

    private enum EDataFlow
    {
        Render = 0,
        Capture = 1,
        All = 2,
    }

    private enum ERole
    {
        Console = 0,
        Multimedia = 1,
        Communications = 2,
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(EDataFlow dataFlow, int stateMask, out IntPtr devices);
        int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        int RegisterEndpointNotificationCallback(IntPtr client);
        int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
            [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        int OpenPropertyStore(int access, out IPropertyStore properties);
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        int GetState(out int state);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        int GetCount(out int count);
        int GetAt(int index, out PropertyKey key);
        int GetValue(ref PropertyKey key, out PropVariant value);
        int SetValue(ref PropertyKey key, ref PropVariant value);
        int Commit();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        public Guid FormatId;
        public int PropertyId;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort Vt;
        [FieldOffset(8)] public IntPtr PointerValue;
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr notify);
        int UnregisterControlChangeNotify(IntPtr notify);
        int GetChannelCount(out uint count);
        int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        int GetMasterVolumeLevel(out float levelDb);
        int GetMasterVolumeLevelScalar(out float level);
        int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext);
        int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);
        int GetChannelVolumeLevel(uint channel, out float levelDb);
        int GetChannelVolumeLevelScalar(uint channel, out float level);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool muted, ref Guid eventContext);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
        int GetVolumeStepInfo(out uint step, out uint stepCount);
        int VolumeStepUp(ref Guid eventContext);
        int VolumeStepDown(ref Guid eventContext);
        int QueryHardwareSupport(out uint hardwareSupport);
        int GetVolumeRange(out float minDb, out float maxDb, out float incrementDb);
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant value);
}

// Informations matérielles statiques : Windows, CPU, GPU et mémoire.
internal static class HardwareInfo
{
    internal readonly record struct Line(string Text, Color Color);

    private static bool _loaded;
    private static string? _osText;
    private static string? _cpuName;
    private static int _cpuCores;
    private static string? _gpuName;
    private static string? _ramText;

    public static IReadOnlyList<Line> Lines
    {
        get
        {
            if (!_loaded)
            {
                _loaded = true;
                LoadOs();
                LoadCpu();
                LoadGpu();
                LoadRam();
            }

            var lines = new List<Line>(4);
            if (_osText is not null)
                lines.Add(new Line(_osText, Theme.Current.Accent1));

            if (_cpuName is not null)
            {
                string cpu = _cpuName;
                if (ThermalInfo.CpuClockMhz > 0)
                {
                    cpu += " · " + (ThermalInfo.CpuClockMhz / 1000.0)
                        .ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " GHz";
                }
                cpu += " · " + (_cpuCores > 0 ? _cpuCores : Environment.ProcessorCount) + " cœurs";
                lines.Add(new Line(cpu, Theme.Current.Cpu));
            }

            if (_gpuName is not null)
            {
                string gpu = _gpuName;
                if (ThermalInfo.GpuMemoryBytes > 0)
                {
                    string total = (ThermalInfo.GpuMemoryBytes / 1073741824.0)
                        .ToString("0", CultureInfo.InvariantCulture) + " Go";
                    gpu += ThermalInfo.GpuMemoryUsedBytes > 0
                        ? " · " + (ThermalInfo.GpuMemoryUsedBytes / 1073741824.0)
                            .ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + "/" + total
                        : " · " + total;
                }
                lines.Add(new Line(gpu, Theme.Current.Gpu));
            }

            if (_ramText is not null)
                lines.Add(new Line(_ramText, Theme.Current.Ram));

            return lines;
        }
    }

    private static void LoadOs()
    {
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key is null)
                return;

            string product = key.GetValue("ProductName") as string ?? "Windows";
            string version = key.GetValue("DisplayVersion") as string ?? "";
            string build = key.GetValue("CurrentBuild") as string ?? "";

            // Windows 11 garde « Windows 10 » dans ProductName : on corrige d'après le numéro de build.
            if (int.TryParse(build, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
                && number >= 22000)
                product = product.Replace("Windows 10", "Windows 11");

            string text = product;
            if (version.Length > 0)
                text += " · " + version;
            if (build.Length > 0)
                text += " (build " + build + ")";
            _osText = text;
        }
        catch
        {
            // information facultative
        }
    }

    private static void LoadCpu()
    {
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(
                @"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            string name = key?.GetValue("ProcessorNameString") as string ?? "";
            _cpuName = name.Replace("(R)", "").Replace("(TM)", "").Replace("  ", " ").Trim();

            int cores = 0;
            using (var searcher = new ManagementObjectSearcher("SELECT NumberOfCores FROM Win32_Processor"))
            {
                using ManagementObjectCollection results = searcher.Get();
                foreach (ManagementObject obj in results)
                {
                    using (obj)
                        cores += (int)ToUInt(obj["NumberOfCores"]);
                }
            }
            _cpuCores = cores;
        }
        catch
        {
            // information facultative
        }
    }

    private static void LoadGpu()
    {
        try
        {
            var names = new List<string>();
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
            using ManagementObjectCollection results = searcher.Get();
            foreach (ManagementObject obj in results)
            {
                using (obj)
                {
                    if (obj["Name"] is string name && name.Length > 0 && !names.Contains(name))
                        names.Add(name);
                }
            }

            if (names.Count > 0)
                _gpuName = string.Join(" / ", names);
        }
        catch
        {
            // information facultative
        }
    }

    private static void LoadRam()
    {
        try
        {
            ulong total = 0;
            string manufacturer = "";
            uint speed = 0;

            using (var searcher = new ManagementObjectSearcher(
                "SELECT Manufacturer,Capacity,Speed,ConfiguredClockSpeed FROM Win32_PhysicalMemory"))
            {
                using ManagementObjectCollection results = searcher.Get();
                foreach (ManagementObject obj in results)
                {
                    using (obj)
                    {
                        total += ToULong(obj["Capacity"]);
                        if (obj["Manufacturer"] is string maker && maker.Trim().Length > 0)
                            manufacturer = maker.Trim();

                        uint configured = ToUInt(obj["ConfiguredClockSpeed"]);
                        uint nominal = ToUInt(obj["Speed"]);
                        speed = Math.Max(speed, configured > 0 ? configured : nominal);
                    }
                }
            }

            if (total == 0)
            {
                var status = new NativeMethods.MemoryStatusEx
                {
                    Length = (uint)Marshal.SizeOf<NativeMethods.MemoryStatusEx>(),
                };
                if (NativeMethods.GlobalMemoryStatusEx(ref status))
                    total = status.TotalPhys;
            }

            string text = manufacturer.Length > 0 ? manufacturer + " " : "";
            text += Program.FormatSize((long)total);
            if (speed > 0)
                text += " · " + speed.ToString(CultureInfo.InvariantCulture) + " MT/s";
            _ramText = text;
        }
        catch
        {
            // information facultative
        }
    }

    private static ulong ToULong(object? value)
    {
        try
        {
            return value is null ? 0 : Convert.ToUInt64(value, CultureInfo.InvariantCulture);
        }
        catch
        {
            return 0;
        }
    }

    private static uint ToUInt(object? value)
    {
        try
        {
            return value is null ? 0 : Convert.ToUInt32(value, CultureInfo.InvariantCulture);
        }
        catch
        {
            return 0;
        }
    }
}

// Échantillonne le trafic réseau des interfaces actives et conserve les 60 dernières
// secondes pour tracer les courbes. Le débit est lissé sur ~2 s : les compteurs de la
// carte montent par paquets, une mesure sur un seul intervalle est très bruitée.
internal sealed class TrafficSampler
{
    private const long RateWindowMs = 2000;
    private const long NetworkEnumerationIntervalMs = 30_000;
    private const long EmptyNetworkRetryMs = 1_000;

    internal static long GetNetworkEnumerationInterval(int interfaceCount) =>
        interfaceCount == 0 ? EmptyNetworkRetryMs : NetworkEnumerationIntervalMs;

    private readonly TimeHistory _history = new();

    private readonly double[] _down = new double[TimeHistory.Capacity];
    private readonly double[] _up = new double[TimeHistory.Capacity];
    private readonly Dictionary<string, (long Rx, long Tx)> _interfaces = new();
    private readonly List<(long Stamp, long Rx, long Tx)> _recent = new();
    private NetworkInterface[] _nics = Array.Empty<NetworkInterface>();
    private long _nicsStamp;

    public double DownNow { get; private set; }
    public double UpNow { get; private set; }
    public int Count => _history.Count;

    internal static void AccumulateInterface(string key, Func<(long Rx, long Tx)> readCounters,
        HashSet<string> seen, IDictionary<string, (long Rx, long Tx)> interfaces,
        ref long rx, ref long tx)
    {
        if (key.Length == 0 || seen.Contains(key))
            return;

        (long Rx, long Tx) counters;
        try
        {
            counters = readCounters();
        }
        catch
        {
            // Une référence obsolète ne doit pas produire un delta à la reconnexion.
            interfaces.Remove(key);
            throw;
        }

        seen.Add(key);
        if (interfaces.TryGetValue(key, out (long Rx, long Tx) last))
        {
            rx += Math.Max(0, counters.Rx - last.Rx);
            tx += Math.Max(0, counters.Tx - last.Tx);
        }
        interfaces[key] = counters;
    }

    public long Sample()
    {
        long now = Environment.TickCount64;
        if (_nicsStamp == 0 || now - _nicsStamp >= GetNetworkEnumerationInterval(_nics.Length))
        {
            // Les interfaces actives sont conservées 30 s. Un résultat vide est
            // retesté après 1 s pour détecter rapidement une nouvelle interface.
            _nicsStamp = now;
            try
            {
                _nics = NetworkInterface.GetAllNetworkInterfaces();
            }
            catch (NetworkInformationException)
            {
                _nics = [];
                _interfaces.Clear();
                _recent.Clear();
                Push(0, 0);
                return 0;
            }
        }

        // Delta par interface depuis le relevé précédent : une interface qui apparaît
        // démarre à zéro (pas de pic sur ses compteurs cumulés), une qui disparaît est
        // oubliée, et une réinitialisation ne produit pas de valeur négative.
        // Une même carte peut être énumérée plusieurs fois (une entrée par couche de
        // filtres réseau : WFP, Npcap, QoS…) avec les mêmes compteurs : on ne la compte
        // qu'une fois, via son adresse MAC.
        long rx = 0;
        long tx = 0;
        var seen = new HashSet<string>();
        foreach (NetworkInterface nic in _nics)
        {
            try
            {
                if (nic.OperationalStatus != OperationalStatus.Up
                    || nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel
                        or NetworkInterfaceType.Unknown)
                    continue;

                string mac = nic.GetPhysicalAddress().ToString();
                string key = mac.Length == 0 ? nic.Id : mac;
                AccumulateInterface(key, () =>
                {
                    IPInterfaceStatistics stats = nic.GetIPStatistics();
                    return (stats.BytesReceived, stats.BytesSent);
                }, seen, _interfaces, ref rx, ref tx);
            }
            catch
            {
                // interface retirée entre deux lectures : on l'ignore
            }
        }

        foreach (string id in _interfaces.Keys.Where(id => !seen.Contains(id)).ToArray())
            _interfaces.Remove(id);

        // Fenêtre glissante : le débit affiché est la moyenne sur les ~2 dernières secondes.
        _recent.Add((now, rx, tx));
        while (_recent.Count > 1 && now - _recent[1].Stamp >= RateWindowMs)
            _recent.RemoveAt(0);

        double seconds = (now - _recent[0].Stamp) / 1000.0;
        if (seconds > 0)
        {
            long windowRx = 0;
            long windowTx = 0;
            // Le delta porté par l'échantillon le plus ancien précède la fenêtre.
            foreach ((long _, long entryRx, long entryTx) in _recent.Skip(1))
            {
                windowRx += entryRx;
                windowTx += entryTx;
            }
            Push(windowRx / seconds, windowTx / seconds);
        }
        return rx + tx;
    }

    // Ajoute un point à l'historique (utilisé par la mesure et par l'aperçu).
    public void Push(double down, double up)
    {
        DownNow = Math.Max(0, down);
        UpNow = Math.Max(0, up);
        int index = _history.Add(Environment.TickCount64);
        _down[index] = DownNow;
        _up[index] = UpNow;
    }

    // index 0 = le plus ancien échantillon conservé.
    public (double Down, double Up) At(int index)
    {
        int i = _history.Index(index);
        return (_down[i], _up[i]);
    }
}

// Processus les plus gourmands (CPU et mémoire), relevés une fois par seconde.
internal static class ProcessSampler
{
    internal readonly record struct Entry(string Name, double Cpu, double Ram);

    private static readonly object Gate = new();
    private static Entry[] _top = Array.Empty<Entry>();
    private static Dictionary<int, TimeSpan> _lastCpu = new();
    private static long _stamp;
    private static long _lastSample;
    private static int _busy;

    internal static IReadOnlyList<Entry> Top
    {
        get { lock (Gate) return _top; }
    }

    internal static void Sample() => ScheduleSample(SampleCore);

    internal static void ScheduleSample(Action sample)
    {
        ArgumentNullException.ThrowIfNull(sample);
        long now = Environment.TickCount64;
        if (now - _lastSample < 1000 || Interlocked.Exchange(ref _busy, 1) != 0)
            return;
        _lastSample = now;
        _ = Task.Run(() =>
        {
            try
            {
                sample();
            }
            catch
            {
                // Le dernier instantané reste affiché si l'énumération échoue.
            }
            finally
            {
                Volatile.Write(ref _busy, 0);
            }
        });
    }

    private static void SampleCore()
    {
        long now = Environment.TickCount64;
        double seconds = _stamp == 0 ? 0 : (now - _stamp) / 1000.0;
        _stamp = now;

        int cores = Environment.ProcessorCount;
        var current = new Dictionary<int, TimeSpan>();
        var entries = new List<Entry>();
        foreach (Process process in Process.GetProcesses())
        {
            try
            {
                TimeSpan cpu = process.TotalProcessorTime;
                current[process.Id] = cpu;
                if (seconds > 0 && _lastCpu.TryGetValue(process.Id, out TimeSpan last))
                {
                    double percent = (cpu - last).TotalSeconds / seconds / cores * 100.0;
                    if (percent > 0)
                        entries.Add(new Entry(process.ProcessName, percent, process.WorkingSet64 / 1048576.0));
                }
            }
            catch
            {
                // processus protégé ou terminé entre-temps : on l'ignore
            }
            finally
            {
                process.Dispose();
            }
        }
        _lastCpu = current;

        Entry[] top = entries.OrderByDescending(entry => entry.Cpu).Take(3).ToArray();
        lock (Gate)
            _top = top;
    }
}

// Capture des FPS du jeu au premier plan : PresentMon (ETW) tourne dans une copie
// élevée de l'application et transmet son CSV par un canal nommé (rien sur disque).
internal static class FpsSampler
{
    private const int RetryMinutes = 10;
    private const int PipeConnectTimeoutMs = 90_000;

    private static readonly TimeHistory History = new();
    private static readonly double[] Values = new double[TimeHistory.Capacity];
    private static readonly Dictionary<int, int> Frames = new();
    // Temps de frame récents (ms) du jeu observé : fenêtre glissante d'une seconde.
    private static readonly Queue<double> RecentFrameTimes = new();
    private static double _recentFrameSum;
    private static long _lastFrameStamp;
    private static readonly object Gate = new();

    private static double _now;
    private static string _gameName = "";
    private static int _watchPid;
    private static DateTime _watchStart;
    private static volatile bool _gameActive;
    private static volatile bool _connected;
    private static NamedPipeServerStream? _pipe;
    private static Process? _captureChild;
    private static bool _captureStarting;
    private static bool _captureStopping;
    private static long _lastDiag;

    // Histogramme des temps de frame (ms) de la partie en cours, pour les percentiles.
    private const int MaxFrameTimeMs = 1000;
    private static readonly int[] FrameTimes = new int[MaxFrameTimeMs + 1];
    private static long _frameTotal;
    private static double _frameTimeSum;

    private static DateTime _retryAfter = DateTime.MinValue;
    private static string? _error;

    internal readonly record struct SessionStats(double Average, double Low1, double Low01, double Min);

    internal readonly record struct ChartSnapshot(bool Playing, bool Capturing, string GameName,
        double Fps, int Count, SessionStats Stats);

    // Vrai tant que le jeu observé reste au premier plan en plein écran.
    internal static bool GameActive => _gameActive;

    internal static ChartSnapshot ReadChart(Span<double> history)
    {
        lock (Gate)
        {
            if (!_gameActive)
                return new ChartSnapshot(false, false, "", 0, 0, default);
            int count = Math.Min(History.Count, history.Length);
            int start = History.Count - count;
            for (int i = 0; i < count; i++)
                history[i] = Values[History.Index(start + i)];
            return new ChartSnapshot(true, _connected, _gameName, _now, count, ReadStats());
        }
    }

    // Erreur à signaler une seule fois à l'utilisateur (null si rien à dire).
    internal static string? ConsumeError()
    {
        lock (Gate)
        {
            string? error = _error;
            _error = null;
            return error;
        }
    }

    // Appelé une fois par seconde : suit le jeu lancé, démarre la capture si besoin
    // et complète l'historique. Le tableau disparaît dès que le jeu est fermé.
    internal static void Sample(IReadOnlyCollection<string> ignoredApplications)
    {
        GameDetection.Game? game = GameDetection.ForegroundGame(ignoredApplications);
        if (UpdateGame(game) && game is { } current)
            Program.WriteLog("FPS : jeu détecté " + current.Name + " (" + current.Pid + ")");

        bool enabled = (Program.EffectivePanels & Program.PanelKind.Fps) != 0;
        if (enabled && _gameActive)
            _ = StartCaptureAsync(Process.Start);
        else
            StopCapture();

        int frames;
        string received;
        lock (Gate)
        {
            Frames.TryGetValue(_watchPid, out frames);
            received = string.Join(", ", Frames.OrderByDescending(entry => entry.Value)
                .Take(3).Select(entry => entry.Key + "=" + entry.Value));
            Frames.Clear();
        }

        // Rien ne remonte pour le jeu alors que la capture tourne : on trace l'état
        // dans le journal (au plus une ligne toutes les 10 s) pour pouvoir diagnostiquer.
        if (_connected && _gameActive && frames == 0
            && Environment.TickCount64 - _lastDiag >= 10_000)
        {
            _lastDiag = Environment.TickCount64;
            Program.WriteLog("FPS : 0 image pour le jeu " + _watchPid
                + (received.Length > 0 ? " · reçues : " + received : " · aucune image reçue"));
        }
    }

    // Complète la courbe à la cadence du rendu (appelé par le moteur de rendu) :
    // FPS glissant sur la dernière seconde, donc bien plus réactif qu'un comptage
    // par seconde.
    internal static void CurveTick()
    {
        lock (Gate)
        {
            if (!_gameActive)
                return;
            Push(SlidingFps());
        }
    }

    // Images reçues pour le jeu observé pendant la dernière seconde, d'après les
    // horodatages de présentation (et non l'arrivée des lignes, livrées par paquets).
    private static double SlidingFps()
    {
        lock (Gate)
        {
            if (RecentFrameTimes.Count == 0 || Environment.TickCount64 - _lastFrameStamp > 2000)
            {
                // Jeu en pause ou terminé : on repart de zéro au prochain rendu.
                RecentFrameTimes.Clear();
                _recentFrameSum = 0;
                return 0;
            }
            return RecentFrameTimes.Count * 1000.0 / _recentFrameSum;
        }
    }

    // Changer le jeu et effacer ses mesures sont une seule opération pour le rendu.
    internal static bool UpdateGame(GameDetection.Game? game)
    {
        lock (Gate)
        {
            if (game is not { } current)
            {
                _watchPid = 0;
                _gameActive = false;
                return false;
            }

            if (_gameActive && current.Pid == _watchPid && string.Equals(_gameName, current.Name, StringComparison.OrdinalIgnoreCase)
                && (_watchStart == current.StartedAt || current.StartedAt == default))
                return false;

            _watchPid = current.Pid;
            _gameName = current.Name;
            _watchStart = current.StartedAt;
            _now = 0;
            History.Clear();
            Array.Clear(FrameTimes);
            _frameTotal = 0;
            _frameTimeSum = 0;
            RecentFrameTimes.Clear();
            _recentFrameSum = 0;
            Frames.Clear();
            _retryAfter = DateTime.MinValue; // nouveau jeu : nouvelle tentative immédiate
            _gameActive = true;
            return true;
        }
    }

    // Alimente l'historique sans capture réelle (aperçu de l'écran), statistiques comprises.
    internal static void Simulate(double value)
    {
        int ms = Math.Clamp((int)Math.Round(1000.0 / Math.Max(value, 1)), 1, MaxFrameTimeMs);
        lock (Gate)
        {
            _gameName = "Jeu (aperçu)";
            _gameActive = true;
            FrameTimes[ms]++;
            _frameTotal++;
            _frameTimeSum += ms;
            Push(value);
        }
    }

    // Statistiques de la partie en cours (percentiles sur les temps de frame).
    private static SessionStats ReadStats()
    {
        if (_frameTotal == 0)
            return default;
        return new SessionStats(
            1000.0 * _frameTotal / _frameTimeSum,
            1000.0 / PercentileMs(0.99),
            1000.0 / PercentileMs(0.999),
            1000.0 / PercentileMs(1.0));
    }

    // Temps de frame tel que la proportion demandée des frames soit plus rapide
    // (0.99 = 1 % des frames sont plus lentes : le « 1 % low »).
    private static double PercentileMs(double percentile)
    {
        long target = Math.Max(1, (long)Math.Ceiling(_frameTotal * percentile));
        long seen = 0;
        for (int ms = 1; ms <= MaxFrameTimeMs; ms++)
        {
            seen += FrameTimes[ms];
            if (seen >= target)
                return ms;
        }
        return MaxFrameTimeMs;
    }

    internal static void Push(double value)
    {
        lock (Gate)
        {
            _now = Math.Max(0, value);
            int index = History.Add(Environment.TickCount64);
            Values[index] = _now;
        }
    }

    // La fermeture du canal demande à l'enfant de libérer sa session ETW,
    // même si PresentMon ne transmet aucune ligne CSV.
    internal static void StopCapture()
    {
        NamedPipeServerStream? pipe;
        lock (Gate)
        {
            if (_captureStopping || (_pipe is null && !_captureStarting))
                return;
            pipe = _pipe;
            _captureStopping = true;
            _connected = false;
        }

        try
        {
            pipe?.Dispose();
        }
        catch
        {
            // déjà fermé
        }
    }

    private static void WaitForCaptureExit(Process? process)
    {
        try
        {
            if (process is not null && !process.WaitForExit(10_000))
                process.Kill(entireProcessTree: true);
        }
        catch
        {
            // processus déjà terminé ou handle déjà libéré
        }
    }

    // Une demande d'élévation à la fois, sans bloquer la boucle de messages Windows.
    internal static Task StartCaptureAsync(Func<ProcessStartInfo, Process?> launch)
    {
        lock (Gate)
        {
            if (_pipe is not null || _captureStarting || _captureStopping || DateTime.Now < _retryAfter)
                return Task.CompletedTask;
            _captureStarting = true;
        }

        return Task.Run(() =>
        {
            try
            {
                StartCaptureCore(launch);
            }
            finally
            {
                lock (Gate)
                {
                    _captureStarting = false;
                    if (_pipe is null)
                        _captureStopping = false;
                }
            }
        });
    }

    private static void StartCaptureCore(Func<ProcessStartInfo, Process?> launch)
    {
        string? exe = Environment.ProcessPath;
        if (exe is null)
            return;

        NamedPipeServerStream? pipe = null;
        Process? child = null;
        try
        {
            string pipeName;
            lock (Gate)
            {
                if (_captureStopping)
                    return;
                // Une ancienne copie élevée ne doit pas se connecter à la capture suivante.
                pipeName = $"EcranLCD-fps-{Environment.ProcessId}-{Guid.NewGuid():N}";
                pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                _pipe = pipe;
            }

            long parentStartTicks;
            using (Process current = Process.GetCurrentProcess())
                parentStartTicks = current.StartTime.Ticks;

            var info = new ProcessStartInfo
            {
                FileName = exe,
                UseShellExecute = true,
                Verb = "runas",
            };
            info.ArgumentList.Add("--fps-capture");
            info.ArgumentList.Add(pipeName);
            info.ArgumentList.Add(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            info.ArgumentList.Add(parentStartTicks.ToString(CultureInfo.InvariantCulture));

            Program.WriteLog("FPS : demande de capture");
            lock (Gate)
            {
                if (_captureStopping)
                {
                    pipe.Dispose();
                    FinishCapture(pipe, wasConnected: false, error: null);
                    return;
                }
            }
            child = launch(info)
                ?? throw new InvalidOperationException("Impossible de lancer la capture.");

            lock (Gate)
            {
                if (!_captureStopping && ReferenceEquals(_pipe, pipe))
                {
                    // Publie l'enfant et démarre le lecteur dans le même verrou :
                    // StopCapture ne peut plus passer entre ces deux opérations.
                    _captureChild = child;
                    child = null; // le champ _captureChild devient responsable du handle
                    var thread = new Thread(() => ReadPipe(pipe))
                    {
                        IsBackground = true,
                        Name = "EcranLCD-fps",
                    };
                    thread.Start();
                    return;
                }
            }

            // L'arrêt est arrivé pendant Process.Start/UAC : fermer le canal avant d'attendre l'enfant.
            pipe?.Dispose();
            WaitForCaptureExit(child);
            child?.Dispose();
            FinishCapture(pipe, wasConnected: false, error: null);
        }
        catch (Exception ex)
        {
            string error = ex is System.ComponentModel.Win32Exception { NativeErrorCode: 1223 }
                ? "FPS : autorisation administrateur refusée."
                : "FPS : " + ex.Message;
            pipe?.Dispose();
            WaitForCaptureExit(child);
            child?.Dispose();
            FinishCapture(pipe, wasConnected: false, error: error);
        }
    }

    // Lit le CSV transmis par la copie élevée jusqu'à la fermeture du canal.
    private static void ReadPipe(NamedPipeServerStream pipe)
    {
        bool wasConnected = false;
        string? error = null;
        try
        {
            Task wait = pipe.WaitForConnectionAsync();
            if (!wait.Wait(PipeConnectTimeoutMs))
            {
                error = "FPS : la capture n'a pas démarré.";
                return;
            }

            lock (Gate)
            {
                if (_captureStopping)
                    return;
                _connected = true;
                wasConnected = true;
            }
            Program.WriteLog("FPS : capture connectée");
            using var reader = new StreamReader(pipe, Encoding.UTF8);
            int pidIndex = -1;
            int msIndex = -1;
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                if (line.StartsWith("ERROR ", StringComparison.Ordinal))
                {
                    lock (Gate)
                    {
                        if (!_captureStopping)
                            _error = "FPS : " + line["ERROR ".Length..];
                    }
                    continue;
                }
                CountFrame(line, ref pidIndex, ref msIndex);
            }
        }
        catch
        {
            // capture arrêtée
        }
        finally
        {
            pipe.Dispose();
            FinishCapture(pipe, wasConnected, error);
            Program.WriteLog("FPS : capture terminée");
        }
    }

    private static void FinishCapture(NamedPipeServerStream? pipe, bool wasConnected, string? error)
    {
        Process? child;
        lock (Gate)
        {
            if (!ReferenceEquals(_pipe, pipe))
                return;
            child = _captureChild;
            _captureChild = null;
            _connected = false;
        }

        WaitForCaptureExit(child);
        child?.Dispose();
        lock (Gate)
        {
            if (!_captureStopping)
            {
                // Fixe le délai avant de rendre possible un nouveau démarrage.
                _retryAfter = DateTime.Now.AddMinutes(wasConnected ? 2 : RetryMinutes);
                if (error is not null)
                    _error = error;
            }
            else
            {
                error = null;
            }
            _captureStopping = false;
            _pipe = null;
        }
        if (error is not null)
            Program.WriteLog(error);
    }

    internal static string[] ParseCsvLine(string line)
    {
        if (!line.Contains('"'))
            return line.Split(',');

        var fields = new List<string>();
        var field = new StringBuilder();
        bool quoted = false;
        bool quoteClosed = false;
        for (int i = 0; i < line.Length; i++)
        {
            char character = line[i];
            if (character == ',' && !quoted)
            {
                fields.Add(field.ToString());
                field.Clear();
                quoteClosed = false;
            }
            else if (character == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (quoted)
                {
                    quoted = false;
                    quoteClosed = true;
                }
                else if (field.Length != 0 || quoteClosed)
                    return [];
                else
                    quoted = true;
            }
            else if (quoteClosed)
                return [];
            else
                field.Append(character);
        }
        if (quoted)
            return [];

        fields.Add(field.ToString());
        return fields.ToArray();
    }

    internal static bool TryParseFrameTime(string? text, out double milliseconds)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out milliseconds)
            && double.IsFinite(milliseconds) && milliseconds > 0)
            return true;

        milliseconds = 0;
        return false;
    }

    // Une ligne CSV = une image présentée ; on compte les images par processus et
    // on alimente l'histogramme des temps de frame du jeu observé.
    private static void CountFrame(string line, ref int pidIndex, ref int msIndex)
    {
        string[] fields = ParseCsvLine(line);
        if (pidIndex < 0)
        {
            if (fields.Length == 0 || fields[0] != "Application")
                return;
            pidIndex = Array.IndexOf(fields, "ProcessID");
            msIndex = Array.IndexOf(fields, "MsBetweenPresents");
            if (pidIndex >= 0)
                Program.WriteLog("FPS : flux CSV reçu (ProcessID colonne " + pidIndex
                    + ", temps de frame " + (msIndex >= 0 ? "disponibles" : "absents") + ")");
            return;
        }

        if (fields.Length <= pidIndex
            || !int.TryParse(fields[pidIndex], NumberStyles.Integer, CultureInfo.InvariantCulture,
                out int pid))
            return;

        bool hasTiming = TryParseFrameTime(msIndex >= 0 && msIndex < fields.Length
            ? fields[msIndex] : null, out double ms);

        lock (Gate)
        {
            if (_captureStopping)
                return;
            Frames[pid] = Frames.TryGetValue(pid, out int count) ? count + 1 : 1;
            if (pid == _watchPid && hasTiming)
            {
                int bucket = (int)Math.Clamp(Math.Round(ms), 1, MaxFrameTimeMs);
                FrameTimes[bucket]++;
                _frameTotal++;
                _frameTimeSum += ms;

                // FPS glissant : somme des temps de frame des ~1000 dernières ms.
                RecentFrameTimes.Enqueue(ms);
                _recentFrameSum += ms;
                while (_recentFrameSum > 1000 && RecentFrameTimes.Count > 0)
                    _recentFrameSum -= RecentFrameTimes.Dequeue();
                _lastFrameStamp = Environment.TickCount64;
            }
        }
    }
}

// Copie élevée de l'application : lance PresentMon et recopie son CSV dans le canal
// nommé fourni par l'instance principale, jusqu'à ce que celle-ci se termine.
internal static class FpsCapture
{
    internal readonly record struct CaptureResult(bool StoppedByParent, int ExitCode, int Lines,
        long ElapsedMs, bool StreamDrained);

    internal static int Run(string pipeName, int parentPid, long parentStartTicks)
    {
        try
        {
            return RunCore(pipeName, parentPid, parentStartTicks);
        }
        catch (Exception ex)
        {
            // La fermeture du canal avec l'application peut lever « Pipe is broken » :
            // une fin de capture n'est pas une erreur à montrer à l'utilisateur.
            Program.WriteLog("FPS : fin de capture (" + ex.Message + ")");
            return 1;
        }
    }

    internal static bool IsValidCapturePipeName(string? pipeName)
    {
        if (pipeName is null || !pipeName.StartsWith("EcranLCD-fps-", StringComparison.Ordinal))
            return false;
        string[] parts = pipeName.Split('-');
        return parts.Length == 4
            && parts[0] == "EcranLCD"
            && parts[1] == "fps"
            && int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int pid)
            && pid > 0
            && Guid.TryParseExact(parts[3], "N", out _);
    }

    internal static bool IsParentAlive(int pid, long startTicks)
    {
        if (pid <= 0 || startTicks <= 0)
            return false;
        try
        {
            using Process process = Process.GetProcessById(pid);
            return !process.HasExited && process.StartTime.Ticks == startTicks;
        }
        catch
        {
            return false;
        }
    }

    private static int RunCore(string pipeName, int parentPid, long parentStartTicks)
    {
        if (!IsValidCapturePipeName(pipeName) || parentPid <= 0 || parentStartTicks <= 0)
            return 1;
        if (!IsParentAlive(parentPid, parentStartTicks))
            return 0;

        using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous);
        try
        {
            pipe.Connect(30_000);
        }
        catch
        {
            return 1;
        }

        Task pipeClosed = WaitForCapturePipeCloseAsync(pipe);
        bool ParentAlive() => pipe.IsConnected && !pipeClosed.IsCompleted
            && IsParentAlive(parentPid, parentStartTicks);
        try
        {
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
            string presentMon = Path.Combine(AppContext.BaseDirectory, "PresentMon.exe");
            if (!File.Exists(presentMon))
            {
                writer.WriteLine("ERROR PresentMon.exe est absent de l'application.");
                return 1;
            }

            // Le helper choisit lui-même le nom de la session qu'il pourra arrêter.
            string sessionName = $"EcranLCD-fps-{parentPid}-{Guid.NewGuid():N}";
            return CaptureWithRetries(writer, presentMon, sessionName, ParentAlive);
        }
        catch (IOException) when (!ParentAlive())
        {
            // La fermeture du canal peut interrompre le dernier vidage du writer.
            return 0;
        }
    }

    private static int CaptureWithRetries(TextWriter writer, string presentMon, string sessionName,
        Func<bool> parentAlive)
    {
        // Une tentative qui n'a livré aucune donnée est retentée tant que
        // l'application appelante tourne (conflit de session ETW passager…).
        ProcessStartInfo start = CreatePresentMonStartInfo(presentMon, sessionName);
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            if (!parentAlive())
                return 0;

            CaptureResult result = CaptureOnce(writer, start, parentAlive);
            // TerminateProcess n'arrête pas la session ETW ouverte par PresentMon.
            if (!result.StreamDrained)
                StopPresentMonSession(presentMon, sessionName);
            if (result.StoppedByParent || !parentAlive())
                return 0;
            if (attempt == 3 || !result.StreamDrained || result.Lines > 0 || result.ElapsedMs >= 10_000)
                return result.ExitCode == 0 ? 0 : 1;

            Program.WriteLog("FPS : PresentMon a échoué (code " + result.ExitCode
                + "), nouvelle tentative");
            Thread.Sleep(3000);
        }
        return 0;
    }

    private static async Task WaitForCapturePipeCloseAsync(NamedPipeClientStream pipe)
    {
        try
        {
            await pipe.ReadAsync(new byte[1]).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            // Le parent a fermé le canal ou le helper quitte la capture.
        }
    }

    private static void StopPresentMonSession(string presentMon, string sessionName)
    {
        var start = new ProcessStartInfo
        {
            FileName = presentMon,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add("--session_name");
        start.ArgumentList.Add(sessionName);
        start.ArgumentList.Add("--terminate_existing_session");
        try
        {
            using Process? process = Process.Start(start);
            if (process is not null && !process.WaitForExit(3000))
            {
                Kill(process);
                Program.WriteLog("FPS : l'arrêt de la session ETW n'a pas répondu.");
            }
            else if (process is not null && process.ExitCode != 0)
            {
                Program.WriteLog("FPS : arrêt de la session ETW (code " + process.ExitCode + ")");
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Program.WriteLog("FPS : arrêt de la session ETW impossible - " + ex.Message);
        }
    }

    internal static ProcessStartInfo CreatePresentMonStartInfo(string presentMon, string sessionName)
    {
        var start = new ProcessStartInfo
        {
            FileName = presentMon,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add("--session_name");
        start.ArgumentList.Add(sessionName);
        start.ArgumentList.Add("--output_stdout");
        start.ArgumentList.Add("--no_console_stats");
        return start;
    }

    // Une session de capture ; StoppedByParent si elle s'est arrêtée avec
    // l'application appelante.
    internal static CaptureResult CaptureOnce(TextWriter writer, ProcessStartInfo start, Func<bool> parentAlive)
    {
        const int parentPollMs = 500;
        const int drainTimeoutMs = 2000;
        long started = Environment.TickCount64;
        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
            Program.WriteLog("FPS : PresentMon démarré");
        }
        catch (Exception ex)
        {
            writer.WriteLine("ERROR " + ex.Message);
            Program.WriteLog("FPS : PresentMon n'a pas démarré - " + ex.Message);
            return new CaptureResult(false, -1, 0, 0, StreamDrained: true);
        }

        int lines = 0;
        bool stoppedByParent = false;
        bool drained = false;
        long nextParentPoll = started;
        long? drainDeadline = null;
        StreamReader output = process.StandardOutput;
        Task<string?>? pendingRead = null;
        using var writeDeadline = new CancellationTokenSource();
        try
        {
            while (true)
            {
                long now = Environment.TickCount64;
                if (now >= nextParentPoll)
                {
                    nextParentPoll = now + parentPollMs;
                    if (!parentAlive())
                    {
                        stoppedByParent = true;
                        break;
                    }
                    if (drainDeadline is null && process.HasExited)
                        drainDeadline = now + drainTimeoutMs;
                }
                if (now >= drainDeadline)
                    break;

                pendingRead ??= output.ReadLineAsync();
                if (!pendingRead.Wait(parentPollMs))
                    continue;

                string? line = pendingRead.GetAwaiter().GetResult();
                pendingRead = null;
                if (line is null)
                {
                    drained = process.WaitForExit(drainTimeoutMs);
                    break;
                }

                writeDeadline.CancelAfter(drainTimeoutMs);
                writer.WriteLineAsync(line.AsMemory(), writeDeadline.Token).GetAwaiter().GetResult();
                writeDeadline.CancelAfter(Timeout.Infinite);
                lines++;
            }
        }
        catch (Exception ex)
        {
            stoppedByParent = !parentAlive();
            if (!stoppedByParent)
                Program.WriteLog("FPS : flux PresentMon interrompu - " + ex.GetBaseException().Message);
        }
        finally
        {
            if (!drained)
                Kill(process);
            if (pendingRead is null)
                output.Dispose();
            else
            {
                // La lecture restante n'accède qu'à stdout. Elle libère son flux
                // une fois terminée ; une session incomplète n'est pas retentée.
                _ = pendingRead.ContinueWith(completed =>
                {
                    _ = completed.Exception;
                    output.Dispose();
                }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }
        }

        int exitCode = drained ? process.ExitCode : -1;
        Program.WriteLog("FPS : fin de capture PresentMon (code " + exitCode + ")");
        return new CaptureResult(stoppedByParent, exitCode, lines, Environment.TickCount64 - started, drained);
    }

    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                if (!process.WaitForExit(2000))
                    Program.WriteLog("FPS : PresentMon encore actif après arrêt.");
            }
        }
        catch (Exception ex)
        {
            Program.WriteLog("FPS : arrêt PresentMon impossible - " + ex.Message);
        }
    }
}

// Moteur de rendu : relève les capteurs et compose la trame sur un thread dédié.
// Le relevé du processeur via PawnIO prend ~200 ms ; le faire ici évite de figer
// le menu et l'icône de notification.
internal sealed class Renderer : IDisposable
{
    private readonly LcdController _lcd;
    private readonly Func<Program.SleepStatus> _status;
    private readonly int _quality;
    private readonly object _gate = new();
    private readonly object _frameGate = new();
    private readonly ManualResetEventSlim _stop = new();
    private readonly TaskCompletionSource<bool> _coolingRestored = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile int _intervalMs;
    private volatile bool _exit;
    private volatile bool _rebuildBase;
    private int _cleaned;
    private Thread? _thread;

    private Bitmap? _source;
    private Bitmap? _pendingSource;
    private Bitmap? _base;
    private Program.PanelLayout? _baseLayout;
    private Bitmap? _frame;
    private Graphics? _graphics;
    private Program.DriveSnapshot[] _drives = Array.Empty<Program.DriveSnapshot>();
    private long _lastDriveRefresh;
    private long _lastFrameSent;
    private string? _lastError;
    private readonly TrafficSampler _traffic = new();
    private readonly SystemSampler _system = new();
    private readonly CpuCoreSampler _cores = new();
    private readonly DailyTraffic _dailyTraffic = TaskbarMonitorSettings.LoadTraffic();
    private volatile TaskbarDisplaySettings? _taskbarDisplay;
    internal volatile Program.PanelLayout? DesktopScreen;
    private TaskbarDisplaySettings? _sampledTaskbarDisplay;
    private TaskbarMetrics? _taskbarMetrics;
    private long _nextTaskbarTrafficSample;
    private long _nextTaskbarMetrics;

    internal TaskbarDisplaySettings? TaskbarDisplay { set => _taskbarDisplay = value; }
    internal TaskbarMetrics? TaskbarSnapshot => Volatile.Read(ref _taskbarMetrics);

    public Renderer(Bitmap source, int quality, double intervalSeconds,
        LcdController lcd, Func<Program.SleepStatus> status)
    {
        _source = source;
        _quality = quality;
        _intervalMs = Program.RefreshIntervalMilliseconds(intervalSeconds);
        _lcd = lcd;
        _status = status;
    }

    // Remplace l'image de fond ; l'ancienne est libérée par le thread de rendu.
    public void SetSource(Bitmap source)
    {
        Bitmap? stale;
        lock (_gate)
        {
            stale = _pendingSource;
            _pendingSource = source;
        }
        stale?.Dispose();
        _rebuildBase = true;
    }

    // Force le recalcul du fond (thème ou tableaux modifiés).
    public void RemakeBase() => _rebuildBase = true;

    public void SetInterval(double seconds) =>
        Interlocked.Exchange(ref _intervalMs, Program.RefreshIntervalMilliseconds(seconds));

    // Compose la première trame (appelé avant le démarrage du thread).
    public byte[] RenderFirst()
    {
        long now = Environment.TickCount64;
        SampleTraffic(now);
        ThermalInfo.Sample(force: true);
        _system.Sample();
        _cores.Sample();
        NetworkAdvancedInfo.Sample();
        AudioInfo.Sample();
        _drives = Program.ReadDrives();
        return RenderFrame();
    }

    public void Start()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "EcranLCD-rendu" };
        _thread.Start();
    }

    private void Loop()
    {
        try
        {
            while (!_exit)
            {
                long started = Environment.TickCount64;
                try
                {
                    Tick();
                }
                catch (Exception ex)
                {
                    // on conserve la trame précédente, mais on trace la première occurrence
                    string message = ex.GetType().Name + ": " + ex.Message;
                    if (message != _lastError)
                    {
                        _lastError = message;
                        Program.WriteLog("rendu : " + message);
                    }
                }

                // La boucle tourne au moins une fois par seconde (pour la surveillance
                // thermique), même si l'écran n'est rafraîchi que moins souvent.
                int tick = Math.Min(_intervalMs, 1000);
                int wait = (int)(tick - (Environment.TickCount64 - started));
                if (_stop.Wait(Math.Clamp(wait, 20, 2000)))
                    break;
            }
        }
        finally
        {
            CleanupResources();
        }
    }

    private void Tick()
    {
        Bitmap? incoming;
        lock (_gate)
        {
            incoming = _pendingSource;
            _pendingSource = null;
            if (incoming is not null)
            {
                _source?.Dispose();
                _source = incoming;
                _rebuildBase = true;
            }
        }

        bool lcdEnabled = _lcd.Enabled;
        long now = Environment.TickCount64;
        TaskbarDisplaySettings? taskbar = _taskbarDisplay;
        bool taskbarDue = taskbar is not null
            && (!ReferenceEquals(taskbar, _sampledTaskbarDisplay) || now >= _nextTaskbarMetrics);
        lock (_frameGate)
        {
            ThermalInfo.Sample();
            if (lcdEnabled || now >= _nextTaskbarTrafficSample)
                SampleTraffic(now);

            if (lcdEnabled || taskbarDue)
                _system.Sample();

            if (lcdEnabled || (taskbarDue && taskbar!.NeedsNetwork))
                NetworkAdvancedInfo.Sample();
            if (lcdEnabled || (taskbarDue && taskbar!.NeedsAudio))
                AudioInfo.Sample();

            if (taskbarDue)
                PublishTaskbarMetrics(now, taskbar!);

            if (lcdEnabled)
            {
                _cores.Sample();
                FpsSampler.CurveTick();
            }
        }

        // Le bandeau système et l'alarme restent disponibles quand le LCD est éteint.
        if (!lcdEnabled)
        {
            _lastDriveRefresh = 0;
            _lastFrameSent = 0;
            return;
        }

        // Le rythme de la boucle peut être plus rapide que la fréquence
        // d'envoi choisie : on ne compose et n'envoie une trame que quand elle est due.
        now = Environment.TickCount64;
        if (now - _lastFrameSent < _intervalMs)
            return;
        _lastFrameSent = now;

        if (now - _lastDriveRefresh >= 1000)
        {
            _lastDriveRefresh = now;
            _drives = Program.ReadDrives();
            _rebuildBase = true;
        }

        _lcd.SetImage(RenderFrame());
    }

    private void SampleTraffic(long now)
    {
        _dailyTraffic.Record(DateOnly.FromDateTime(DateTime.Now), _traffic.Sample());
        _dailyTraffic.SaveIfDue(now);
        _nextTaskbarTrafficSample = now + 1_000;
    }

    private void PublishTaskbarMetrics(long now, TaskbarDisplaySettings display)
    {
        _sampledTaskbarDisplay = display;
        _nextTaskbarMetrics = now + 1_000;

        NetworkAdvancedInfo.Snapshot network = NetworkAdvancedInfo.Current;
        AudioInfo.Snapshot audio = AudioInfo.Current;
        var (pump, caseFan, gpuFan) = ThermalInfo.ReadFanSpeeds();
        var (freeBytes, freePercent) = display.NeedsSystemDrive ? TaskbarMetrics.ReadSystemDriveSpace() : default;
        double? vramUsed = ThermalInfo.AvailableGpuMemoryUsedBytes;

        Volatile.Write(ref _taskbarMetrics, new TaskbarMetrics(now, _traffic.UpNow, _traffic.DownNow,
            _system.CpuNow, _system.GpuNow, _system.MemoryUsedBytes, _system.DiskNow, _dailyTraffic.Bytes)
        {
            CpuPackageTemperature = ThermalInfo.CpuPackageTemperature,
            GpuCoreTemperature = ThermalInfo.GpuCoreTemp,
            GpuHotspotTemperature = ThermalInfo.GpuHotSpotTemp,
            SsdTemperature = ThermalInfo.Storages.Max(disk => (double?)disk.Temperature),
            CpuClockMhz = Positive(ThermalInfo.CpuClockMhz),
            GpuClockMhz = Positive(ThermalInfo.GpuCoreClockMhz),
            CpuWatts = Positive(ThermalInfo.CpuPowerWatts),
            GpuWatts = Positive(ThermalInfo.GpuPowerWatts),
            MemoryPercent = _system.MemoryUsedBytes.HasValue ? _system.RamNow : null,
            VramBytes = vramUsed,
            VramPercent = TaskbarMetrics.Percentage(vramUsed, ThermalInfo.GpuMemoryBytes),
            DiskReadRate = _system.DiskRatesAvailable ? _system.DiskReadNow : null,
            DiskWriteRate = _system.DiskRatesAvailable ? _system.DiskWriteNow : null,
            SystemDriveFreeBytes = freeBytes,
            SystemDriveFreePercent = freePercent,
            PumpRpm = pump,
            CaseFanRpm = caseFan,
            GpuFanRpm = gpuFan,
            LatencyMs = network.Samples > 0 && network.LossPercent < 100 ? network.LatencyMs : null,
            PacketLossPercent = network.Samples > 0 ? network.LossPercent : null,
            WifiSignalPercent = network.Kind == "Wi-Fi" && network.SignalPercent >= 0 ? network.SignalPercent : null,
            AudioVolumePercent = audio.Available ? audio.VolumePercent : null,
            AudioMuted = audio.Available ? audio.Muted : null,
        });

        static double? Positive(double value) => value > 0 ? value : null;
    }

    // Aperçu d'une disposition provisoire (fenêtre de réglages) : dessine une trame
    // avec l'ordre, les tableaux et l'alignement en cours d'édition, sans toucher à
    // celle envoyée à l'écran LCD.
    public Bitmap? PreviewLayout(Program.PanelLayout layout)
    {
        // Le thread de rendu peut être bloqué dans un pilote. Dans ce cas,
        // l'aperçu garde sa dernière image et réessaie au prochain tick.
        if (_exit || !Monitor.TryEnter(_frameGate))
            return null;
        try
        {
            Bitmap? source;
            lock (_gate)
                source = _source is null ? null : new Bitmap(_source);
            if (source is null)
                return null;

            using (source)
            {
                lock (Program.LayoutGate)
                {
                    // Le fond est recomposé : les disques suivent aussi la disposition éditée.
                    Program.DriveSnapshot[] drives = _drives;
                    using Bitmap baseFrame = Program.ComposeBase(source, drives, layout);
                    _previewFrame ??= new Bitmap(Program.PanelWidth, Program.PanelHeight,
                        PixelFormat.Format24bppRgb);
                    using (Graphics graphics = Graphics.FromImage(_previewFrame))
                        Program.DrawFrame(graphics, baseFrame, drives.Length, _traffic, _system,
                            _cores, _status(), layout, _dailyTraffic.Bytes);
                    return new Bitmap(_previewFrame);
                }
            }
        }
        finally
        {
            Monitor.Exit(_frameGate);
        }
    }

    private Bitmap? _previewFrame;

    private byte[] RenderFrame()
    {
        lock (_frameGate)
        {
            if (_source is null)
                return Array.Empty<byte>();

            _frame ??= new Bitmap(Program.PanelWidth, Program.PanelHeight, PixelFormat.Format24bppRgb);
            _graphics ??= Graphics.FromImage(_frame);
            lock (Program.LayoutGate)
            {
                Program.PanelLayout layout = Program.ResolveLayout(Program.PerformanceLayout, DesktopScreen);
                if (_base is null || _rebuildBase || layout != _baseLayout)
                {
                    _rebuildBase = false;
                    Bitmap updated = Program.ComposeBase(_source, _drives, layout);
                    _base?.Dispose();
                    _base = updated;
                    _baseLayout = layout;
                }
                Program.DrawFrame(_graphics, _base, _drives.Length, _traffic, _system, _cores,
                    _status(), layout, _dailyTraffic.Bytes);
            }
            // L'encodage lit la trame : il doit rester dans la section verrouillée,
            // sinon l'aperçu en direct ne peut pas la cloner en même temps.
            return Program.EncodeJpeg(_frame, _quality);
        }
    }

    internal Task<bool> StopForShutdown()
    {
        if (_exit)
            return _coolingRestored.Task;
        _exit = true;
        _stop.Set();
        return _coolingRestored.Task;
    }

    public void Dispose()
    {
        _ = StopForShutdown();
        Thread? thread = _thread;
        if (thread == Thread.CurrentThread)
            return;
        if (Program.JoinThread(thread, Program.ThreadJoinTimeout)
            || thread is null)
        {
            CleanupResources();
        }
        else
        {
            // Le thread terminera son nettoyage dans Loop ; l'arrêt de l'interface
            // ne doit jamais attendre indéfiniment un relevé de capteurs bloqué.
            Program.WriteLog("rendu : arrêt différé");
        }
    }

    private void CleanupResources()
    {
        if (Interlocked.Exchange(ref _cleaned, 1) != 0)
            return;

        // La restauration doit précéder les libérations qui peuvent bloquer.
        // Le thread de rendu reste le seul à écrire dans les contrôleurs.
        bool restored = false;
        Program.RunCleanup(() => restored = CoolingHardware.RestoreAutomatic(CoolingHardware.Channels),
            "rendu (retour du refroidissement en automatique)");
        _coolingRestored.TrySetResult(restored);

        Program.RunCleanup(() => _graphics?.Dispose(), "rendu (graphics)");
        _graphics = null;
        lock (_frameGate)
        {
            Program.RunCleanup(() => _frame?.Dispose(), "rendu (frame)");
            _frame = null;
            Program.RunCleanup(() => _previewFrame?.Dispose(), "rendu (aperçu)");
            _previewFrame = null;
            Program.RunCleanup(() => _base?.Dispose(), "rendu (fond)");
            _base = null;
        }
        lock (_gate)
        {
            Program.RunCleanup(() => _source?.Dispose(), "rendu (source)");
            _source = null;
            Program.RunCleanup(() => _pendingSource?.Dispose(), "rendu (source en attente)");
            _pendingSource = null;
        }
        Program.RunCleanup(() => _dailyTraffic.SaveIfDue(Environment.TickCount64, force: true), "rendu (trafic du jour)");
        Program.RunCleanup(_system.Dispose, "rendu (système)");
        Program.RunCleanup(_cores.Dispose, "rendu (cœurs)");
        Program.RunCleanup(ThermalInfo.Dispose, "rendu (capteurs)");
        Program.RunCleanup(_stop.Dispose, "rendu (signal d'arrêt)");
    }
}

// ---------------------------------------------------------------------------
// Éclairage ARGB natif : carte mère ASRock Polychrome USB (HID) et GPU ASRock
// (I2C via la bibliothèque ADL du pilote AMD). Aucun logiciel tiers n'est requis.
// ---------------------------------------------------------------------------
internal sealed class ArgbException : Exception
{
    public ArgbException(string message) : base(message) { }
    public ArgbException(string message, Exception inner) : base(message, inner) { }
}

internal sealed class RgbColor
{
    public byte R, G, B;

    public RgbColor(byte r, byte g, byte b)
    {
        R = r;
        G = g;
        B = b;
    }

    public static readonly RgbColor Black = new(0, 0, 0);
    public override string ToString() => $"{R:X2}{G:X2}{B:X2}";
}

// Identifie une zone éclairée : zone HID de la carte mère ou canal du GPU.
internal readonly record struct ArgbZone(bool IsBoard, int Index)
{
    internal string Id => (IsBoard ? "board:" : "gpu:") + Index.ToString(CultureInfo.InvariantCulture);

    internal string DeviceLabel => IsBoard ? "Carte mère" : "GPU";

    internal string Label => IsBoard ? BoardLabel(Index) : GpuLabel(Index);

    internal string DisplayName => DeviceLabel + " · " + Label;

    internal static string BoardLabel(int type) => type switch
    {
        0 => "En-tête RGB 1",
        1 => "En-tête RGB 2",
        2 => "Cpu",
        3 => "Général",
        4 => "PCH",
        5 => "Capot E/S",
        6 => "PCB",
        7 => "Alimentation",
        _ => "Zone " + type.ToString(CultureInfo.InvariantCulture),
    };

    internal static string GpuLabel(int channel) => channel switch
    {
        AsrockGpuProtocol.ArgbHeaderChannel => "En-tête ARGB",
        AsrockGpuProtocol.TopSideChannel => "Top Side",
        AsrockGpuProtocol.FanChannel => "Ventilateur",
        _ => "Canal " + channel.ToString(CultureInfo.InvariantCulture),
    };

    // Zones proposées dans la fenêtre de réglages. Une zone absente du
    // matériel répond par une erreur explicite lors de l'application.
    internal static IEnumerable<ArgbZone> Catalog
    {
        get
        {
            for (int type = 0; type <= 7; type++)
                yield return new ArgbZone(true, type);
            yield return new ArgbZone(false, AsrockGpuProtocol.ArgbHeaderChannel);
            yield return new ArgbZone(false, AsrockGpuProtocol.TopSideChannel);
            yield return new ArgbZone(false, AsrockGpuProtocol.FanChannel);
        }
    }

    // Zones inutiles sur ce boîtier, masquées dans les listes de la fenêtre ARGB.
    private static readonly int[] HiddenBoardZones = { 0, 1, 5 };

    internal static bool IsHiddenFromUi(ArgbZone zone) =>
        zone.IsBoard && HiddenBoardZones.Contains(zone.Index);

    internal static IEnumerable<ArgbZone> UiCatalog => Catalog.Where(zone => !IsHiddenFromUi(zone));

    internal static bool TryParse(string? id, out ArgbZone zone)
    {
        zone = default;
        if (string.IsNullOrWhiteSpace(id))
            return false;
        string text = id.Trim();
        int colon = text.IndexOf(':');
        if (colon <= 0 || colon == text.Length - 1)
            return false;
        string kind = text[..colon];
        string number = text[(colon + 1)..];
        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int index) || index < 0)
            return false;
        if (kind.Equals("board", StringComparison.OrdinalIgnoreCase))
        {
            zone = new ArgbZone(true, index);
            return true;
        }
        if (kind.Equals("gpu", StringComparison.OrdinalIgnoreCase))
        {
            zone = new ArgbZone(false, index);
            return true;
        }
        return false;
    }
}

// Couleur mémorisée avant extinction (fichier local, survit aux redémarrages).
internal sealed class ArgbSnapshot
{
    public int? Color { get; set; }
}

// Trames HID du contrôleur ASRock Polychrome USB (65 octets, identifiant de rapport 0).
internal static class PolychromeProtocol
{
    internal const byte SetZone = 0x10;
    internal const byte ReadZoneConfig = 0x11;
    internal const byte ReadHeader = 0x14;
    internal const byte WriteHeaderCommand = 0x15;
    internal const byte ModeOff = 0x00;
    internal const byte ModeStatic = 0x01;
    internal const byte LedCountConfig = 0x02;
    internal const byte RgSwapConfig = 0x03;
    internal const byte Header1Config = 0x01;
    internal const byte ZoneUnavailable = 0x1E;

    internal static byte[] BuildZonePacket(int zone, byte mode, byte speed, RgbColor color, bool rgSwap)
    {
        var buffer = new byte[65];
        buffer[0x01] = SetZone;
        buffer[0x03] = (byte)zone;
        buffer[0x04] = mode;
        buffer[0x05] = rgSwap ? color.R : color.G;
        buffer[0x06] = rgSwap ? color.G : color.R;
        buffer[0x07] = color.B;
        buffer[0x08] = speed;
        buffer[0x09] = 0xFF;
        return buffer;
    }

    internal static byte[] BuildHeaderPacket(byte config, byte[] data)
    {
        var buffer = new byte[65];
        buffer[0x01] = WriteHeaderCommand;
        buffer[0x03] = config;
        Array.Copy(data, 0, buffer, 0x04, Math.Min(data.Length, 60));
        return buffer;
    }

    internal static byte[] BuildReadHeaderPacket(byte config)
    {
        var buffer = new byte[65];
        buffer[0x01] = ReadHeader;
        buffer[0x03] = config;
        return buffer;
    }

    internal static byte[] BuildReadZoneConfigPacket(int zone)
    {
        var buffer = new byte[65];
        buffer[0x01] = ReadZoneConfig;
        buffer[0x03] = (byte)zone;
        return buffer;
    }

    internal static RgbColor DecodeZoneColor(byte[] payload, bool rgSwap)
    {
        byte r = payload[0x05];
        byte g = payload[0x06];
        byte b = payload[0x07];
        return rgSwap ? new RgbColor(r, g, b) : new RgbColor(g, r, b);
    }
}

// Contrôleur RGB de la carte mère ASRock (VID 26CE, PID 01A2) piloté en HID brut.
internal sealed class PolychromeUsbController : IDisposable
{
    internal const ushort VendorId = 0x26CE;
    internal const ushort ProductId = 0x01A2;
    internal const string DisplayName = "ASRock B660 Steel Legend";
    private const uint DigitPresent = 0x02;
    private const uint DigitDeviceInterface = 0x10;
    private const int ReportLength = 65;
    private static readonly Guid HidInterfaceGuid = new("4d1e55b2-f16f-11cf-88cb-001111000030");

    private static readonly string[] ZoneNames =
    {
        "RGB LED 1 Header", "RGB LED 2 Header", "Addressable Header 1", "Addressable Header 2",
        "PCH", "IO Cover", "PCB", "Addressable Header 3/Audio",
    };

    private IntPtr _handle;
    private readonly object _handleGate = new();
    private readonly byte[] _writeBuffer = new byte[ReportLength];
    private readonly byte[] _readBuffer = new byte[ReportLength];

    internal sealed class Zone
    {
        public int Type { get; init; }
        public string Name { get; init; } = "";
        public int LedCount { get; init; }
        public bool RgSwap { get; init; }
    }

    internal List<Zone> Zones { get; } = new();
    internal byte RgSwapMask { get; private set; }

    private PolychromeUsbController(IntPtr handle) => _handle = handle;

    internal static PolychromeUsbController Open()
    {
        IntPtr handle = FindDevice();
        if (handle == IntPtr.Zero)
            throw new ArgbException("Carte mère ASRock Polychrome USB introuvable (HID 26CE:01A2).");
        var controller = new PolychromeUsbController(handle);
        try
        {
            controller.Initialize();
            return controller;
        }
        catch
        {
            controller.Dispose();
            throw;
        }
    }

    // Construit la liste des zones disponibles et le masque RGSwap à écrire.
    // Les trames lues placent les données à partir de l'index 0x04 ; les zones
    // PCH (4) et PCB (6) gardent leur permutation rouge/vert historique.
    internal static (List<Zone> Zones, byte RgSwapMask) ParseZones(
        byte[] countsPayload, byte swapTable, byte availableTable)
    {
        var zones = new List<Zone>();
        byte mask = 0;
        for (int zone = 0; zone < ZoneNames.Length; zone++)
        {
            byte count = countsPayload[0x04 + zone];
            if (count == PolychromeProtocol.ZoneUnavailable || ((availableTable >> zone) & 1) == 0)
                continue;

            bool rgSwap = ((swapTable >> zone) & 1) != 0 || zone == 4 || zone == 6;
            zones.Add(new Zone
            {
                Type = zone,
                Name = ZoneNames[zone],
                LedCount = count,
                RgSwap = rgSwap,
            });
            if (rgSwap)
                mask |= (byte)(1 << zone);
        }
        return (zones, mask);
    }

    private static IntPtr FindDevice()
    {
        Guid guid = HidInterfaceGuid;
        IntPtr set = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero,
            DigitPresent | DigitDeviceInterface);
        if (set == IntPtr.Zero || set == new IntPtr(-1))
            return IntPtr.Zero;
        try
        {
            for (uint index = 0; ; index++)
            {
                var data = new SpDeviceInterfaceData
                {
                    cbSize = (uint)Marshal.SizeOf<SpDeviceInterfaceData>(),
                };
                if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, index, ref data))
                    break;

                SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out uint required, IntPtr.Zero);
                if (required == 0)
                    continue;

                IntPtr detail = Marshal.AllocHGlobal((int)required);
                try
                {
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetail(set, ref data, detail, required, out _, IntPtr.Zero))
                        continue;
                    string path = Marshal.PtrToStringUni(IntPtr.Add(detail, 4)) ?? "";
                    IntPtr handle = CreateFileW(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (handle == IntPtr.Zero || handle == new IntPtr(-1))
                        continue;

                    var attributes = new HiddAttributes
                    {
                        Size = (uint)Marshal.SizeOf<HiddAttributes>(),
                    };
                    if (HidDGetAttributes(handle, ref attributes)
                        && attributes.VendorID == VendorId && attributes.ProductID == ProductId)
                    {
                        return handle;
                    }
                    CloseHandle(handle);
                }
                finally
                {
                    Marshal.FreeHGlobal(detail);
                }
            }
            return IntPtr.Zero;
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
    }

    private void Initialize()
    {
        byte[] counts = Transact(PolychromeProtocol.BuildReadHeaderPacket(PolychromeProtocol.LedCountConfig));
        byte[] swap = Transact(PolychromeProtocol.BuildReadHeaderPacket(PolychromeProtocol.RgSwapConfig));
        byte[] available = Transact(PolychromeProtocol.BuildReadHeaderPacket(PolychromeProtocol.Header1Config));

        var (zones, mask) = ParseZones(counts, swap[0x04], available[0x04]);
        if (zones.Count == 0)
            throw new ArgbException("Aucune zone ARGB détectée sur la carte mère ASRock.");
        Zones.AddRange(zones);
        RgSwapMask = mask;
        WriteRgSwap();
    }

    // Applique une couleur générale puis les éventuelles couleurs propres aux
    // zones. Une zone sans couleur propre reçoit la couleur générale.
    internal void SetColors(RgbColor? defaultColor, IReadOnlyDictionary<int, RgbColor>? zoneColors = null)
    {
        WriteRgSwap();
        foreach (Zone zone in Zones)
        {
            if (zone.LedCount <= 0)
                continue;
            RgbColor? color = defaultColor;
            if (zoneColors is not null && zoneColors.TryGetValue(zone.Type, out RgbColor? own))
                color = own;
            if (color is null)
                continue;
            Transact(PolychromeProtocol.BuildZonePacket(zone.Type, PolychromeProtocol.ModeStatic,
                0, color, zone.RgSwap));
        }
    }

    internal void SetSolidColor(RgbColor color) => SetColors(color);

    // Ne modifie qu'une seule zone : les autres gardent leur couleur.
    internal void SetZoneColor(int zoneType, RgbColor color)
    {
        Zone? zone = Zones.FirstOrDefault(z => z.Type == zoneType && z.LedCount > 0);
        if (zone is null)
            throw new ArgbException("Zone ARGB introuvable sur la carte mère : "
                + ArgbZone.BoardLabel(zoneType) + ".");
        WriteRgSwap();
        Transact(PolychromeProtocol.BuildZonePacket(zone.Type, PolychromeProtocol.ModeStatic,
            0, color, zone.RgSwap));
    }

    internal void TurnOff()
    {
        WriteRgSwap();
        foreach (Zone zone in Zones)
        {
            if (zone.LedCount <= 0)
                continue;
            Transact(PolychromeProtocol.BuildZonePacket(zone.Type, PolychromeProtocol.ModeOff,
                0, RgbColor.Black, zone.RgSwap));
        }
    }

    internal RgbColor? TryReadCurrentColor()
    {
        Zone? zone = Zones.FirstOrDefault(z => z.LedCount > 0);
        if (zone is null)
            return null;
        byte[] payload = Transact(PolychromeProtocol.BuildReadZoneConfigPacket(zone.Type));
        return PolychromeProtocol.DecodeZoneColor(payload, zone.RgSwap);
    }

    private void WriteRgSwap() =>
        Transact(PolychromeProtocol.BuildHeaderPacket(PolychromeProtocol.RgSwapConfig, new[] { RgSwapMask }));

    private byte[] Transact(byte[] request)
    {
        if (request.Length != ReportLength)
            throw new ArgumentException("Trame HID de longueur invalide.", nameof(request));
        Array.Copy(request, _writeBuffer, ReportLength);
        IntPtr handle = _handle;

        if (!WriteFile(handle, _writeBuffer, ReportLength, out uint written, IntPtr.Zero) || written != ReportLength)
            throw new ArgbException("Écriture HID vers la carte mère refusée (code "
                + Marshal.GetLastWin32Error() + ").");
        if (!ReadFile(handle, _readBuffer, ReportLength, out uint read, IntPtr.Zero) || read < ReportLength)
            throw new ArgbException("Réponse HID de la carte mère absente (code "
                + Marshal.GetLastWin32Error() + ").");

        // Le premier octet est l'identifiant de rapport (0) ; le contrôleur répond sur 64 octets utiles.
        if (_readBuffer[0] != 0)
            throw new ArgbException("Réponse HID de la carte mère invalide.");
        var payload = new byte[64];
        Array.Copy(_readBuffer, 1, payload, 0, 64);
        return payload;
    }

    public void Dispose()
    {
        lock (_handleGate)
        {
            if (_handle == IntPtr.Zero)
                return;
            CancelIoEx(_handle, IntPtr.Zero);
            CloseHandle(_handle);
            _handle = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDeviceInterfaceData
    {
        public uint cbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HiddAttributes
    {
        public uint Size;
        public ushort VendorID;
        public ushort ProductID;
        public ushort VersionNumber;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator,
        IntPtr hwndParent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData,
        ref Guid interfaceClassGuid, uint memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet,
        ref SpDeviceInterfaceData deviceInterfaceData, IntPtr deviceInterfaceDetailData,
        uint detailDataSize, out uint requiredSize, IntPtr deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("hid.dll", EntryPoint = "HidD_GetAttributes", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool HidDGetAttributes(IntPtr hidDeviceObject, ref HiddAttributes attributes);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateFileW(string fileName, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WriteFile(IntPtr hFile, byte[] buffer, uint bytesToWrite,
        out uint bytesWritten, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadFile(IntPtr hFile, byte[] buffer, uint bytesToRead,
        out uint bytesRead, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CancelIoEx(IntPtr hFile, IntPtr lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);
}

// Trames I2C du contrôleur RGB des GPU ASRock (adresse 0x36, blocs de 12 octets).
internal static class AsrockGpuProtocol
{
    internal const byte Address = 0x36;
    internal const byte ModeOff = 0x00;
    internal const byte ModeStatic = 0x01;
    internal const byte ModeDirect = 0x11;
    internal const byte SpeedDefault = 0x80;
    internal const byte BrightnessDefault = 0xFF;
    internal const byte ArgbHeaderChannel = 3;
    internal const byte TopSideChannel = 6;
    internal const byte FanChannel = 7;

    internal static byte[] BuildWriteBlock(byte command, byte subcommand, byte[]? data)
    {
        var packet = new byte[12];
        packet[0] = command;
        packet[1] = 0x00;
        packet[2] = subcommand;
        if (data is not null)
            Array.Copy(data, 0, packet, 3, Math.Min(data.Length, 9));
        return packet;
    }

    internal static byte[] BuildChannelModeData(byte mode, byte speed, byte brightness, RgbColor color) =>
        new[] { mode, color.R, color.G, color.B, speed, brightness, (byte)0x00, (byte)0x1A };

    internal static string ChannelName(int channel) => channel switch
    {
        ArgbHeaderChannel => "ARGB Header",
        TopSideChannel => "Top Side",
        FanChannel => "Fan",
        _ => "Channel " + channel,
    };
}

// Bus I2C du GPU fourni par la bibliothèque ADL du pilote AMD (atiadlxx.dll).
internal sealed class AdlI2CBus : IDisposable
{
    private const string AdlLibrary = "atiadlxx.dll";
    private const int AdlOk = 0;
    private const int I2cActionRead = 0x01;
    private const int I2cActionWrite = 0x02;
    private const uint VendorAmd = 0x1002;
    private const uint DeviceNavi44 = 0x7590;
    private const uint SubsystemVendorAsrock = 0x1849;
    private const uint SubsystemDeviceRx9060Xt = 0x5407;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate IntPtr AdlAllocCallback(int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct AdlI2C
    {
        public int iSize;
        public int iLine;
        public int iAddress;
        public int iOffset;
        public int iAction;
        public int iSpeed;
        public int iDataSize;
        public IntPtr pcData;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct AdapterInfoX2
    {
        public int iSize;
        public int iAdapterIndex;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public byte[] strUDID;
        public int iBusNumber;
        public int iDeviceNumber;
        public int iFunctionNumber;
        public int iVendorID;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public byte[] strAdapterName;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public byte[] strDisplayName;
        public int iPresent;
        public int iExist;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public byte[] strDriverPath;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public byte[] strDriverPathExt;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
        public byte[] strPNPString;
        public int iOSDisplayIndex;
        public int iInfoMask;
        public int iInfoValue;
    }

    private IntPtr _context;
    private readonly AdlAllocCallback _allocCallback;
    private int _adapterIndex = -1;

    private AdlI2CBus() => _allocCallback = Allocate;

    internal static AdlI2CBus Open()
    {
        var bus = new AdlI2CBus();
        try
        {
            int result = Adl2MainControlCreate(bus._allocCallback, 1, out IntPtr context);
            bus._context = context;
            if (result != AdlOk || context == IntPtr.Zero)
                throw new ArgbException("Initialisation d'ADL impossible (code " + result + ").");
            bus.FindAdapter();
            return bus;
        }
        catch (Exception ex)
        {
            Program.RunCleanup(bus.Dispose, "ARGB (GPU, initialisation)");
            if (ex is DllNotFoundException)
                throw new ArgbException("Bibliothèque ADL d'AMD introuvable (atiadlxx.dll).", ex);
            if (ex is BadImageFormatException)
                throw new ArgbException("Bibliothèque ADL d'AMD incompatible.", ex);
            if (ex is EntryPointNotFoundException)
                throw new ArgbException("Fonction ADL introuvable dans atiadlxx.dll.", ex);
            throw;
        }
    }

    private static IntPtr Allocate(int size) => Marshal.AllocHGlobal(size);

    private void FindAdapter()
    {
        int result = Adl2AdapterInfoX4Get(_context, -1, out int count, out IntPtr info);
        if (result != AdlOk || info == IntPtr.Zero || count <= 0)
            throw new ArgbException("ADL ne retourne aucun adaptateur graphique (code " + result + ").");

        int size = Marshal.SizeOf<AdapterInfoX2>();
        string expectedVendor = "VEN_" + VendorAmd.ToString("X4", CultureInfo.InvariantCulture);
        string expectedDevice = "DEV_" + DeviceNavi44.ToString("X4", CultureInfo.InvariantCulture);
        string expectedSubsystem = string.Format(CultureInfo.InvariantCulture, "SUBSYS_{0:X4}{1:X4}",
            SubsystemDeviceRx9060Xt, SubsystemVendorAsrock);
        for (int i = 0; i < count; i++)
        {
            AdapterInfoX2 adapter = Marshal.PtrToStructure<AdapterInfoX2>(IntPtr.Add(info, i * size));
            string pnp = Encoding.ASCII.GetString(adapter.strPNPString).TrimEnd('\0');
            if (pnp.Contains(expectedVendor, StringComparison.OrdinalIgnoreCase)
                && pnp.Contains(expectedDevice, StringComparison.OrdinalIgnoreCase)
                && pnp.Contains(expectedSubsystem, StringComparison.OrdinalIgnoreCase))
            {
                _adapterIndex = adapter.iAdapterIndex;
                return;
            }
        }

        throw new ArgbException("GPU ASRock Radeon RX 9060 XT introuvable via ADL.");
    }

    internal void WriteBlock(byte[] data)
    {
        if (_adapterIndex < 0 || _context == IntPtr.Zero)
            throw new ArgbException("Bus I2C du GPU non initialisé.");
        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            var request = new AdlI2C
            {
                iSize = Marshal.SizeOf<AdlI2C>(),
                iLine = 1,
                iAddress = AsrockGpuProtocol.Address << 1,
                iOffset = 0,
                iAction = I2cActionWrite,
                iSpeed = 100,
                iDataSize = data.Length,
                pcData = handle.AddrOfPinnedObject(),
            };
            int result = Adl2DisplayWriteAndReadI2C(_context, _adapterIndex, ref request);
            if (result != AdlOk)
                throw new ArgbException("Écriture I2C vers le GPU refusée par ADL (code " + result + ").");
        }
        finally
        {
            handle.Free();
        }
    }

    internal void ReadBlock(byte[] buffer)
    {
        if (_adapterIndex < 0 || _context == IntPtr.Zero)
            throw new ArgbException("Bus I2C du GPU non initialisé.");
        var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            var request = new AdlI2C
            {
                iSize = Marshal.SizeOf<AdlI2C>(),
                iLine = 1,
                iAddress = AsrockGpuProtocol.Address << 1,
                iOffset = 0,
                iAction = I2cActionRead,
                iSpeed = 100,
                iDataSize = buffer.Length,
                pcData = handle.AddrOfPinnedObject(),
            };
            int result = Adl2DisplayWriteAndReadI2C(_context, _adapterIndex, ref request);
            if (result != AdlOk)
                throw new ArgbException("Lecture I2C du GPU refusée par ADL (code " + result + ").");
        }
        finally
        {
            handle.Free();
        }
    }

    public void Dispose()
    {
        if (_context == IntPtr.Zero)
            return;
        int result = Adl2MainControlDestroy(_context);
        _context = IntPtr.Zero;
        if (result != AdlOk)
        {
            Program.WriteLog("ARGB (GPU) : fermeture du contexte ADL échouée (code "
                + result.ToString(CultureInfo.InvariantCulture) + ").");
        }
    }

    [DllImport(AdlLibrary, EntryPoint = "ADL2_Main_Control_Create", CallingConvention = CallingConvention.StdCall)]
    private static extern int Adl2MainControlCreate(AdlAllocCallback callback, int enumConnectedAdapters,
        out IntPtr context);

    [DllImport(AdlLibrary, EntryPoint = "ADL2_Main_Control_Destroy", CallingConvention = CallingConvention.StdCall)]
    private static extern int Adl2MainControlDestroy(IntPtr context);

    [DllImport(AdlLibrary, EntryPoint = "ADL2_Adapter_AdapterInfoX4_Get", CallingConvention = CallingConvention.StdCall)]
    private static extern int Adl2AdapterInfoX4Get(IntPtr context, int adapterIndex,
        out int numAdapters, out IntPtr info);

    [DllImport(AdlLibrary, EntryPoint = "ADL2_Display_WriteAndReadI2C", CallingConvention = CallingConvention.StdCall)]
    private static extern int Adl2DisplayWriteAndReadI2C(IntPtr context, int adapterIndex,
        ref AdlI2C request);
}

// Contrôleur RGB du GPU ASRock (canaux ARGB Header, Top Side et Fan).
internal sealed class AsrockGpuController : IDisposable
{
    internal const string DisplayName = "ASRock Radeon RX 9060 XT";
    private readonly AdlI2CBus _bus;
    private bool _disposed;

    internal List<(int Channel, int LedCount)> Channels { get; } = new();

    private AsrockGpuController(AdlI2CBus bus) => _bus = bus;

    internal static AsrockGpuController Open()
    {
        var gpu = new AsrockGpuController(AdlI2CBus.Open());
        try
        {
            gpu.DetectChannels();
            return gpu;
        }
        catch
        {
            gpu.Dispose();
            throw;
        }
    }

    private void DetectChannels()
    {
        _bus.WriteBlock(AsrockGpuProtocol.BuildWriteBlock(0x14, 0x01, null));
        Thread.Sleep(20);
        byte[] channelsReply = ReadBlock();
        ushort channelBits = (ushort)(channelsReply[4] | (channelsReply[5] << 8));

        _bus.WriteBlock(AsrockGpuProtocol.BuildWriteBlock(0x14, 0x02, null));
        Thread.Sleep(20);
        byte[] countsReply = ReadBlock();
        for (int channel = 0; channel < 16; channel++)
        {
            if ((channelBits & (1 << channel)) == 0)
                continue;
            Channels.Add((channel, countsReply[4 + channel]));
        }

        if (Channels.Count == 0)
            throw new ArgbException("Aucun canal RGB actif détecté sur le GPU ASRock.");
    }

    private byte[] ReadBlock()
    {
        var buffer = new byte[32];
        _bus.ReadBlock(buffer);
        return buffer;
    }

    internal bool HasChannel(int channel) => Channels.Any(c => c.Channel == channel);

    // Le mode Direct applique la couleur à tous les canaux en une seule trame.
    internal void ApplyColor(RgbColor color) =>
        SetChannelMode(Channels[0].Channel, AsrockGpuProtocol.ModeDirect,
            AsrockGpuProtocol.SpeedDefault, AsrockGpuProtocol.BrightnessDefault, color);

    // Coupe chaque canal actif sans toucher aux autres réglages du GPU.
    internal void TurnOff()
    {
        foreach ((int channel, _) in Channels)
        {
            SetChannelMode(channel, AsrockGpuProtocol.ModeOff,
                AsrockGpuProtocol.SpeedDefault, AsrockGpuProtocol.BrightnessDefault, RgbColor.Black);
        }
    }

    // Le mode Static ne modifie qu'un canal : les autres zones du GPU restent intactes.
    internal void SetChannelColor(int channel, RgbColor color)
    {
        if (!HasChannel(channel))
            throw new ArgbException("Canal ARGB introuvable sur le GPU ASRock : "
                + ArgbZone.GpuLabel(channel) + ".");
        SetChannelMode(channel, AsrockGpuProtocol.ModeStatic,
            AsrockGpuProtocol.SpeedDefault, AsrockGpuProtocol.BrightnessDefault, color);
    }

    // Couleur générale en mode Direct (une seule trame pour tous les canaux),
    // puis couleurs propres aux canaux en mode Static.
    internal void ApplyColors(RgbColor? defaultColor, IReadOnlyDictionary<int, RgbColor>? zoneColors = null)
    {
        if (defaultColor is not null)
            ApplyColor(defaultColor);
        if (zoneColors is null)
            return;
        foreach ((int channel, int leds) in Channels)
        {
            if (leds <= 0 || !zoneColors.TryGetValue(channel, out RgbColor? color))
                continue;
            SetChannelColor(channel, color);
        }
    }

    private void SetChannelMode(int channel, byte mode, byte speed, byte brightness, RgbColor color)
    {
        byte[] data = AsrockGpuProtocol.BuildChannelModeData(mode, speed, brightness, color);
        _bus.WriteBlock(AsrockGpuProtocol.BuildWriteBlock(0x10, (byte)channel, data));
        // Laisse le microcontrôleur traiter la trame avant la suivante.
        Thread.Sleep(mode == AsrockGpuProtocol.ModeDirect ? 20 : 5);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _bus.Dispose();
    }
}

internal enum DiskLightColorSlot
{
    Read,
    Write,
    Both,
}

// Coupe, rétablit ou colore l'éclairage ARGB de la carte mère et du GPU.
internal static class ArgbLighting
{
    private const string BoardName = PolychromeUsbController.DisplayName;
    private const string GpuName = AsrockGpuController.DisplayName;

    // Sérialise les écritures entre les réglages manuels et le voyant disque.
    internal static readonly object Sync = new();

    internal static string SnapshotPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EcranLCD", "argb-snapshot.json");

    internal static int ToPacked(RgbColor color) => (color.R << 16) | (color.G << 8) | color.B;

    internal static RgbColor FromPacked(int value) =>
        new((byte)((value >> 16) & 0xFF), (byte)((value >> 8) & 0xFF), (byte)(value & 0xFF));

    // Zone du voyant d'activité disque (canal Top Side du GPU par défaut).
    internal const string DiskLightZoneId = "gpu:6";
    internal const int DefaultDiskReadPacked = 0xFFFF00;
    internal const int DefaultDiskWritePacked = 0xFF0000;
    internal const int DefaultDiskBothPacked = 0x8000FF;

    // Zone retenue pour le voyant disque : identifiant connu, sinon Top Side du GPU.
    internal static string NormalizeDiskLightZone(string? id) =>
        ArgbZone.TryParse(id, out ArgbZone zone) && ArgbZone.Catalog.Contains(zone)
            ? zone.Id
            : DiskLightZoneId;

    // Analyse la valeur ArgbZones du registre : « board:2=FF0000;gpu:6=00FF00 ».
    // Les entrées mal formées ou les zones inconnues sont ignorées.
    internal static Dictionary<string, int> ParseZoneColors(string? text)
    {
        var colors = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text))
            return colors;
        foreach (string part in text.Split(';',
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int equal = part.IndexOf('=');
            if (equal <= 0 || equal == part.Length - 1)
                continue;
            string id = part[..equal].Trim();
            string hex = part[(equal + 1)..].Trim();
            if (!ArgbZone.TryParse(id, out ArgbZone zone))
                continue;
            if (hex.Length != 6
                || !int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int packed))
                continue;
            colors[zone.Id] = packed & 0xFFFFFF;
        }
        return colors;
    }

    // Sérialise les couleurs de zones dans un ordre stable pour le registre.
    internal static string FormatZoneColors(IEnumerable<KeyValuePair<string, int>> colors)
    {
        var normalized = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach ((string key, int value) in colors)
        {
            if (ArgbZone.TryParse(key, out ArgbZone zone))
                normalized[zone.Id] = value & 0xFFFFFF;
        }
        return string.Join(";", normalized.Select(pair =>
            pair.Key + "=" + pair.Value.ToString("X6", CultureInfo.InvariantCulture)));
    }

    // Couleur effective d'une zone : couleur propre si elle existe, sinon
    // couleur générale (null si aucune couleur n'est définie).
    internal static int? EffectivePacked(int? defaultPacked,
        IReadOnlyDictionary<string, int> zoneColors, string zoneId)
    {
        if (ArgbZone.TryParse(zoneId, out ArgbZone zone)
            && zoneColors.TryGetValue(zone.Id, out int packed))
            return packed & 0xFFFFFF;
        return defaultPacked;
    }

    // Couleur de repos du voyant disque : couleur propre à la zone si définie,
    // sinon couleur générale.
    internal static int? DiskLightIdlePacked(string zoneId) =>
        EffectivePacked(Program.LoadArgbColor(), Program.LoadArgbZoneColors(), zoneId);

    internal static bool HasSavedColors() =>
        Program.LoadArgbColor() is not null || Program.LoadArgbZoneColors().Count > 0;

    private static int? LoadSnapshotColor()
    {
        if (!File.Exists(SnapshotPath))
            return null;
        try
        {
            ArgbSnapshot? snapshot = JsonSerializer.Deserialize<ArgbSnapshot>(File.ReadAllText(SnapshotPath));
            return snapshot?.Color;
        }
        catch (Exception ex) when (ex is JsonException or IOException or NotSupportedException)
        {
            return null;
        }
    }

    private static void SaveSnapshotColor(int color)
    {
        try
        {
            string? folder = Path.GetDirectoryName(SnapshotPath);
            if (folder is not null)
                Directory.CreateDirectory(folder);
            File.WriteAllText(SnapshotPath, JsonSerializer.Serialize(new ArgbSnapshot { Color = color }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("ARGB (instantané) : " + ex.Message);
        }
    }

    // Supprime l'état mémorisé (la couleur actuelle le remplace).
    public static void DiscardSnapshot()
    {
        try
        {
            File.Delete(SnapshotPath);
        }
        catch
        {
            // sans importance
        }
    }

    private static int? TryReadBoardColor()
    {
        try
        {
            using var board = PolychromeUsbController.Open();
            RgbColor? color = board.TryReadCurrentColor();
            return color is null ? null : ToPacked(color);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static int SnapshotColor()
    {
        int? saved = Program.LoadArgbColor();
        if (saved is not null)
            return saved.Value;
        int? current = TryReadBoardColor();
        return current ?? 0xFFFFFF;
    }

    // Une opération n'est validée que si tous les appareils ciblés ont répondu.
    // Un succès partiel est une erreur : l'appelant ne doit pas enregistrer le
    // nouvel état comme si les deux appareils l'avaient appliqué.
    internal static string BuildArgbResult(int controlled, IReadOnlyList<string> names,
        IReadOnlyList<string> errors, string failureAction)
    {
        if (controlled == 0)
        {
            string detail = errors.Count > 0 ? " (" + string.Join(" ; ", errors) + ")" : "";
            throw new ArgbException("Aucun appareil ARGB n'a pu être " + failureAction + detail + ".");
        }
        if (errors.Count > 0)
        {
            throw new ArgbException("Opération ARGB incomplète (" + controlled
                + "/2 appareils) : " + string.Join(" ; ", errors) + ".");
        }

        string suffix = names.Count > 0 ? " (" + string.Join(", ", names) + ")" : "";
        return controlled + " appareil(s) sur 2" + suffix;
    }

    // Applique une couleur unie à la carte mère et au GPU.
    private static string ApplyColorCore(RgbColor color)
    {
        int controlled = 0;
        var names = new List<string>();
        var errors = new List<string>();

        try
        {
            using var board = PolychromeUsbController.Open();
            board.SetSolidColor(color);
            controlled++;
            names.Add(BoardName);
            Program.WriteLog("ARGB : " + BoardName + " · mode Static · " + board.Zones.Count + " zone(s) · appliqué");
        }
        catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
        {
            errors.Add("carte mère : " + ex.Message);
            Program.WriteLog("ARGB : " + BoardName + " · échec · " + ex.Message);
        }

        try
        {
            using var gpu = AsrockGpuController.Open();
            gpu.ApplyColor(color);
            controlled++;
            names.Add(GpuName);
            Program.WriteLog("ARGB : " + GpuName + " · mode Direct · " + gpu.Channels.Count + " canal(aux) · appliqué");
        }
        catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
        {
            errors.Add("GPU : " + ex.Message);
            Program.WriteLog("ARGB : " + GpuName + " · échec · " + ex.Message);
        }

        return BuildArgbResult(controlled, names, errors, "piloté");
    }

    // Applique une couleur à une seule zone (carte mère ou canal GPU).
    private static string ApplyZoneColorCore(ArgbZone zone, RgbColor color)
    {
        if (zone.IsBoard)
        {
            try
            {
                using var board = PolychromeUsbController.Open();
                board.SetZoneColor(zone.Index, color);
                Program.WriteLog("ARGB : " + BoardName + " · zone " + zone.Label + " · appliqué");
                return "1 zone (" + zone.DisplayName + ")";
            }
            catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
            {
                Program.WriteLog("ARGB : " + BoardName + " · zone " + zone.Label + " · échec · " + ex.Message);
                throw new ArgbException("Carte mère : " + ex.Message, ex);
            }
        }

        try
        {
            using var gpu = AsrockGpuController.Open();
            gpu.SetChannelColor(zone.Index, color);
            Program.WriteLog("ARGB : " + GpuName + " · canal " + zone.Label + " · appliqué");
            return "1 zone (" + zone.DisplayName + ")";
        }
        catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("ARGB : " + GpuName + " · canal " + zone.Label + " · échec · " + ex.Message);
            throw new ArgbException("GPU : " + ex.Message, ex);
        }
    }

    // Applique la couleur générale mémorisée et les couleurs propres aux zones.
    private static string ApplySavedCore(RgbColor? defaultColor, IReadOnlyDictionary<string, int> savedZones)
    {
        var boardColors = new Dictionary<int, RgbColor>();
        var gpuColors = new Dictionary<int, RgbColor>();
        foreach ((string id, int packed) in savedZones)
        {
            if (!ArgbZone.TryParse(id, out ArgbZone zone))
                continue;
            if (zone.IsBoard)
                boardColors[zone.Index] = FromPacked(packed);
            else
                gpuColors[zone.Index] = FromPacked(packed);
        }

        int controlled = 0;
        var names = new List<string>();
        var errors = new List<string>();

        if (defaultColor is not null || boardColors.Count > 0)
        {
            try
            {
                using var board = PolychromeUsbController.Open();
                board.SetColors(defaultColor, boardColors);
                controlled++;
                names.Add(BoardName);
                Program.WriteLog("ARGB : " + BoardName + " · mode Static · "
                    + boardColors.Count + " zone(s) personnalisée(s) · appliqué");
            }
            catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
            {
                errors.Add("carte mère : " + ex.Message);
                Program.WriteLog("ARGB : " + BoardName + " · échec · " + ex.Message);
            }
        }

        if (defaultColor is not null || gpuColors.Count > 0)
        {
            try
            {
                using var gpu = AsrockGpuController.Open();
                gpu.ApplyColors(defaultColor, gpuColors);
                controlled++;
                names.Add(GpuName);
                Program.WriteLog("ARGB : " + GpuName + " · " + gpuColors.Count
                    + " canal(aux) personnalisé(s) · appliqué");
            }
            catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
            {
                errors.Add("GPU : " + ex.Message);
                Program.WriteLog("ARGB : " + GpuName + " · échec · " + ex.Message);
            }
        }

        return BuildArgbResult(controlled, names, errors, "piloté");
    }

    public static string TurnOff()
    {
        lock (Sync)
        {
            if (LoadSnapshotColor() is null)
                SaveSnapshotColor(SnapshotColor());

            int controlled = 0;
            var names = new List<string>();
            var errors = new List<string>();

            try
            {
                using var board = PolychromeUsbController.Open();
                board.TurnOff();
                controlled++;
                names.Add(BoardName);
                Program.WriteLog("ARGB : " + BoardName + " · mode Off · appliqué");
            }
            catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
            {
                errors.Add("carte mère : " + ex.Message);
                Program.WriteLog("ARGB : " + BoardName + " · extinction échouée · " + ex.Message);
            }

            try
            {
                using var gpu = AsrockGpuController.Open();
                gpu.TurnOff();
                controlled++;
                names.Add(GpuName);
                Program.WriteLog("ARGB : " + GpuName + " · mode Off · appliqué");
            }
            catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
            {
                errors.Add("GPU : " + ex.Message);
                Program.WriteLog("ARGB : " + GpuName + " · extinction échouée · " + ex.Message);
            }

            return BuildArgbResult(controlled, names, errors, "éteint");
        }
    }

    public static string SetColor(Color color)
    {
        lock (Sync)
        {
            string result = ApplyColorCore(new RgbColor(color.R, color.G, color.B));
            DiscardSnapshot();
            return result;
        }
    }

    // Applique une couleur à une seule zone, sans toucher aux autres.
    public static string SetZoneColor(string zoneId, Color color)
    {
        if (!ArgbZone.TryParse(zoneId, out ArgbZone zone))
            throw new ArgbException("Zone ARGB invalide : " + zoneId + ".");
        lock (Sync)
        {
            string result = ApplyZoneColorCore(zone, new RgbColor(color.R, color.G, color.B));
            DiscardSnapshot();
            return result;
        }
    }

    // Ouvre chaque contrôleur une seule fois. Ne mémorise que les écritures confirmées,
    // pour conserver les anciennes couleurs des zones absentes ou en échec.
    internal static Dictionary<string, int> ApplyImagePalette(IReadOnlyDictionary<string, int> palette)
    {
        var applied = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        lock (Sync)
        {
            TryApply("Carte mère", () =>
            {
                using var board = PolychromeUsbController.Open();
                ApplyZones(isBoard: true, board.SetZoneColor);
            });
            TryApply("GPU", () =>
            {
                using var gpu = AsrockGpuController.Open();
                ApplyZones(isBoard: false, gpu.SetChannelColor);
            });

            if (applied.Count == 0)
                throw new ArgbException("Aucune zone n’a accepté la palette. " + string.Join(" ; ", errors));

            DiscardSnapshot();
            Program.WriteLog($"ARGB : palette d’image · {applied.Count}/{palette.Count} zones appliquées");
        }
        return applied;

        void ApplyZones(bool isBoard, Action<int, RgbColor> apply)
        {
            foreach (ArgbZone zone in ArgbZone.UiCatalog.Where(zone => zone.IsBoard == isBoard))
            {
                if (!palette.TryGetValue(zone.Id, out int color))
                    continue;
                TryApply(zone.DisplayName, () =>
                {
                    apply(zone.Index, FromPacked(color));
                    applied.Add(zone.Id, color);
                });
            }
        }

        void TryApply(string target, Action apply)
        {
            try
            {
                apply();
            }
            catch (Exception ex) when (ex is ArgbException or IOException or UnauthorizedAccessException)
            {
                string error = target + " : " + ex.Message;
                errors.Add(error);
                Program.WriteLog("ARGB : palette d’image · " + error);
            }
        }
    }

    // Rétablit la couleur générale et les couleurs propres aux zones.
    public static string ApplySaved()
    {
        lock (Sync)
        {
            int? defaultPacked = Program.LoadArgbColor();
            IReadOnlyDictionary<string, int> zones = Program.LoadArgbZoneColors();
            if (defaultPacked is null && zones.Count == 0)
                throw new ArgbException("Aucune couleur ARGB mémorisée : choisissez une couleur.");
            string result = ApplySavedCore(defaultPacked is int packed ? FromPacked(packed) : null, zones);
            DiscardSnapshot();
            return result;
        }
    }

    public static void TurnOn()
    {
        lock (Sync)
        {
            int packed = LoadSnapshotColor()
                ?? throw new ArgbException("Aucun état d'éclairage mémorisé : choisissez une couleur.");
            ApplyColorCore(FromPacked(packed));
            DiscardSnapshot();
            Program.SaveArgbOff(false);
        }
    }

    // Couleur du voyant : teinte choisie au repos et couleurs configurables en
    // lecture, en écriture et lorsque les deux activités sont présentes.
    internal static RgbColor DiskLightColor(bool reading, bool writing, int idlePacked,
        int readPacked = DefaultDiskReadPacked,
        int writePacked = DefaultDiskWritePacked,
        int bothPacked = DefaultDiskBothPacked)
    {
        if (reading && writing)
            return FromPacked(bothPacked);
        if (reading)
            return FromPacked(readPacked);
        if (writing)
            return FromPacked(writePacked);
        return FromPacked(idlePacked);
    }

    // Voyant d'activité sur la zone choisie (Top Side du GPU par défaut). Seule
    // cette zone est écrite en mode Static ; les autres conservent leur couleur.
    internal sealed class DiskLight : IDisposable
    {
        private readonly DiskActivityMeter _meter = new();
        private readonly CancellationTokenSource _cancel = new();
        private readonly Thread _thread;
        private readonly ArgbZone _zone;
        private static readonly TimeSpan StopGracePeriod = TimeSpan.FromMilliseconds(500);
        private RgbColor _idleColor = null!;
        private AsrockGpuController? _gpu;
        private volatile PolychromeUsbController? _board;
        private volatile bool _restore;
        private volatile bool _disposed;
        private int _finished;
        private int _cancelDisposed;

        public event Action<string>? Error;

        public DiskLight(ArgbZone zone)
        {
            _zone = zone;
            _thread = new Thread(Run) { IsBackground = true, Name = "DiskActivityLight" };
        }

        public void Start() => _thread.Start();

        // Écrit la couleur sur la seule zone surveillée, en série avec les réglages manuels.
        private void Write(RgbColor color)
        {
            lock (Sync)
            {
                if (_zone.IsBoard)
                    _board!.SetZoneColor(_zone.Index, color);
                else
                    _gpu!.SetChannelColor(_zone.Index, color);
            }
        }

        private void Run()
        {
            try
            {
                int readPacked;
                int writePacked;
                int bothPacked;
                lock (Sync)
                {
                    int packed = DiskLightIdlePacked(_zone.Id)
                        ?? throw new ArgbException("Choisissez d'abord une couleur ARGB pour le voyant disque.");
                    _idleColor = FromPacked(packed);
                    readPacked = Program.LoadDiskLightColor(DiskLightColorSlot.Read);
                    writePacked = Program.LoadDiskLightColor(DiskLightColorSlot.Write);
                    bothPacked = Program.LoadDiskLightColor(DiskLightColorSlot.Both);
                    if (_zone.IsBoard)
                    {
                        _board = PolychromeUsbController.Open();
                        _board.SetZoneColor(_zone.Index, _idleColor);
                    }
                    else
                    {
                        _gpu = AsrockGpuController.Open();
                        _gpu.SetChannelColor(_zone.Index, _idleColor);
                    }
                }

                RgbColor visible = _idleColor;
                long holdUntil = 0;
                int lastPacked = ToPacked(visible);
                while (!_cancel.IsCancellationRequested)
                {
                    _meter.TryReadPercent();
                    bool reading = _meter.ReadNow > 0;
                    bool writing = _meter.WriteNow > 0;
                    RgbColor sampled = DiskLightColor(reading, writing, ToPacked(_idleColor),
                        readPacked, writePacked, bothPacked);
                    long now = Environment.TickCount64;
                    if (reading || writing)
                    {
                        visible = sampled;
                        holdUntil = now + 300; // impulsion courte mais clairement visible
                    }
                    else if (now >= holdUntil)
                    {
                        visible = sampled;
                    }

                    int packed = ToPacked(visible);
                    if (packed != lastPacked)
                    {
                        Write(visible);
                        lastPacked = packed;
                    }
                    if (_cancel.Token.WaitHandle.WaitOne(50))
                        break;
                }
            }
            catch (Exception ex)
            {
                if (!_cancel.IsCancellationRequested)
                {
                    Program.WriteLog("Voyant disque : " + ex.Message);
                    Error?.Invoke("Voyant d'activité disque indisponible : " + ex.Message);
                }
            }
            finally
            {
                try
                {
                    if (_restore && (_board is not null || _gpu is not null))
                    {
                        try
                        {
                            Write(_idleColor);
                        }
                        catch (Exception ex)
                        {
                            Program.WriteLog("Voyant disque (restauration) : " + ex.Message);
                        }
                    }
                }
                finally
                {
                    Program.RunCleanup(() => _gpu?.Dispose(), "voyant disque (GPU)");
                    Program.RunCleanup(() => _board?.Dispose(), "voyant disque (carte mère)");
                    Program.RunCleanup(_meter.Dispose, "voyant disque (compteurs)");
                    Interlocked.Exchange(ref _finished, 1);
                    if (_disposed && Interlocked.Exchange(ref _cancelDisposed, 1) == 0)
                        Program.RunCleanup(_cancel.Dispose, "voyant disque (annulation)");
                }
            }
        }

        public void Stop(bool restoreBaseColors)
        {
            _restore = restoreBaseColors;
            _cancel.Cancel();

            if (_thread == Thread.CurrentThread)
                return;
            if ((_thread.ThreadState & System.Threading.ThreadState.Unstarted) != 0)
            {
                if (Interlocked.Exchange(ref _finished, 1) == 0)
                    _meter.Dispose();
                return;
            }

            // Laisse d'abord au thread le temps de restaurer les couleurs et de se terminer.
            if (Program.JoinThread(_thread, StopGracePeriod))
                return;

            // Une lecture HID sans délai peut bloquer : fermer le handle la débloque.
            // CloseHandle peut lui-même attendre la fin de l'E/S : ne pas le faire sur le thread UI.
            PolychromeUsbController? board = _board;
            if (board is not null)
                ThreadPool.QueueUserWorkItem(_ => board.Dispose());
            if (!Program.JoinThread(_thread, Program.ThreadJoinTimeout))
                Program.WriteLog("voyant disque : arrêt différé");
        }

        public void Dispose()
        {
            if (_disposed || _thread == Thread.CurrentThread)
                return;
            if (!_cancel.IsCancellationRequested)
                Stop(false);
            _disposed = true;
            if (Volatile.Read(ref _finished) != 0
                && Interlocked.Exchange(ref _cancelDisposed, 1) == 0)
                _cancel.Dispose();
        }
    }
}

// Envoie en boucle l'image (ou un écran noir quand l'affichage est désactivé).
internal sealed class LcdController : IDisposable
{
    private readonly string? _portName;
    private volatile int _intervalMs;
    private readonly byte[] _black;
    private volatile byte[] _image;
    private volatile bool _enabled;
    private volatile bool _exit;
    private readonly AutoResetEvent _wake = new(false);
    private int _animationRequested;
    private int _animationCancelled;
    private Thread? _thread;
    private SerialPort? _port;
    private string? _lastError;
    private byte[]? _lastFrame;
    private int _cleaned;

    public LcdController(string? portName, double intervalSeconds, byte[] image, byte[] black, bool enabled)
    {
        _portName = portName;
        _intervalMs = Program.RefreshIntervalMilliseconds(intervalSeconds);
        _image = image;
        _black = black;
        _enabled = enabled;
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value)
                return;
            _enabled = value;
            if (!value)
            {
                Interlocked.Exchange(ref _animationRequested, 0);
                Interlocked.Exchange(ref _animationCancelled, 1);
            }
            _wake.Set();
        }
    }

    public event Action<string>? Error;

    public void SetImage(byte[] image) => _image = image;

    internal bool PlayStartupAnimation(StartupAnimationStyle style)
    {
        if (!_enabled)
            return false;
        Interlocked.Exchange(ref _animationRequested, (int)style);
        if (_thread is not null)
            _wake.Set();
        return true;
    }

    // Change la période d'envoi (en secondes), sans redémarrer l'application.
    public void SetInterval(double intervalSeconds)
    {
        int ms = Program.RefreshIntervalMilliseconds(intervalSeconds);
        Interlocked.Exchange(ref _intervalMs, ms);
    }

    public void Start()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "EcranLCD" };
        _thread.Start();
    }

    public void Dispose()
    {
        if (_exit)
            return;
        _exit = true;
        _wake.Set();

        // Ferme le port hors du thread UI pour débloquer une écriture en cours.
        SerialPort? port = Interlocked.Exchange(ref _port, null);
        if (port is not null)
            ThreadPool.QueueUserWorkItem(_ => DisposePort(port));

        Thread? thread = _thread;
        if (thread is null)
        {
            CleanupResources();
            return;
        }
        if (thread == Thread.CurrentThread)
            return;
        if (Program.JoinThread(thread, Program.ThreadJoinTimeout))
            CleanupResources();
        else
            Program.WriteLog("LCD : arrêt différé");
    }

    private void Loop()
    {
        long? animationStarted = null;
        StartupAnimationStyle animationStyle = StartupAnimationStyle.LiquidSkull;
        int framesSent = 0;
        try
        {
            while (!_exit)
            {
                int delay = _intervalMs;
                long? animationFrameStarted = null;
                try
                {
                    SerialPort? port = Volatile.Read(ref _port);
                    if (port is null)
                    {
                        port = OpenPort();
                        if (_exit)
                        {
                            DisposePort(port);
                            break;
                        }
                        _port = port;
                    }
                    if (_exit)
                        break;

                    if (Interlocked.Exchange(ref _animationCancelled, 0) != 0 || !_enabled)
                        animationStarted = null;
                    int requested = Interlocked.Exchange(ref _animationRequested, 0);
                    if (_enabled && requested != 0)
                    {
                        animationStyle = (StartupAnimationStyle)requested;
                        animationStarted = Environment.TickCount64;
                        framesSent = 0;
                    }

                    byte[] frame = _enabled ? _image : _black;
                    if (animationStarted is long started)
                    {
                        long elapsed = Environment.TickCount64 - started;
                        if (elapsed < StartupAnimation.DurationMs)
                        {
                            try
                            {
                                animationFrameStarted = started + elapsed;
                                using Bitmap bitmap = StartupAnimation.DrawFrame((int)elapsed, animationStyle);
                                frame = Program.EncodeJpeg(bitmap, 78);
                            }
                            catch (Exception ex) when (ex is ExternalException or ArgumentException
                                or InvalidOperationException)
                            {
                                Program.WriteLog("LCD : animation d’accueil indisponible : " + ex.Message);
                                animationStarted = null;
                                animationFrameStarted = null;
                            }
                        }
                        else
                        {
                            Program.WriteLog($"LCD : animation d’accueil terminée — {StartupAnimation.StyleName(animationStyle)}"
                                + $" ({framesSent} trames envoyées).");
                            animationStarted = null;
                        }
                    }

                    if (!_enabled)
                        frame = _black;
                    // Une image inchangée n'est pas renvoyée : l'écran garde la précédente.
                    if (!ReferenceEquals(frame, _lastFrame))
                    {
                        port.Write(frame, 0, frame.Length);
                        _lastFrame = frame;
                        if (animationFrameStarted.HasValue && !ReferenceEquals(frame, _black))
                            framesSent++;
                    }
                    _lastError = null;
                }
                catch (Exception ex)
                {
                    animationStarted = null;
                    ClosePort();
                    if (_exit)
                        break;
                    string message = "Écran LCD indisponible : " + ex.Message;
                    if (message != _lastError)
                    {
                        _lastError = message;
                        Error?.Invoke(message);
                    }
                    _wake.WaitOne(3000);
                    continue;
                }

                if (animationFrameStarted is long frameStarted)
                    delay = (int)Math.Max(1, frameStarted + StartupAnimation.FrameIntervalMs - Environment.TickCount64);
                _wake.WaitOne(delay);
            }
        }
        finally
        {
            CleanupResources();
        }
    }

    private void CleanupResources()
    {
        if (Interlocked.Exchange(ref _cleaned, 1) != 0)
            return;
        ClosePort();
        _wake.Dispose();
    }

    private static void DisposePort(SerialPort? port)
    {
        try
        {
            port?.Dispose();
        }
        catch
        {
            // sans importance
        }
    }

    private SerialPort OpenPort()
    {
        string name = _portName ?? Program.FindPanelPort()
            ?? throw new InvalidOperationException("aucun port série détecté");

        var port = new SerialPort(name, 9600, Parity.None, 8, StopBits.One)
        {
            DtrEnable = true,
            RtsEnable = false,
            ReadTimeout = 300,
            WriteTimeout = 10000,
        };

        try
        {
            port.Open();
            port.DtrEnable = true;

            port.Write(Program.InitQuery, 0, Program.InitQuery.Length);
            Thread.Sleep(300);
            if (port.BytesToRead > 0)
            {
                var sn = new byte[port.BytesToRead];
                port.Read(sn, 0, sn.Length);
            }

            port.Write(Program.InitDisplay, 0, Program.InitDisplay.Length);
            Thread.Sleep(200);
            return port;
        }
        catch
        {
            port.Dispose();
            throw;
        }
    }

    private void ClosePort()
    {
        DisposePort(Interlocked.Exchange(ref _port, null));
        _lastFrame = null; // après reconnexion, la trame courante est renvoyée
    }
}

// Fenêtre de cadrage : aperçu aux proportions exactes de l'écran LCD (3:8).
// L'image se déplace à la souris et se zoome à la molette avant validation.
internal sealed class CropForm : Form
{
    private readonly CropView _view;

    public ImageCrop Crop => _view.CurrentCrop;

    public CropForm(Image image, ImageCrop? initial = null)
    {
        Text = "Cadrer l'image pour l'écran LCD";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Ui.WindowBackground;
        ForeColor = Ui.TextColor;

        Rectangle work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        // 31 px de barre de titre + 44 px de barre de boutons.
        int available = Math.Max(160, work.Height - 75);
        int unit = Math.Max(20, Math.Min(120, available / 8));
        int viewWidth = unit * 3;
        int viewHeight = unit * 8;

        _view = new CropView(image, initial) { Dock = DockStyle.Fill };

        var bottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            BackColor = Ui.SurfaceBackground,
            Padding = new Padding(8, 7, 8, 7),
        };

        var hint = new Label
        {
            Text = "Glissez l'image, molette pour zoomer",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Ui.TextColor,
            Font = new Font("Segoe UI", 8f),
            AutoEllipsis = true,
        };

        var validate = Ui.DialogButton("Valider", DialogResult.OK, new Size(80, 30));
        validate.Margin = new Padding(4, 0, 0, 0);
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(80, 30));
        cancel.Margin = new Padding(4, 0, 0, 0);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
        };
        buttons.Controls.Add(validate);
        buttons.Controls.Add(cancel);
        bottom.Controls.Add(hint);
        bottom.Controls.Add(buttons);

        AcceptButton = validate;
        CancelButton = cancel;

        Controls.Add(_view);
        Controls.Add(bottom);
        ClientSize = new Size(viewWidth, viewHeight + bottom.Height);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
        _view.Focus();
    }

    // Aperçu déplaçable de l'image.
    private sealed class CropView : Control
    {
        private readonly Image _image;
        private readonly ImageCrop? _initial;
        private float _scale = 1f;
        private float _minScale = 0.1f;
        private float _maxScale = 4f;
        private PointF _offset;
        private bool _dragging;
        private Point _dragStart;
        private PointF _dragOrigin;
        private bool _ready;

        public CropView(Image image, ImageCrop? initial)
        {
            _image = image;
            _initial = initial;
            DoubleBuffered = true;
            BackColor = Color.Black;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        public ImageCrop CurrentCrop
        {
            get
            {
                float left = Math.Clamp(-_offset.X / _scale / _image.Width, 0f, 1f);
                float top = Math.Clamp(-_offset.Y / _scale / _image.Height, 0f, 1f);
                float right = Math.Clamp((Width - _offset.X) / _scale / _image.Width, 0f, 1f);
                float bottom = Math.Clamp((Height - _offset.Y) / _scale / _image.Height, 0f, 1f);
                return new ImageCrop(left, top, right, bottom);
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (!_ready && Width > 0 && Height > 0)
            {
                ResetView();
                _ready = true;
            }
            else if (_ready)
            {
                ClampOffsets();
            }
        }

        private void ResetView()
        {
            float cover = Math.Max((float)Width / _image.Width, (float)Height / _image.Height);
            float contain = Math.Min((float)Width / _image.Width, (float)Height / _image.Height);
            _minScale = contain;
            _maxScale = Math.Max(cover * 4f, 1f);
            _scale = cover;
            _offset = new PointF(
                (Width - _image.Width * _scale) / 2f,
                (Height - _image.Height * _scale) / 2f);

            if (_initial is { IsValid: true } crop)
            {
                float width = (float)((crop.Right - crop.Left) * _image.Width);
                if (width > 0)
                {
                    float wanted = Width / width;
                    _scale = Math.Clamp(wanted, _minScale, Math.Max(_maxScale, wanted));
                    _maxScale = Math.Max(_maxScale, _scale);
                    _offset = new PointF(
                        (float)(-crop.Left * _image.Width * _scale),
                        (float)(-crop.Top * _image.Height * _scale));
                }
            }

            ClampOffsets();
            Invalidate();
        }

        private void ClampOffsets()
        {
            float width = _image.Width * _scale;
            float height = _image.Height * _scale;
            _offset.X = width <= Width
                ? (Width - width) / 2f
                : Math.Clamp(_offset.X, Width - width, 0f);
            _offset.Y = height <= Height
                ? (Height - height) / 2f
                : Math.Clamp(_offset.Y, Height - height, 0f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.Black);
            if (_image.Width <= 0)
                return;

            RectangleF visible = RectangleF.Intersect(
                new RectangleF(0, 0, _image.Width, _image.Height),
                new RectangleF(-_offset.X / _scale, -_offset.Y / _scale,
                    Width / _scale, Height / _scale));
            if (visible.Width > 0 && visible.Height > 0)
            {
                var target = new RectangleF(
                    _offset.X + visible.X * _scale,
                    _offset.Y + visible.Y * _scale,
                    visible.Width * _scale,
                    visible.Height * _scale);
                g.InterpolationMode = _scale >= 1f
                    ? InterpolationMode.NearestNeighbor
                    : InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(_image, target, visible, GraphicsUnit.Pixel);
            }

            using var pen = new Pen(Color.FromArgb(70, 70, 80));
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;
            _dragging = true;
            _dragStart = e.Location;
            _dragOrigin = _offset;
            Cursor = Cursors.SizeAll;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging)
                return;
            _offset = new PointF(
                _dragOrigin.X + e.X - _dragStart.X,
                _dragOrigin.Y + e.Y - _dragStart.Y);
            ClampOffsets();
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float factor = e.Delta > 0 ? 1.15f : 1f / 1.15f;
            float scale = Math.Clamp(_scale * factor, _minScale, _maxScale);
            if (Math.Abs(scale - _scale) < 0.0001f)
                return;

            // Garde le point de l'image sous le curseur immobile.
            float x = (e.X - _offset.X) / _scale;
            float y = (e.Y - _offset.Y) / _scale;
            _scale = scale;
            _offset = new PointF(e.X - x * _scale, e.Y - y * _scale);
            ClampOffsets();
            Invalidate();
        }
    }
}

// Icône de la zone de notification et menu du clic droit.
internal sealed class TrayContext : ApplicationContext
{
    private static readonly StringComparer MenuOrder = StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), true);

    private readonly NotifyIcon _tray;
    private readonly TemperatureTrayIcon _cpuTray;
    private readonly TemperatureTrayIcon _gpuTray;
    private TaskbarMonitorForm? _taskbarMonitor;
    private readonly ToolStripMenuItem _toggle;
    private readonly ToolStripMenuItem _startupItem;
    private readonly ToolStripMenuItem[] _profileSettingsItems;
    private readonly ScreenRotation _screenRotation;
    private readonly LcdController _lcd;
    private string _imagePath;
    private readonly string? _portName;
    private readonly int _quality;
    private double _intervalSeconds;
    private ToolStripMenuItem[]? _themeSubItems;
    private readonly Icon _iconOn;
    private readonly Icon _iconOff;
    private readonly SynchronizationContext? _sync;
    private readonly System.Windows.Forms.Timer _idle;
    private readonly System.Windows.Forms.Timer _taskbarMonitorTimer;
    private ToolStripMenuItem[]? _sleepDelayItems;
    private ToolStripMenuItem[]? _sleepTargetItems;
    private int _sleepMinutes;
    private Program.SleepTarget _sleepTarget;
    private Program.SleepWindow _sleepWindow;
    private ToolStripMenuItem[]? _sleepWindowItems;
    private bool _inSleepWindow = true;
    private ToolStripMenuItem[]? _alarmThresholdItems;
    private ToolStripMenuItem[]? _alarmGpuItems;
    private ToolStripMenuItem[]? _alarmSsdItems;
    private bool _alarmEnabled;
    private int _alarmCpu;
    private int _alarmGpu;
    private int _alarmSsd;
    private bool _monitorOff;
    private bool _caseOff;
    private readonly Renderer _renderer;
    private string[] _ignoredGameApplications;
    private readonly Control _marshal;
    private readonly SessionEndWindow _sessionEnd;
    private volatile bool _exiting;
    private string _argbMode;
    private bool _argbOff;
    private bool _diskActivityEnabled;
    private readonly object _diskLightGate = new();
    private ArgbLighting.DiskLight? _diskLight;
    private bool _argbBusy;
    private readonly Dictionary<CoolingControl, int> _pendingCoolingSpeeds = new();
    private DateTime _argbRetryAfter;
    private System.Windows.Forms.Timer? _argbTimer;
    private readonly System.Windows.Forms.Timer _hoverTimer;
    private readonly Form _hoverForm;
    private readonly Label _hoverLabel;
    private bool _hoverArmed;
    private DateTime _hoverSince;
    private Point _hoverAnchor;
    private readonly Dictionary<Type, Form> _openDialogs = new();
    private readonly ToolStripMenuItem _slideshowItem;
    private readonly System.Windows.Forms.Timer _slideshowTimer;
    private string _slideshowFolder;
    private int _slideshowSeconds;
    private bool _slideshowEnabled;
    private int _slideshowIndex;

    // Capture d'écran F7 : cadre 360 × 960 déplaçable, enregistré dans le dossier du diaporama par défaut.
    private const uint VkF7 = 0x76;
    private readonly GlobalKeyHook _hotkeyHook;
    private readonly ToolStripMenuItem _captureItem;
    private bool _captureHotkeyEnabled;
    private CaptureFrameForm? _captureFrame;

    // Une seule fenêtre ouverte par type : un nouveau clic ramène celle déjà
    // affichée au premier plan (le menu de la zone de notification reste actif
    // pendant qu'une boîte de dialogue modale est ouverte).
    private bool FocusOpenDialog<T>() where T : Form
    {
        if (!_openDialogs.TryGetValue(typeof(T), out Form? existing) || existing.IsDisposed)
            return false;

        if (existing.WindowState == FormWindowState.Minimized)
            existing.WindowState = FormWindowState.Normal;
        existing.Activate();
        existing.BringToFront();
        return true;
    }

    private DialogResult ShowDialogOnce(Form form)
    {
        Type type = form.GetType();
        _openDialogs[type] = form;
        try
        {
            DialogResult result = form.ShowDialog();
            return _exiting ? DialogResult.Cancel : result;
        }
        finally
        {
            if (_openDialogs.TryGetValue(type, out Form? open) && ReferenceEquals(open, form))
                _openDialogs.Remove(type);
        }
    }

    public TrayContext(string imagePath, string? portName, int quality, double intervalSeconds,
        ScreenRotation.Screen[] screens)
    {
        _imagePath = imagePath;
        _portName = portName;
        _quality = quality;
        _ignoredGameApplications = GameDetection.LoadIgnoredApplications();
        _intervalSeconds = intervalSeconds;
        _sleepMinutes = Program.LoadSleepMinutes();
        _sleepTarget = Program.LoadSleepTarget();
        _sleepWindow = Program.LoadSleepWindow();
        _inSleepWindow = Program.IsWithinSleepWindow(_sleepWindow);
        _alarmEnabled = Program.LoadAlarmEnabled();
        (_alarmCpu, _alarmGpu, _alarmSsd) = Program.LoadAlarmThresholds();
        ThermalInfo.ConfigureAlarm(_alarmEnabled, _alarmCpu, _alarmGpu, _alarmSsd);
        _argbMode = Program.LoadArgbMode();
        _argbOff = Program.LoadArgbOff();
        _diskActivityEnabled = Program.LoadDiskActivityLight();
        _slideshowFolder = Program.LoadSlideshowFolder();
        _slideshowSeconds = Program.LoadSlideshowSeconds();
        _slideshowEnabled = Program.LoadSlideshowEnabled();
        _slideshowIndex = Program.LoadSlideshowIndex();
        _screenRotation = new ScreenRotation(screens);
        _captureHotkeyEnabled = Program.LoadCaptureHotkeyEnabled();
        bool startupEnabled = Program.IsStartupInstalled();
        try
        {
            if (Program.LoadStartupEnabled() is bool desiredStartup)
            {
                Program.ApplyStartupSetting(desiredStartup);
                startupEnabled = Program.IsStartupInstalled();
            }
            else
            {
                Program.SaveStartupEnabled(startupEnabled);
            }
        }
        catch (Exception ex)
        {
            startupEnabled = Program.IsStartupInstalled();
            Program.WriteLog("démarrage Windows : " + ex.Message);
        }
        _hotkeyHook = new GlobalKeyHook(VkF7);
        _hotkeyHook.Pressed += () => Post(HandleCaptureHotkey);
        _marshal = new Control();
        _ = _marshal.Handle;

        // Bulle d'aide affichée au survol de l'icône : récapitule les réglages.
        _hoverLabel = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(430, 0),
            ForeColor = Ui.TextColor,
            BackColor = Color.Transparent,
            Font = new Font("Consolas", 9.5f),
            Margin = Padding.Empty,
        };
        _hoverForm = new HoverForm
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            TopMost = true,
            StartPosition = FormStartPosition.Manual,
            BackColor = Ui.WindowBackground,
            Padding = new Padding(14, 10, 14, 10),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        _hoverForm.Controls.Add(_hoverLabel);
        _hoverForm.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(84, 84, 100));
            e.Graphics.DrawRectangle(pen, 0, 0, _hoverForm.ClientSize.Width - 1, _hoverForm.ClientSize.Height - 1);
        };

        byte[] black = Program.CreateBlackJpeg();
        string? loadError = null;
        Bitmap source;
        try
        {
            source = Program.LoadPanelImage(imagePath, Program.LoadImageCrop(imagePath));
        }
        catch (Exception ex)
        {
            source = Program.CreateBlackBitmap();
            loadError = "Image introuvable ou illisible : " + ex.Message;
        }

        bool enabled = LoadEnabled();
        _iconOn = Program.LoadIcon("EcranLCD.app.ico");
        _iconOff = Program.LoadIcon("EcranLCD.app-off.ico");

        _lcd = new LcdController(portName, intervalSeconds, black, black, enabled);
        _lcd.Error += OnLcdError;
        _renderer = new Renderer(source, quality, intervalSeconds, _lcd, CurrentSleepStatus)
        {
            DesktopScreen = _screenRotation.Current,
        };
        _lcd.SetImage(_renderer.RenderFirst());

        var menu = new TrayMenu();
        _sync = SynchronizationContext.Current;

        _toggle = menu.CreateItem("Écran LCD activé", TrayMenu.Symbol.Monitor);
        _toggle.CheckOnClick = true;
        _toggle.Checked = enabled;
        _toggle.Click += (_, _) => Toggle();

        menu.Items.Add(_toggle);
        _startupItem = menu.CreateItem("Lancer au démarrage de Windows", TrayMenu.Symbol.Startup);
        _startupItem.CheckOnClick = true;
        _startupItem.Checked = startupEnabled;
        _startupItem.Click += (_, _) => ToggleStartup(_startupItem.Checked);
        menu.Items.Add(_startupItem);

        var animation = menu.CreateItem("Animation de démarrage", TrayMenu.Symbol.Animation);
        var animationEnabled = new ToolStripMenuItem("Jouer au démarrage")
        {
            CheckOnClick = true,
            Checked = StartupAnimation.LoadEnabled(),
        };
        animationEnabled.Click += (_, _) =>
        {
            try
            {
                StartupAnimation.SaveEnabled(animationEnabled.Checked);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                animationEnabled.Checked = !animationEnabled.Checked;
                Program.WriteLog("LCD : réglage de l’animation : " + ex.Message);
                ShowBalloon("Impossible d’enregistrer le réglage de l’animation.", ToolTipIcon.Warning);
            }
        };
        animation.DropDownItems.Add(animationEnabled);
        StartupAnimationStyle selectedStyle = StartupAnimation.LoadStyle();
        var animationStyles = new ToolStripMenuItem("Style");
        foreach (StartupAnimationStyle style in Enum.GetValues<StartupAnimationStyle>()
                     .OrderBy(StartupAnimation.StyleName, MenuOrder))
        {
            var styleItem = new ToolStripMenuItem(StartupAnimation.StyleName(style)) { Checked = style == selectedStyle };
            animationStyles.DropDownItems.Add(styleItem);
            styleItem.Click += (_, _) =>
            {
                try
                {
                    StartupAnimation.SaveStyle(style);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Program.WriteLog("LCD : réglage du style de l’animation : " + ex.Message);
                    ShowBalloon("Impossible d’enregistrer le style de l’animation.", ToolTipIcon.Warning);
                    return;
                }

                selectedStyle = style;
                foreach (ToolStripMenuItem item in animationStyles.DropDownItems)
                    item.Checked = item == styleItem;
                _lcd.PlayStartupAnimation(style);
            };
        }
        animation.DropDownItems.Add(new ToolStripMenuItem("Rejouer sur le LCD", null, (_, _) =>
        {
            if (!_lcd.PlayStartupAnimation(selectedStyle))
                ShowBalloon("Active l’écran LCD pour rejouer l’animation.", ToolTipIcon.Info);
        }));
        animation.DropDownItems.Add(animationStyles);
        menu.Items.Add(animation);

        // Mode performance : pendant une partie, seuls le bandeau, les FPS, le système
        // et les températures restent affichés.
        var gameMenu = menu.CreateItem("Mode performance en jeu", TrayMenu.Symbol.Game);
        var performanceItem = new ToolStripMenuItem("Activer")
        {
            CheckOnClick = true,
            Checked = Program.PerformanceMode,
        };
        performanceItem.Click += (_, _) =>
        {
            Program.PerformanceMode = performanceItem.Checked;
            Program.SavePerformanceMode(performanceItem.Checked);
            if (!performanceItem.Checked)
                FpsSampler.StopCapture();
            _renderer.RemakeBase();
            ShowBalloon(performanceItem.Checked
                ? "Mode performance activé pendant les parties."
                : "Mode performance désactivé.", ToolTipIcon.Info);
        };
        gameMenu.DropDownItems.Add(performanceItem);
        gameMenu.DropDownItems.Add(new ToolStripMenuItem("Applications ignorées…",
            null, (_, _) => EditGameExclusions()));
        menu.Items.Add(gameMenu);

        AddSleepSubMenu(menu);
        AddAlarmSubMenu(menu);
        AddCoolingSubMenu(menu);
        var taskbarMonitorItem = menu.CreateItem("TrafficMonitor", TrayMenu.Symbol.Traffic);
        var taskbarMonitorEnabledItem = new ToolStripMenuItem("Activer")
        {
            CheckOnClick = true,
            Checked = TaskbarMonitorSettings.LoadVisible(),
        };
        taskbarMonitorEnabledItem.Click += (_, _) => ToggleTaskbarMonitor(taskbarMonitorEnabledItem);
        var taskbarFontItem = new ToolStripMenuItem("Police…");
        taskbarFontItem.Click += (_, _) => ChooseTaskbarFont();
        taskbarMonitorItem.DropDownItems.Add(taskbarMonitorEnabledItem);
        taskbarMonitorItem.DropDownItems.Add(new ToolStripMenuItem("Disposition…", null,
            (_, _) => ChooseTaskbarLayout()));
        taskbarMonitorItem.DropDownItems.Add(taskbarFontItem);
        menu.Items.Add(taskbarMonitorItem);
        AddThemeSubMenu(menu);
        ToolStripMenuItem profiles = AddProfileSubMenu(menu);
        ToolStripMenuItem powerMode = CreatePowerModeMenu(menu);
        menu.Items.Add(powerMode);
        ToolStripMenuItem chrome = CreateChromeMenu(menu);
        menu.Items.Add(chrome);
        ToolStripMenuItem glide = CreateGlideMenu(menu);
        menu.Items.Add(glide);

        // Fond d'écran : image fixe ou diaporama de dossier.
        var wallpaperMenu = menu.CreateItem("Fond d'écran", TrayMenu.Symbol.Picture);
        wallpaperMenu.DropDownItems.Add(new ToolStripMenuItem("Choisir une image…",
            null, (_, _) => ChooseImage()));
        _slideshowItem = new ToolStripMenuItem("Diaporama d'images…") { Checked = _slideshowEnabled };
        _slideshowItem.Click += (_, _) => OpenSlideshowForm();
        wallpaperMenu.DropDownItems.Add(_slideshowItem);
        menu.Items.Add(wallpaperMenu);

        menu.Items.Add(menu.CreateItem("Éclairage ARGB…", TrayMenu.Symbol.Lighting, (_, _) => OpenArgbForm()));
        menu.Items.Add(menu.CreateItem("Disposition des écrans…", TrayMenu.Symbol.Layout, (_, _) => EditLayout()));

        _captureItem = menu.CreateItem("Capture F7 (cadre 360 × 960)", TrayMenu.Symbol.Camera);
        _captureItem.CheckOnClick = true;
        _captureItem.Checked = _captureHotkeyEnabled;
        _captureItem.Click += (_, _) => ToggleCaptureHotkey(_captureItem.Checked);
        menu.Items.Add(_captureItem);

        _profileSettingsItems = menu.Items.OfType<ToolStripMenuItem>()
            .Where(item => item != profiles && item != _startupItem && item != powerMode && item != chrome && item != glide)
            .ToArray();
        bool defaultProfile = Program.IsDefaultProfile(Program.LoadProfileName());
        SetProfileEditing(!defaultProfile);

        var groups = menu.Items.OfType<ToolStripMenuItem>()
            .OrderBy(item => item.Text, MenuOrder)
            .ToLookup(item => item.HasDropDownItems);
        menu.Items.Clear();
        menu.Items.AddRange(groups[true].ToArray());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.AddRange(groups[false].ToArray());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(menu.CreateItem("Quitter", TrayMenu.Symbol.Quit, (_, _) => Shutdown()));

        _tray = new NotifyIcon
        {
            ContextMenuStrip = menu,
            Icon = enabled ? _iconOn : _iconOff,
            Text = string.Empty,
            Visible = true,
        };
        // Ordre de création choisi pour afficher CPU à gauche de GPU dans la barre des tâches.
        _gpuTray = new TemperatureTrayIcon("GPU - " + CoolingHardware.RadeonName,
            TemperatureTrayIcon.GpuColor, menu);
        _cpuTray = new TemperatureTrayIcon(ThermalInfo.CpuPackageSensor + " - " + ThermalInfo.TrayCpuName,
            TemperatureTrayIcon.CpuColor, menu);
        SetTaskbarMonitorVisible(taskbarMonitorEnabledItem.Checked);
        LoadPendingCoolingSpeeds();

        // Au survol : affiche le récapitulatif après une courte attente.
        _tray.MouseMove += (_, _) =>
        {
            Point position = Cursor.Position;
            if (!_hoverArmed
                || Math.Abs(position.X - _hoverAnchor.X) > 30
                || Math.Abs(position.Y - _hoverAnchor.Y) > 30)
            {
                _hoverAnchor = position;
                _hoverSince = DateTime.Now;
                _hoverArmed = true;
            }
        };
        _tray.MouseDown += (_, _) => HideHover();

        UpdateTrayText();

        // Surveille l'inactivité de la souris (une vérification par seconde).
        _idle = new System.Windows.Forms.Timer { Interval = 1000 };
        _idle.Tick += (_, _) => CheckIdle();

        _taskbarMonitorTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _taskbarMonitorTimer.Tick += (_, _) =>
            _taskbarMonitor?.UpdateDisplay(_renderer.TaskbarSnapshot, Environment.TickCount64);
        _taskbarMonitorTimer.Start();

        _hoverTimer = new System.Windows.Forms.Timer { Interval = 200 };
        _hoverTimer.Tick += (_, _) => CheckHover();
        _hoverTimer.Start();

        // Bascule l'éclairage en mode automatique aux heures de la plage 21 h → 7 h.
        _argbTimer = new System.Windows.Forms.Timer { Interval = 30000 };
        _argbTimer.Tick += (_, _) => CheckArgbAuto();
        _argbTimer.Start();

        if (animationEnabled.Checked)
            _lcd.PlayStartupAnimation(selectedStyle);
        _lcd.Start();
        _renderer.Start();
        _sessionEnd = new SessionEndWindow(EndSession);
        _idle.Start();

        // Reprend le diaporama mémorisé si son dossier contient encore des images.
        _slideshowTimer = new System.Windows.Forms.Timer { Interval = _slideshowSeconds * 1000 };
        _slideshowTimer.Tick += (_, _) => ShowNextSlide();
        if (_slideshowEnabled)
        {
            if (Program.ListSlideshowImages(_slideshowFolder).Length > 0)
            {
                _slideshowTimer.Start();
                ShowNextSlide();
            }
            else
            {
                _slideshowEnabled = false;
                Program.SaveSlideshowEnabled(false);
                _slideshowItem.Checked = false;
            }
        }

        if (_captureHotkeyEnabled && !_hotkeyHook.Install())
        {
            _captureHotkeyEnabled = false;
            _captureItem.Checked = false;
            Program.SaveCaptureHotkeyEnabled(false);
            Program.WriteLog("capture : impossible d'installer le raccourci F7");
        }

        // Réapplique l'éclairage du profil d'origine et celui du profil chargé
        // lors d'une bascule, même en mode « Allumé ».
        bool afterRestart = Environment.GetCommandLineArgs().Contains("--after-restart");
        if (ShouldReapplyArgbAtStartup(_argbMode, _argbOff, afterRestart || defaultProfile))
            ApplyArgbAtStartup();
        else
            StartDiskLight();

        // Vérifie les règles de blocage réseau du pare-feu (créées une fois si besoin).
        ThreadPool.QueueUserWorkItem(_ => EnsureFirewallRules());

        if (loadError is not null)
            ShowBalloon(loadError, ToolTipIcon.Warning);
    }

    private void ToggleStartup(bool enabled)
    {
        try
        {
            Program.ApplyStartupSetting(enabled);
            Program.SaveStartupEnabled(enabled);

            ShowBalloon(enabled ? "Démarrage avec Windows activé." : "Démarrage avec Windows désactivé.",
                ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            _startupItem.Checked = Program.IsStartupInstalled();
            Program.WriteLog("démarrage Windows : " + ex.Message);
            Ui.ShowMessage("Impossible de modifier le démarrage automatique :\n" + ex.Message, "EcranLCD",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadPendingCoolingSpeeds()
    {
        try
        {
            foreach (CoolingControl channel in CoolingHardware.Channels)
            {
                if (Program.LoadCoolingSpeed(channel.Key) is int speed)
                    _pendingCoolingSpeeds[channel] = speed;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Refroidissement : lecture du profil : " + ex.Message);
        }
    }

    // Les consignes enregistrées sont demandées dès que le canal est détecté et
    // disponible (température valide, pas de FanControl, pilote prêt).
    private void ApplyPendingCoolingSpeeds()
    {
        foreach (CoolingControl channel in _pendingCoolingSpeeds.Keys.ToArray())
        {
            CoolingControl.Status status = channel.Current;
            if (!status.Sampled || status.UnavailableReason is not null)
                continue;

            int speed = _pendingCoolingSpeeds[channel];
            _pendingCoolingSpeeds.Remove(channel);
            if (status.ManualSpeed is null)
                channel.Request(speed);
        }
    }

    private void SaveCoolingSpeed(CoolingControl channel, int? percent)
    {
        _pendingCoolingSpeeds.Remove(channel);
        try
        {
            Program.SaveCoolingSpeed(channel.Key, percent);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Refroidissement : enregistrement du profil : " + ex.Message);
        }
    }

    // Exécute une action sur le thread de l'interface (le pilotage ARGB est sur un thread séparé).
    private void Post(Action action)
    {
        if (_exiting)
            return;
        if (_marshal.IsHandleCreated)
        {
            try
            {
                _marshal.BeginInvoke(action);
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (InvalidOperationException)
            {
                return;
            }
        }

        // Ne pas exécuter l'action après le début de la sortie.
        if (!_exiting)
            action();
    }

    internal bool DiskActivityEnabled => _diskActivityEnabled;

    private void StartDiskLight()
    {
        if (!_diskActivityEnabled || _argbOff || _argbMode == "Off"
            || (_argbMode == "Auto" && Program.IsWithinArgbAutoWindow()))
            return;

        string zoneId = Program.LoadDiskLightZone();
        if (!ArgbZone.TryParse(zoneId, out ArgbZone zone)
            || ArgbLighting.DiskLightIdlePacked(zone.Id) is null)
            return;

        StopDiskLight(false);
        var light = new ArgbLighting.DiskLight(zone);
        light.Error += OnDiskLightError;
        lock (_diskLightGate)
            _diskLight = light;
        light.Start();
    }

    private void OnDiskLightError(string message) =>
        Post(() => ShowBalloon(message, ToolTipIcon.Warning));

    private void StopDiskLight(bool restoreBaseColors)
    {
        ArgbLighting.DiskLight? light;
        lock (_diskLightGate)
        {
            light = _diskLight;
            _diskLight = null;
        }
        if (light is null)
            return;

        light.Error -= OnDiskLightError;
        light.Stop(restoreBaseColors);
        light.Dispose();
    }

    internal void SetDiskActivityEnabled(bool enabled)
    {
        if (_argbBusy)
        {
            NotifyArgbState();
            return;
        }
        if (enabled && ArgbLighting.DiskLightIdlePacked(Program.LoadDiskLightZone()) is null)
        {
            ShowBalloon("Choisissez d'abord une couleur ARGB pour le voyant disque.", ToolTipIcon.Info);
            NotifyArgbState();
            return;
        }

        StopDiskLight(!enabled);
        _diskActivityEnabled = enabled;
        Program.SaveDiskActivityLight(enabled);
        if (enabled)
            StartDiskLight();
        NotifyArgbState();
        ShowBalloon(enabled
            ? "Voyant disque activé : couleur choisie au repos, jaune en lecture, rouge en écriture, violet pour les deux."
            : "Voyant d'activité disque désactivé.", ToolTipIcon.Info);
    }

    // Zone du voyant disque : le voyant repart sur la nouvelle zone s'il est actif.
    internal void SetDiskLightZone(string zoneId)
    {
        if (_argbBusy)
        {
            NotifyArgbState();
            return;
        }
        Program.SaveDiskLightZone(zoneId);
        if (_diskActivityEnabled)
        {
            StopDiskLight(true);
            StartDiskLight();
        }
        NotifyArgbState();
    }

    // Choix des couleurs du voyant disque (lecture, écriture, les deux).
    internal void ChooseDiskLightColor(DiskLightColorSlot slot)
    {
        if (_argbBusy)
        {
            NotifyArgbState();
            return;
        }
        int current = Program.LoadDiskLightColor(slot);
        if (PickColor(GetArgbGeneralColor(current) ?? Color.Black) is not Color color)
            return;
        if (_argbBusy)
        {
            NotifyArgbState();
            return;
        }

        int packed = (color.R << 16) | (color.G << 8) | color.B;
        Program.SaveDiskLightColor(slot, packed);
        if (_diskActivityEnabled)
        {
            StopDiskLight(true);
            StartDiskLight();
        }
        NotifyArgbState();
    }

    // Choix de la fenêtre ARGB : Allumé, Éteint ou Automatique.
    internal void SetArgbMode(string mode)
    {
        if (_argbBusy)
        {
            NotifyArgbState();
            return;
        }

        _argbMode = mode;
        Program.SaveArgbMode(mode);
        NotifyArgbState();

        bool shouldOff = mode == "Off" || (mode == "Auto" && Program.IsWithinArgbAutoWindow());
        if (shouldOff != _argbOff)
            RunArgb(shouldOff);
        else if (mode == "Auto")
            ShowBalloon("Éclairage RGB automatique : extinction de 21 h à 7 h.", ToolTipIcon.Info);
    }

    // Prévient la fenêtre ARGB (si ouverte) que l'état a changé.
    internal event Action? ArgbStateChanged;

    internal string ArgbMode => _argbMode;

    internal bool ArgbBusy => _argbBusy;

    internal void NotifyArgbState() => ArgbStateChanged?.Invoke();

    // Vérification périodique du mode automatique (plage 21 h → 7 h).
    private void CheckArgbAuto()
    {
        if (_argbMode != "Auto" || _argbBusy)
            return;
        if (DateTime.Now < _argbRetryAfter)
            return;

        bool shouldOff = Program.IsWithinArgbAutoWindow();
        if (shouldOff != _argbOff)
            RunArgb(shouldOff);
    }

    // Coupe ou rétablit l'éclairage sur un thread séparé.
    private void RunArgb(bool turnOff)
    {
        StopDiskLight(false);
        RunArgbOperation(
            turnOff ? "Extinction de l'éclairage ARGB…" : "Rétablissement de l'éclairage ARGB…",
            () =>
            {
                if (turnOff)
                    return "Éclairage ARGB coupé : " + ArgbLighting.TurnOff() + ".";
                if (ArgbLighting.HasSavedColors())
                {
                    // La dernière couleur choisie prime sur l'état mémorisé avant extinction.
                    return "Couleur appliquée : " + ArgbLighting.ApplySaved() + ".";
                }
                ArgbLighting.TurnOn();
                return "Éclairage ARGB rétabli.";
            },
            () =>
            {
                _argbOff = turnOff;
                Program.SaveArgbOff(turnOff);
                if (!turnOff)
                    StartDiskLight();
            });
    }

    // Applique une couleur unie à tous les appareils ARGB.
    internal void ApplyArgbColor(Color color)
    {
        if (_argbBusy)
        {
            NotifyArgbState();
            return;
        }
        StopDiskLight(false);
        RunArgbOperation(
            "Changement de la couleur ARGB…",
            () => "Couleur appliquée : " + ArgbLighting.SetColor(color) + ".",
            () =>
            {
                _argbOff = false;
                Program.SaveArgbOff(false);
                int packed = (color.R << 16) | (color.G << 8) | color.B;
                Program.SaveArgbColor(packed);
                // Une couleur générale remplace les couleurs propres aux zones.
                Program.ClearArgbZoneColors();
                StartDiskLight();
            });
    }

    // Applique une couleur à une seule zone : les autres zones gardent leur couleur.
    internal void ApplyArgbZoneColor(string zoneId, Color color)
    {
        if (_argbBusy)
        {
            NotifyArgbState();
            return;
        }
        if (!ArgbZone.TryParse(zoneId, out ArgbZone zone))
            return;
        StopDiskLight(false);
        RunArgbOperation(
            "Changement de la couleur de la zone " + zone.DisplayName + "…",
            () => "Zone " + zone.DisplayName + " : " + ArgbLighting.SetZoneColor(zone.Id, color) + ".",
            () =>
            {
                _argbOff = false;
                Program.SaveArgbOff(false);
                int packed = (color.R << 16) | (color.G << 8) | color.B;
                Program.SaveArgbZoneColor(zone.Id, packed);
                StartDiskLight();
            });
    }

    internal void ApplyArgbImagePalette(string path) =>
        ApplyArgbPalette("Recherche des couleurs de l’image…",
            () => ArgbImagePalette.Read(path), avoidCurrentZones: false);

    // Réattribue les couleurs de la dernière image aux zones et aux états du voyant disque.
    internal void ShuffleArgbImagePalette() =>
        ApplyArgbPalette("Mélange des couleurs ARGB…",
            Program.LoadArgbPalette, avoidCurrentZones: true);

    private void ApplyArgbPalette(string pending, Func<IReadOnlyList<int>> readPalette,
        bool avoidCurrentZones)
    {
        if (_argbBusy)
            return;

        bool applyNow = !_argbOff && _argbMode != "Off"
            && (_argbMode != "Auto" || !Program.IsWithinArgbAutoWindow());
        if (applyNow)
            StopDiskLight(false);

        IReadOnlyList<int>? palette = null;
        Dictionary<string, int>? applied = null;
        int zoneCount = 0;
        RunArgbOperation(pending,
            () =>
            {
                palette = readPalette();
                if (palette.Count == 0)
                    throw new InvalidDataException("Aucune palette d’image enregistrée : choisissez d’abord une image.");
                if (avoidCurrentZones && palette.Distinct().Count() <= 1)
                    throw new InvalidDataException("Il faut au moins deux couleurs distinctes pour mélanger la palette.");
                Dictionary<string, int> zones = avoidCurrentZones
                    ? ArgbImagePalette.ShuffleZones(palette, Program.LoadArgbZoneColors(), Random.Shared)
                    : ArgbImagePalette.AssignToZones(palette, Random.Shared);
                zoneCount = zones.Count;
                applied = applyNow ? ArgbLighting.ApplyImagePalette(zones) : zones;
                if (!applyNow)
                    return "Répartition enregistrée : elle sera appliquée au rallumage.";
                return applied.Count == zoneCount
                    ? $"Répartition appliquée sur les {applied.Count} zones."
                    : $"Répartition appliquée sur {applied.Count} zones sur {zoneCount}. Détails dans le journal.";
            },
            () =>
            {
                Program.SaveArgbPalette(palette!);
                var colors = new Dictionary<string, int>(Program.LoadArgbZoneColors(),
                    StringComparer.OrdinalIgnoreCase);
                foreach ((string zoneId, int color) in applied!)
                    colors[zoneId] = color;
                Program.SaveArgbZoneColors(colors);
                int? idleColor = ArgbLighting.EffectivePacked(Program.LoadArgbColor(), colors, Program.LoadDiskLightZone());
                var (read, write, both) = ArgbImagePalette.AssignToDiskLight(palette!, idleColor);
                Program.SaveDiskLightColor(DiskLightColorSlot.Read, read);
                Program.SaveDiskLightColor(DiskLightColorSlot.Write, write);
                Program.SaveDiskLightColor(DiskLightColorSlot.Both, both);
                if (applyNow)
                    StartDiskLight();
            });
    }

    internal static Color? GetArgbGeneralColor(int? packed)
    {
        if (packed is not int value)
            return null;
        return Color.FromArgb((value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF);
    }

    // Retire les couleurs de zones seulement après application réussie de la
    // couleur générale. Sans couleur générale, la configuration est conservée.
    internal void ResetArgbZones()
    {
        Color? general = GetArgbGeneralColor(Program.LoadArgbColor());
        if (general is null)
        {
            NotifyArgbState();
            ShowBalloon("Aucune couleur générale mémorisée : les couleurs de zones sont conservées.",
                ToolTipIcon.Warning);
            return;
        }

        // ApplyArgbColor efface les zones dans onSuccess, après le succès matériel.
        ApplyArgbColor(general.Value);
    }

    // Exécute une action ARGB (extinction, rallumage, couleur) sur un thread séparé.
    private void RunArgbOperation(string pending, Func<string> operation, Action onSuccess)
    {
        if (_argbBusy)
            return;

        _argbBusy = true;
        NotifyArgbState();
        ShowBalloon(pending, ToolTipIcon.Info);

        ThreadPool.QueueUserWorkItem(_ =>
        {
            if (_exiting)
                return;
            bool ok = true;
            string message;
            try
            {
                message = operation();
            }
            catch (Exception ex)
            {
                ok = false;
                message = "Éclairage ARGB : " + ex.Message;
            }

            Post(() =>
            {
                _argbBusy = false;
                if (ok)
                {
                    try
                    {
                        onSuccess();
                        _argbRetryAfter = DateTime.MinValue;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        ok = false;
                        message = "Impossible d’enregistrer le réglage ARGB : " + ex.Message;
                        Program.WriteLog(message);
                        StartDiskLight();
                    }
                }
                else
                {
                    // Évite de réessayer toutes les 30 s et d'enchaîner les notifications.
                    _argbRetryAfter = DateTime.Now.AddMinutes(5);
                    // L'état précédent reste actif : ne laisse pas le voyant arrêté.
                    StartDiskLight();
                }

                NotifyArgbState();
                ShowBalloon(message, ok ? ToolTipIcon.Info : ToolTipIcon.Warning);
            });
        });
    }

    internal static readonly (string Name, Color Value)[] ArgbColorPresets =
    {
        ("Rouge", Color.FromArgb(255, 0, 0)),
        ("Orange", Color.FromArgb(255, 128, 0)),
        ("Ambre", Color.FromArgb(255, 191, 0)),
        ("Vert", Color.FromArgb(0, 255, 0)),
        ("Cyan", Color.FromArgb(0, 255, 255)),
        ("Bleu", Color.FromArgb(0, 0, 255)),
        ("Violet", Color.FromArgb(128, 0, 255)),
        ("Rose", Color.FromArgb(255, 0, 128)),
        ("Blanc", Color.FromArgb(255, 255, 255)),
    };

    // Ouvre la fenêtre de réglages de l'éclairage ARGB.
    internal void OpenArgbForm()
    {
        if (FocusOpenDialog<ArgbForm>())
            return;
        using var form = new ArgbForm(this);
        ShowDialogOnce(form);
    }

    internal void ChooseArgbColor()
    {
        Color initial = GetArgbGeneralColor(Program.LoadArgbColor()) ?? Color.Black;
        if (PickColor(initial) is Color color)
            ApplyArgbColor(color);
    }

    internal void ChooseArgbZoneColor(string zoneId)
    {
        int? current = ArgbLighting.EffectivePacked(Program.LoadArgbColor(), Program.LoadArgbZoneColors(), zoneId);
        if (PickColor(GetArgbGeneralColor(current) ?? Color.Black) is Color color)
            ApplyArgbZoneColor(zoneId, color);
    }

    private Color? PickColor(Color initial)
    {
        if (FocusOpenDialog<ColorPickerForm>())
            return null;

        using var dialog = new ColorPickerForm(initial);
        return ShowDialogOnce(dialog) == DialogResult.OK ? dialog.SelectedColor : null;
    }

    // Au démarrage : applique le choix mémorisé après le démarrage du matériel.
    // Après un changement de profil, la couleur est réappliquée même en mode « Allumé ».
    internal static bool ShouldReapplyArgbAtStartup(string mode, bool off, bool afterRestart) =>
        mode != "On" || off || afterRestart;

    private void ApplyArgbAtStartup()
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            Thread.Sleep(5000);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (_exiting)
                    return;
                string mode = Program.LoadArgbMode();
                bool shouldOff = mode == "Off" || (mode == "Auto" && Program.IsWithinArgbAutoWindow());
                bool currentlyOff = Program.LoadArgbOff();
                int? savedColor = Program.LoadArgbColor();
                var savedZones = Program.LoadArgbZoneColors();
                if (!shouldOff && !currentlyOff && savedColor is null && savedZones.Count == 0)
                    return;

                try
                {
                    if (shouldOff)
                    {
                        ArgbLighting.TurnOff();
                    }
                    else if (savedColor is int packed || savedZones.Count > 0)
                    {
                        // Réapplique la couleur choisie (et les couleurs de zones),
                        // même si un autre logiciel l'a changée.
                        ArgbLighting.ApplySaved();
                    }
                    else
                    {
                        ArgbLighting.TurnOn();
                    }

                    Post(() =>
                    {
                        _argbMode = mode;
                        _argbOff = shouldOff;
                        Program.SaveArgbOff(shouldOff);
                        if (!shouldOff)
                            StartDiskLight();
                        NotifyArgbState();
                    });
                    return;
                }
                catch (Exception ex)
                {
                    Program.WriteLog("ARGB (démarrage) : " + ex.Message);
                }

                Thread.Sleep(15000);
            }
        });
    }

    private void Toggle()
    {
        _lcd.Enabled = _toggle.Checked;
        SaveEnabled(_toggle.Checked);
        _tray.Icon = _toggle.Checked ? _iconOn : _iconOff;
        UpdateTrayText();
    }

    // Ouvre la fenêtre du diaporama : dossier, durée d'affichage et activation.
    internal void OpenSlideshowForm()
    {
        if (FocusOpenDialog<SlideshowForm>())
            return;
        using var form = new SlideshowForm(_slideshowFolder, _slideshowSeconds, _slideshowEnabled);
        if (ShowDialogOnce(form) != DialogResult.OK)
            return;
        ConfigureSlideshow(form.Folder, form.Seconds, form.SlideshowEnabled);
    }

    private void ConfigureSlideshow(string? folder, int seconds, bool enabled)
    {
        _slideshowFolder = string.IsNullOrWhiteSpace(folder) ? Program.DefaultSlideshowFolder : folder;
        _slideshowSeconds = Program.NormalizeSlideshowSeconds(seconds);
        Program.SaveSlideshowFolder(_slideshowFolder);
        Program.SaveSlideshowSeconds(_slideshowSeconds);

        if (!enabled)
        {
            StopSlideshow(true);
            ShowBalloon("Diaporama arrêté.", ToolTipIcon.Info);
            return;
        }

        string[] images = Program.ListSlideshowImages(_slideshowFolder);
        if (images.Length == 0)
        {
            StopSlideshow(true);
            ShowBalloon("Diaporama impossible : aucun fichier image dans ce dossier.",
                ToolTipIcon.Warning);
            return;
        }

        _slideshowEnabled = true;
        Program.SaveSlideshowEnabled(true);
        _slideshowIndex = 0;
        Program.SaveSlideshowIndex(0);
        _slideshowTimer.Interval = _slideshowSeconds * 1000;
        _slideshowTimer.Start();
        _slideshowItem.Checked = true;
        ShowNextSlide();
        ShowBalloon("Diaporama démarré : " + images.Length + (images.Length > 1 ? " images" : " image")
            + " toutes les " + _slideshowSeconds + " s.", ToolTipIcon.Info);
    }

    // Arrête le diaporama ; l'image choisie via le menu est alors réaffichée.
    private void StopSlideshow(bool restoreImage)
    {
        _slideshowTimer.Stop();
        _slideshowItem.Checked = false;
        if (!_slideshowEnabled)
            return;

        _slideshowEnabled = false;
        Program.SaveSlideshowEnabled(false);
        if (!restoreImage)
            return;

        try
        {
            _renderer.SetSource(Program.LoadPanelImage(_imagePath, Program.LoadImageCrop(_imagePath)));
        }
        catch (Exception ex)
        {
            Program.WriteLog("diaporama (retour à l'image) : " + ex.Message);
        }
    }

    // Affiche l'image suivante du dossier ; une image illisible est ignorée.
    private void ShowNextSlide()
    {
        if (!_slideshowEnabled)
            return;

        string[] images = Program.ListSlideshowImages(_slideshowFolder);
        if (images.Length == 0)
        {
            StopSlideshow(true);
            ShowBalloon("Diaporama arrêté : le dossier ne contient plus d'image.",
                ToolTipIcon.Warning);
            return;
        }

        int start = _slideshowIndex % images.Length;
        for (int attempt = 0; attempt < images.Length; attempt++)
        {
            int index = (start + attempt) % images.Length;
            string path = images[index];
            try
            {
                // Chaque image garde son propre cadrage mémorisé, sinon recadrage centré.
                _renderer.SetSource(Program.LoadPanelImage(path, Program.LoadImageCrop(path)));
                _slideshowIndex = (index + 1) % images.Length;
                Program.SaveSlideshowIndex(_slideshowIndex);
                return;
            }
            catch (Exception ex)
            {
                Program.WriteLog("diaporama (" + Path.GetFileName(path) + ") : " + ex.Message);
            }
        }

        StopSlideshow(true);
        ShowBalloon("Diaporama arrêté : aucune image lisible dans le dossier.",
            ToolTipIcon.Warning);
    }

    // Active ou désactive la touche F7 (cadre de capture 360 × 960).
    private void ToggleCaptureHotkey(bool enabled)
    {
        if (enabled)
        {
            if (!_hotkeyHook.Install())
            {
                _captureHotkeyEnabled = false;
                _captureItem.Checked = false;
                Program.SaveCaptureHotkeyEnabled(false);
                ShowBalloon("Impossible d'activer la capture F7.", ToolTipIcon.Warning);
                return;
            }

            _captureHotkeyEnabled = true;
            Program.SaveCaptureHotkeyEnabled(true);
            ShowBalloon("Capture activée : appuyez sur F7 pour placer le cadre 360 × 960.",
                ToolTipIcon.Info);
            return;
        }

        _hotkeyHook.Uninstall();
        _captureHotkeyEnabled = false;
        Program.SaveCaptureHotkeyEnabled(false);
        if (_captureFrame is { IsDisposed: false } frame)
            frame.Close();
        ShowBalloon("Capture F7 désactivée.", ToolTipIcon.Info);
    }

    // F7 : ouvre le cadre déplaçable, ou capture s'il est déjà affiché.
    private void HandleCaptureHotkey()
    {
        if (!_captureHotkeyEnabled)
            return;

        if (_captureFrame is { IsDisposed: false } open)
        {
            open.CaptureNow();
            return;
        }

        var frame = new CaptureFrameForm();
        frame.Captured += path =>
        {
            if (ReferenceEquals(_captureFrame, frame))
                _captureFrame = null;
            ShowBalloon("Capture enregistrée : " + Path.GetFileName(path), ToolTipIcon.Info);
        };
        frame.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_captureFrame, frame))
                _captureFrame = null;
        };
        _captureFrame = frame;
        frame.Show();
        frame.Activate();
    }

    // Pendant une partie, l'écran est rafraîchi beaucoup plus souvent (graphiques fluides),
    // puis la fréquence choisie est rétablie à la sortie du mode performance.
    private const double PerformanceIntervalSeconds = 0.1;
    private bool _lastPerformance;

    private void ApplyIntervals()
    {
        bool performance = Program.PerformanceLayout;
        _lastPerformance = performance;
        double seconds = performance
            ? Math.Min(_intervalSeconds, PerformanceIntervalSeconds)
            : _intervalSeconds;
        _lcd.SetInterval(seconds);
        _renderer.SetInterval(seconds);
    }

    // Ouvre la fenêtre de disposition : ordre, tableaux affichés, alignement et fréquence.
    private void EditLayout()
    {
        if (FocusOpenDialog<LayoutForm>())
            return;
        using var form = new LayoutForm(_renderer.PreviewLayout, _intervalSeconds,
            _screenRotation.Screens.ToArray());
        if (ShowDialogOnce(form) != DialogResult.OK)
            return;

        ScreenRotation.Screen[] screens = Program.SaveScreens(form.Screens);
        Program.PanelLayout desktop = screens[0].Layout;
        Program.PanelLayout? game = form.EditedGameLayout is { } edited
            ? Program.SaveGameLayout(edited) : Program.GameLayout;

        // L'écran 1 reste aussi lisible par les anciennes versions.
        Program.SavePanelOrder(desktop.Order);
        Program.PanelKind[] order = Program.LoadPanelOrder();
        Program.PublishLayout(order, desktop.Visible, desktop.AutoHeight, desktop.CpuCoresColumns, desktop.Alignment, () =>
        {
            _intervalSeconds = form.Interval;
            Program.PanelWidthPercent = desktop.WidthPercent;
            Program.PanelTransparency = desktop.Transparency;
            Program.GameLayout = game;
            _screenRotation.SetScreens(screens);
            _renderer.DesktopScreen = _screenRotation.Current;
            ApplyIntervals();
            _renderer.RemakeBase();
        });

        // Les valeurs normalisées sont relues après la publication atomique.
        Program.SaveVisiblePanels(Program.VisiblePanels);
        Program.SaveAutoHeightPanels(Program.AutoHeightPanels);
        Program.SaveCpuCoresColumns(Program.CpuCoresColumns);
        Program.SavePanelAlignment(Program.Alignment);
        Program.SavePanelWidthPercent(Program.PanelWidthPercent);
        Program.SavePanelTransparency(Program.PanelTransparency);
        Program.SaveRefreshInterval(_intervalSeconds);
        UpdateTrayText();
    }

    private bool ScreenRotationPaused => FpsSampler.GameActive || !_lcd.Enabled;

    private bool UpdateScreenRotation()
    {
        _screenRotation.Update(Environment.TickCount64, ScreenRotationPaused);
        Program.PanelLayout current = _screenRotation.Current;
        if (ReferenceEquals(_renderer.DesktopScreen, current))
            return false;
        _renderer.DesktopScreen = current;
        return true;
    }

    private static readonly string[] SleepLabels = { "Désactivée", "1 min", "10 min", "30 min", "1 h" };

    private static readonly int[] SleepMinuteOptions = { 0, 1, 10, 30, 60 };

    private static readonly string[] SleepTargetLabels = { "Écran du boîtier", "Écran de l'ordinateur", "Les deux" };

    private static readonly Program.SleepTarget[] SleepTargetOptions =
    {
        Program.SleepTarget.Case, Program.SleepTarget.Computer, Program.SleepTarget.Both,
    };

    private static readonly string[] SleepWindowLabels = { "24h sur 24h", "de 21h à 7h" };

    private static readonly Program.SleepWindow[] SleepWindowOptions =
    {
        Program.SleepWindow.Always, Program.SleepWindow.Night,
    };

    private void AddSleepSubMenu(TrayMenu menu)
    {
        var parent = menu.CreateItem("Mise en veille", TrayMenu.Symbol.Sleep);

        var delayParent = new ToolStripMenuItem("Délai");
        var delayItems = new ToolStripMenuItem[SleepLabels.Length];
        for (int i = 0; i < SleepLabels.Length; i++)
        {
            int index = i;
            var item = new ToolStripMenuItem(SleepLabels[index]);
            item.Click += (_, _) => ApplySleepChoice(index);
            delayParent.DropDownItems.Add(item);
            delayItems[index] = item;
        }
        _sleepDelayItems = delayItems;
        parent.DropDownItems.Add(delayParent);

        var targetParent = new ToolStripMenuItem("Écran concerné");
        var targetItems = new ToolStripMenuItem[SleepTargetLabels.Length];
        for (int i = 0; i < SleepTargetLabels.Length; i++)
        {
            int index = i;
            var item = new ToolStripMenuItem(SleepTargetLabels[index]);
            item.Click += (_, _) => ApplySleepTarget(index);
            targetItems[index] = item;
        }
        targetParent.DropDownItems.AddRange(targetItems.OrderBy(item => item.Text, MenuOrder).ToArray());
        _sleepTargetItems = targetItems;
        parent.DropDownItems.Add(targetParent);

        var windowParent = new ToolStripMenuItem("Plage horaire");
        var windowItems = new ToolStripMenuItem[SleepWindowLabels.Length];
        for (int i = 0; i < SleepWindowLabels.Length; i++)
        {
            int index = i;
            var item = new ToolStripMenuItem(SleepWindowLabels[index]);
            item.Click += (_, _) => ApplySleepWindow(index);
            windowParent.DropDownItems.Add(item);
            windowItems[index] = item;
        }
        _sleepWindowItems = windowItems;
        parent.DropDownItems.Add(windowParent);

        UpdateSleepChecks();
        menu.Items.Add(parent);
    }

    private static readonly int[] AlarmThresholdOptions = { 60, 65, 70, 75, 80, 85, 90, 95, 100 };

    private void AddAlarmSubMenu(TrayMenu menu)
    {
        var parent = menu.CreateItem("Alarme de surchauffe", TrayMenu.Symbol.Alarm);

        var alarmItem = new ToolStripMenuItem("Alarme activée")
        {
            CheckOnClick = true,
            Checked = _alarmEnabled,
        };
        alarmItem.Click += (_, _) => ApplyAlarmEnabled(alarmItem.Checked);
        parent.DropDownItems.Add(alarmItem);
        parent.DropDownItems.Add(new ToolStripSeparator());

        _alarmThresholdItems = AddAlarmThresholdMenu(parent, "Seuil CPU", _alarmCpu, 0);
        _alarmGpuItems = AddAlarmThresholdMenu(parent, "Seuil GPU", _alarmGpu, 1);
        _alarmSsdItems = AddAlarmThresholdMenu(parent, "Seuil SSD", _alarmSsd, 2);

        menu.Items.Add(parent);
    }

    private ToolStripMenuItem[] AddAlarmThresholdMenu(ToolStripMenuItem parent, string label,
        int current, int component)
    {
        var thresholdParent = new ToolStripMenuItem(label);
        var items = new ToolStripMenuItem[AlarmThresholdOptions.Length];
        for (int i = 0; i < AlarmThresholdOptions.Length; i++)
        {
            int value = AlarmThresholdOptions[i];
            var item = new ToolStripMenuItem(value + " °C")
            {
                Checked = value == current,
            };
            item.Click += (_, _) => ApplyAlarmThreshold(component, value);
            thresholdParent.DropDownItems.Add(item);
            items[i] = item;
        }

        parent.DropDownItems.Add(thresholdParent);
        return items;
    }

    private void ApplyAlarmEnabled(bool enabled)
    {
        _alarmEnabled = enabled;
        _lastOverheat = null;
        Program.SaveAlarmEnabled(enabled);
        ThermalInfo.ConfigureAlarm(_alarmEnabled, _alarmCpu, _alarmGpu, _alarmSsd);

        ShowBalloon(enabled
            ? "Alarme de surchauffe activée (CPU " + _alarmCpu + " °C, GPU " + _alarmGpu
                + " °C, SSD " + _alarmSsd + " °C)."
            : "Alarme de surchauffe désactivée.", ToolTipIcon.Info);
        UpdateTrayText();
    }

    private void ApplyAlarmThreshold(int component, int value)
    {
        switch (component)
        {
            case 0:
                _alarmCpu = value;
                break;
            case 1:
                _alarmGpu = value;
                break;
            default:
                _alarmSsd = value;
                break;
        }

        _lastOverheat = null;
        Program.SaveAlarmThresholds(_alarmCpu, _alarmGpu, _alarmSsd);
        ThermalInfo.ConfigureAlarm(_alarmEnabled, _alarmCpu, _alarmGpu, _alarmSsd);
        CheckAlarmThresholdItems(_alarmThresholdItems, _alarmCpu);
        CheckAlarmThresholdItems(_alarmGpuItems, _alarmGpu);
        CheckAlarmThresholdItems(_alarmSsdItems, _alarmSsd);

        string name = component switch { 0 => "CPU", 1 => "GPU", _ => "SSD" };
        ShowBalloon("Alarme " + name + " : " + value + " °C", ToolTipIcon.Info);
        UpdateTrayText();
    }

    private static void CheckAlarmThresholdItems(ToolStripMenuItem[]? items, int value)
    {
        if (items is null)
            return;
        for (int i = 0; i < items.Length; i++)
            items[i].Checked = AlarmThresholdOptions[i] == value;
    }

    private void ApplySleepChoice(int index)
    {
        _sleepMinutes = SleepMinuteOptions[index];
        Program.SaveSleepMinutes(_sleepMinutes);
        UpdateSleepChecks();
        UpdateTrayText();
        ShowBalloon("Veille : " + SleepLabels[index], ToolTipIcon.Info);
    }

    private void ApplySleepTarget(int index)
    {
        _sleepTarget = SleepTargetOptions[index];
        Program.SaveSleepTarget(_sleepTarget);
        UpdateSleepChecks();
        UpdateTrayText();
        ShowBalloon("Veille : " + SleepTargetLabels[index], ToolTipIcon.Info);
    }

    private void ApplySleepWindow(int index)
    {
        _sleepWindow = SleepWindowOptions[index];
        Program.SaveSleepWindow(_sleepWindow);
        UpdateSleepChecks();
        UpdateTrayText();
        ShowBalloon("Veille : " + SleepWindowLabels[index], ToolTipIcon.Info);
    }

    private void AddThemeSubMenu(TrayMenu menu)
    {
        var parent = menu.CreateItem("Thème", TrayMenu.Symbol.Theme);
        var subs = new ToolStripMenuItem[Theme.All.Length];

        for (int i = 0; i < Theme.All.Length; i++)
        {
            Theme theme = Theme.All[i];
            var sub = new ToolStripMenuItem(theme.Name) { Checked = Theme.Current == theme };
            sub.Click += (_, _) => ApplyTheme(theme);
            subs[i] = sub;
        }

        parent.DropDownItems.AddRange(subs.OrderBy(item => item.Text, MenuOrder).ToArray());
        _themeSubItems = subs;
        menu.Items.Add(parent);
    }

    private void ApplyTheme(Theme theme)
    {
        // Une trame utilise les pinceaux partagés de Ui sous ce même verrou.
        // Le changement attend la fin de la trame avant de les recréer.
        lock (Program.LayoutGate)
        {
            Theme.Current = theme;
            Program.SaveThemeName(theme.Name);
            _renderer.RemakeBase();
        }

        if (_themeSubItems is not null)
        {
            for (int i = 0; i < _themeSubItems.Length; i++)
                _themeSubItems[i].Checked = Theme.All[i] == theme;
        }

        ShowBalloon("Thème : " + theme.Name, ToolTipIcon.Info);
    }

    // Sous-menu des profils : un clic charge le profil, « Nouveau profil… »
    // crée un profil personnalisé avec les réglages d'origine.
    private ToolStripMenuItem AddProfileSubMenu(TrayMenu menu)
    {
        var parent = menu.CreateItem("Profils", TrayMenu.Symbol.Profile);
        parent.DropDownOpening += (_, _) => RebuildProfileMenu(parent);
        menu.Items.Add(parent);
        RebuildProfileMenu(parent);
        return parent;
    }

    private ToolStripMenuItem CreateChromeMenu(TrayMenu root)
    {
        var chrome = root.CreateItem("Chrome", TrayMenu.Symbol.Chrome);
        var clear = new ToolStripMenuItem("Effacer l’historique à la fermeture");
        var status = new ToolStripMenuItem { Enabled = false };
        chrome.DropDownItems.AddRange(new ToolStripItem[] { clear, status });
        chrome.DropDownOpening += (_, _) => Refresh();
        clear.Click += (_, _) =>
        {
            try
            {
                ChromeHistoryPolicy.State state = ChromeHistoryPolicy.Read();
                if (state.ConfiguredByEcranLcd)
                {
                    ChromeHistoryPolicy.SetEnabled(false);
                    ShowBalloon("Règle d’effacement d’EcranLCD désactivée. Recharge les règles dans chrome://policy.",
                        ToolTipIcon.Info);
                }
                else if (state.CanEnable && Ui.ShowMessage(
                    "Chrome effacera tout l’historique local des profils Chrome de ce compte Windows à la fermeture, "
                    + "y compris les visites précédentes. L’effacement ne peut pas être annulé.\n\n"
                    + "Les favoris, cookies, mots de passe et téléchargements ne sont pas effacés par cette règle.\n\n"
                    + "Activer l’effacement automatique ?", "Historique Chrome",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, defaultToCancel: true) == DialogResult.Yes)
                {
                    ChromeHistoryPolicy.SetEnabled(true);
                    ShowBalloon("Règle enregistrée. Recharge les règles dans chrome://policy avant de fermer Chrome.",
                        ToolTipIcon.Info);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException
                or InvalidOperationException)
            {
                Program.WriteLog("Historique Chrome (changement) : " + ex.Message);
                ShowBalloon("Impossible de modifier la règle d’effacement de Chrome.", ToolTipIcon.Warning);
            }
            Refresh();
        };
        return chrome;

        void Refresh()
        {
            try
            {
                ChromeHistoryPolicy.State state = ChromeHistoryPolicy.Read();
                clear.Enabled = state.ConfiguredByEcranLcd || state.CanEnable;
                clear.Checked = state.ConfiguredByEcranLcd;
                status.Text = state.DeletionBlocked ? "Effacement interdit par une règle Chrome."
                    : state.ManagedElsewhere ? "Une autre règle Chrome gère déjà l’effacement."
                    : state.ConfiguredByEcranLcd ? "Règle enregistrée · état dans chrome://policy"
                    : "";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Program.WriteLog("Historique Chrome (lecture) : " + ex.Message);
                clear.Enabled = clear.Checked = false;
                status.Text = "Impossible de lire les règles de Chrome.";
            }
            status.Visible = status.Text.Length > 0;
        }
    }

    private ToolStripMenuItem CreateGlideMenu(TrayMenu root)
    {
        var glide = root.CreateItem("Glide", TrayMenu.Symbol.Cursor);
        var status = new ToolStripMenuItem { Enabled = false };
        var start = new ToolStripMenuItem("Démarrer Glide", null, (_, _) =>
        {
            try
            {
                if (!GlideIntegration.Start())
                    ShowBalloon("Glide n’a pas démarré. Lance-le depuis le menu Démarrer.", ToolTipIcon.Warning);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException
                or COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
            {
                Program.WriteLog("Glide (démarrage) : " + ex.Message);
                ShowBalloon("Impossible de démarrer Glide.", ToolTipIcon.Warning);
            }
        });
        ToolStripMenuItem cursor = Item("Curseur animé", GlideIntegration.Command.ToggleCursor);
        ToolStripMenuItem increase = Item("Agrandir (+25 %)", GlideIntegration.Command.IncreaseSize);
        ToolStripMenuItem decrease = Item("Réduire (−25 %)", GlideIntegration.Command.DecreaseSize);
        ToolStripMenuItem focus = Item("Minuteur de concentration", GlideIntegration.Command.ToggleFocus);
        ToolStripMenuItem panel = Item("Ouvrir le panneau Glide…", GlideIntegration.Command.OpenPanel);
        glide.DropDownItems.AddRange([status, start, cursor, increase, decrease, focus, panel]);
        glide.DropDownOpening += (_, _) => Refresh();
        return glide;

        ToolStripMenuItem Item(string title, GlideIntegration.Command command) => new(title, null, (_, _) =>
        {
            try
            {
                if (!GlideIntegration.Send(command))
                    ShowBalloon("Commande non transmise. Vérifie que Glide est en cours d’exécution.", ToolTipIcon.Warning);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Program.WriteLog("Glide : " + ex.Message);
                ShowBalloon("Impossible de communiquer avec Glide.", ToolTipIcon.Warning);
            }
        });

        void Refresh()
        {
            GlideIntegration.Status current;
            try
            {
                current = GlideIntegration.Read();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Program.WriteLog("Glide (état) : " + ex.Message);
                current = default;
            }
            bool running = current.Availability == GlideIntegration.Availability.Running;
            status.Text = current.Availability switch
            {
                GlideIntegration.Availability.Running => current.Settings.Size is int size
                    ? $"Taille actuelle : {size} %" : "Glide actif",
                GlideIntegration.Availability.Unsupported => "Version non prise en charge (Glide 1.3.0 à 1.3.5).",
                GlideIntegration.Availability.Stopped => "Glide est arrêté.",
                _ => "Glide est introuvable.",
            };
            start.Visible = current.Availability == GlideIntegration.Availability.Stopped;
            cursor.Enabled = focus.Enabled = panel.Enabled = running;
            increase.Enabled = running && current.Settings.Size is not 300;
            decrease.Enabled = running && current.Settings.Size is not 50;
            cursor.Checked = current.Settings.CursorEnabled == true;
            focus.Checked = current.FocusRemaining > TimeSpan.Zero;
            focus.Text = focus.Checked
                ? $"Arrêter le minuteur ({current.FocusRemaining:h\\:mm\\:ss})"
                : current.Settings.FocusMinutes is int minutes
                    ? $"Lancer le minuteur ({minutes} min)" : "Lancer le minuteur";
        }
    }

    private ToolStripMenuItem CreatePowerModeMenu(TrayMenu root)
    {
        var menu = root.CreateItem("Mode d’alimentation", TrayMenu.Symbol.Power);
        (Guid Scheme, string Label)[] modes =
        [
            (PowerSchemes.Balanced, "Utilisation normale"),
            (PowerSchemes.HighPerformance, "Haute performance"),
            (PowerSchemes.PowerSaver, "Économie d’énergie"),
        ];
        var items = new Dictionary<Guid, ToolStripMenuItem>();
        foreach (var (scheme, label) in modes)
        {
            var item = new ToolStripMenuItem(label, null, (_, _) =>
            {
                try
                {
                    PowerSchemes.SetActive(scheme);
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    Program.WriteLog("Mode d’alimentation (changement) : " + ex.Message);
                    ShowBalloon("Impossible d’activer le mode « " + label + " ».", ToolTipIcon.Warning);
                }
            });
            items.Add(scheme, item);
            menu.DropDownItems.Add(item);
        }

        menu.DropDownOpening += (_, _) =>
        {
            try
            {
                HashSet<Guid> available = PowerSchemes.ReadAvailable();
                Guid active = PowerSchemes.ReadActive();
                foreach (var (scheme, item) in items)
                {
                    item.Enabled = available.Contains(scheme);
                    item.Checked = active == scheme;
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                Program.WriteLog("Mode d’alimentation (lecture) : " + ex.Message);
                foreach (ToolStripMenuItem item in items.Values)
                {
                    item.Enabled = false;
                    item.Checked = false;
                }
            }
        };
        return menu;
    }

    private void SetProfileEditing(bool enabled)
    {
        foreach (ToolStripMenuItem item in _profileSettingsItems)
            item.Enabled = enabled;
    }

    private void RebuildProfileMenu(ToolStripMenuItem parent)
    {
        parent.DropDownItems.Clear();
        string current = Program.LoadProfileName();
        bool canEdit = !Program.IsDefaultProfile(current);
        foreach (string name in Program.ListProfiles().OrderBy(name => name, MenuOrder))
        {
            string profile = name;
            string label = Program.IsDefaultProfile(profile) ? profile + " (lecture seule)" : profile;
            var item = new ToolStripMenuItem(label)
            {
                Checked = string.Equals(profile, current, StringComparison.OrdinalIgnoreCase),
            };
            item.Click += (_, _) => SwitchProfile(profile);
            parent.DropDownItems.Add(item);
        }

        parent.DropDownItems.Add(new ToolStripSeparator());
        parent.DropDownItems.Add(new ToolStripMenuItem("Nouveau profil…",
            null, (_, _) => CreateProfile()));
        parent.DropDownItems.Add(new ToolStripMenuItem("Enregistrer le profil en cours…",
            null, (_, _) => SaveCurrentProfile())
        {
            Enabled = canEdit
        });
        parent.DropDownItems.Add(new ToolStripMenuItem("Renommer le profil en cours…",
            null, (_, _) => RenameCurrentProfile())
        {
            Enabled = canEdit
        });
        parent.DropDownItems.Add(new ToolStripMenuItem("Dupliquer le profil en cours…",
            null, (_, _) => CreateProfile(duplicateCurrent: true)));
        parent.DropDownItems.Add(new ToolStripMenuItem("Supprimer le profil en cours…",
            null, (_, _) => DeleteCurrentProfile())
        {
            Enabled = canEdit
        });
        parent.DropDownItems.Add(new ToolStripSeparator());
        parent.DropDownItems.Add(new ToolStripMenuItem("Exporter la sauvegarde…",
            null, (_, _) => ExportProfileBackup()));
        parent.DropDownItems.Add(new ToolStripMenuItem("Importer la sauvegarde…",
            null, (_, _) => ImportProfileBackup()));
        parent.DropDownItems.Add(new ToolStripSeparator());
        parent.DropDownItems.Add(new ToolStripMenuItem("Réinitialiser les paramètres par défaut…",
            null, (_, _) => ResetAllSettings()));
    }

    private void ExportProfileBackup()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Exporter la sauvegarde EcranLCD",
            InitialDirectory = AppContext.BaseDirectory,
            FileName = Program.BackupFileName,
            Filter = "Sauvegarde JSON (*.json)|*.json",
            DefaultExt = "json",
        };
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            Program.ExportProfileBackup(dialog.FileName);
            ShowBalloon("Sauvegarde exportée : " + dialog.FileName, ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            Program.WriteLog("sauvegarde (exportation) : " + ex.Message);
            ShowBalloon("Impossible d’exporter la sauvegarde : " + ex.Message, ToolTipIcon.Warning);
        }
    }

    private void ImportProfileBackup()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Importer la sauvegarde EcranLCD",
            InitialDirectory = AppContext.BaseDirectory,
            Filter = "Sauvegarde JSON (*.json)|*.json",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog() != DialogResult.OK
            || Ui.ShowMessage("Les profils portant le même nom seront remplacés. Les autres seront conservés.\n\n"
                + "EcranLCD restaurera le profil actif et l’option de démarrage avec Windows, puis redémarrera.",
                "Importer la sauvegarde", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            return;

        try
        {
            Program.ImportProfileBackup(dialog.FileName);
            RestartApplication();
        }
        catch (Exception ex)
        {
            Program.WriteLog("sauvegarde (importation) : " + ex.Message);
            Ui.ShowMessage("Impossible d’importer la sauvegarde :\n" + ex.Message,
                "Importer la sauvegarde", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SaveCurrentProfile()
    {
        string current = Program.LoadProfileName();
        try
        {
            Program.SnapshotActiveToProfile(current);
            ShowBalloon("Profil « " + current + " » enregistré.", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            Program.WriteLog("profil (enregistrement) : " + ex.Message);
            ShowBalloon("Impossible d'enregistrer le profil : " + ex.Message, ToolTipIcon.Warning);
        }
    }

    private void RenameCurrentProfile()
    {
        if (FocusOpenDialog<ProfileNameForm>())
            return;
        using var form = new ProfileNameForm(Program.LoadProfileName(), rename: true);
        if (ShowDialogOnce(form) != DialogResult.OK)
            return;

        try
        {
            Program.RenameCurrentProfile(form.ProfileName);
            UpdateTrayText();
            ShowBalloon("Profil renommé en « " + form.ProfileName + " ».", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            Program.WriteLog("profil (renommage) : " + ex.Message);
            ShowBalloon("Impossible de renommer le profil : " + ex.Message, ToolTipIcon.Warning);
        }
    }

    private void CreateProfile(bool duplicateCurrent = false)
    {
        if (FocusOpenDialog<ProfileNameForm>())
            return;
        string current = Program.LoadProfileName();
        using var form = new ProfileNameForm(duplicateCurrent ? current : null);
        if (ShowDialogOnce(form) != DialogResult.OK)
            return;

        string name = form.ProfileName;
        try
        {
            bool exists = Program.ProfileExists(name)
                || string.Equals(name, current, StringComparison.OrdinalIgnoreCase);
            string settings = duplicateCurrent ? "les réglages du profil en cours" : "les réglages par défaut";
            if (exists
                && Ui.ShowMessage("Le profil « " + name + " » existe déjà.\n"
                    + "Le remplacer par " + settings + " ?", "EcranLCD",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            Program.CreateAndActivateProfile(name, duplicateCurrent: duplicateCurrent);
            RestartApplication();
        }
        catch (Exception ex)
        {
            Program.WriteLog("profil (création) : " + ex.Message);
            string action = duplicateCurrent ? "dupliquer" : "créer";
            ShowBalloon("Impossible de " + action + " le profil : " + ex.Message, ToolTipIcon.Warning);
        }
    }

    private void SwitchProfile(string name)
    {
        string current = Program.LoadProfileName();
        try
        {
            if (!Program.IsDefaultProfile(name)
                && string.Equals(name, current, StringComparison.OrdinalIgnoreCase))
            {
                Program.SnapshotActiveToProfile(current);
                ShowBalloon("Profil « " + current + " » enregistré.", ToolTipIcon.Info);
                return;
            }

            if (!Program.ProfileExists(name))
            {
                ShowBalloon("Profil introuvable : " + name, ToolTipIcon.Warning);
                return;
            }

            Program.SnapshotActiveToProfile(current);
            if (!Program.LoadProfileIntoActive(name, activate: true))
            {
                ShowBalloon("Impossible de charger le profil « " + name + " ».", ToolTipIcon.Warning);
                return;
            }

            RestartApplication();
        }
        catch (Exception ex)
        {
            Program.WriteLog("profil (changement) : " + ex.Message);
            ShowBalloon("Impossible de changer de profil : " + ex.Message, ToolTipIcon.Warning);
        }
    }

    private void DeleteCurrentProfile()
    {
        string current = Program.LoadProfileName();
        if (Program.IsDefaultProfile(current))
        {
            ShowBalloon("Le profil « Par défaut » ne peut pas être supprimé.", ToolTipIcon.Info);
            return;
        }

        if (Ui.ShowMessage("Supprimer le profil « " + current + " » ?", "EcranLCD",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            Program.DeleteProfile(current);
            Program.ResetSettingsToDefaults();
            RestartApplication();
        }
        catch (Exception ex)
        {
            Program.WriteLog("profil (suppression) : " + ex.Message);
            ShowBalloon("Impossible de supprimer le profil : " + ex.Message, ToolTipIcon.Warning);
        }
    }

    // Réinitialise les réglages actifs, puis relance avec les valeurs d'origine.
    private void ResetAllSettings()
    {
        if (Ui.ShowMessage(
                "Réinitialiser tous les réglages ?\n\n"
                + "Les profils enregistrés sont conservés. L'application redémarrera avec "
                + "les paramètres d'origine : image defaut.png, thème Classique, éclairage ARGB rouge, "
                + "tableaux et options par défaut.",
                "EcranLCD", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            _slideshowTimer.Stop();
            Program.ResetSettingsToDefaults();
            RestartApplication();
        }
        catch (Exception ex)
        {
            Program.WriteLog("profil (réinitialisation) : " + ex.Message);
            ShowBalloon("Impossible de réinitialiser les réglages : " + ex.Message,
                ToolTipIcon.Warning);
        }
    }

    private void RestartApplication() => Shutdown(restart: true);

    private async void Shutdown(bool restart = false)
    {
        if (_exiting)
            return;
        _exiting = true;
        _idle.Stop();
        _slideshowTimer.Stop();
        _argbTimer?.Stop();
        _taskbarMonitorTimer.Stop();
        _hoverTimer.Stop();
        FpsSampler.StopCapture();
        foreach (Form dialog in _openDialogs.Values.ToArray())
            dialog.Close();
        if (_tray.ContextMenuStrip is { } menu)
            menu.Enabled = false;

        Task<bool> restoration = _renderer.StopForShutdown();
        if (await Task.WhenAny(restoration, Task.Delay(Program.ThreadJoinTimeout)) != restoration)
            ShowBalloon("Fermeture en attente : le pilote doit rendre la main au refroidissement.", ToolTipIcon.Warning);
        if (!await restoration)
        {
            Program.WriteLog("Refroidissement : retour en automatique non confirmé à la fermeture.");
            Ui.ShowMessage("Le retour du refroidissement en automatique n’a pas pu être confirmé.\n"
                + "Vérifiez les consignes dans le contrôleur du matériel.", "EcranLCD",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        if (restart)
        {
            try
            {
                string exe = Environment.ProcessPath
                    ?? throw new InvalidOperationException("Chemin de l'application introuvable.");
                using Process? child = Process.Start(CreateProfileRestartInfo(exe, _portName, _quality));
            }
            catch (Exception ex)
            {
                Program.WriteLog("profil (redémarrage) : " + ex.Message);
                Ui.ShowMessage("Le profil est enregistré, mais le redémarrage automatique a échoué :\n"
                    + ex.Message + "\nRedémarrez EcranLCD pour l'appliquer.", "EcranLCD",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        ExitThread();
    }

    // Windows peut arrêter le processus dès le retour de cette méthode : le
    // refroidissement passe donc en premier, sans message ni attente asynchrone.
    private void EndSession()
    {
        _exiting = true;
        if (!SessionEndWindow.WaitForRestoration(_renderer.StopForShutdown(), Program.ThreadJoinTimeout))
            Program.WriteLog("Refroidissement : retour en automatique non confirmé à la fin de session.");
        ExitThread();
    }

    internal static ProcessStartInfo CreateProfileRestartInfo(string exe, string? portName, int quality)
    {
        var start = new ProcessStartInfo
        {
            FileName = exe,
            UseShellExecute = false,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        start.ArgumentList.Add("--after-restart");
        if (!string.IsNullOrEmpty(portName))
        {
            start.ArgumentList.Add("--port");
            start.ArgumentList.Add(portName);
        }
        start.ArgumentList.Add("--quality");
        start.ArgumentList.Add(quality.ToString(CultureInfo.InvariantCulture));
        return start;
    }

    private void UpdateSleepChecks()
    {
        if (_sleepDelayItems is not null)
        {
            for (int i = 0; i < _sleepDelayItems.Length; i++)
                _sleepDelayItems[i].Checked = _sleepMinutes == SleepMinuteOptions[i];
        }

        if (_sleepTargetItems is not null)
        {
            for (int i = 0; i < _sleepTargetItems.Length; i++)
                _sleepTargetItems[i].Checked = _sleepTarget == SleepTargetOptions[i];
        }

        if (_sleepWindowItems is not null)
        {
            for (int i = 0; i < _sleepWindowItems.Length; i++)
                _sleepWindowItems[i].Checked = _sleepWindow == SleepWindowOptions[i];
        }
    }

    // Met à jour le récapitulatif affiché au survol (et masque l'infobulle native).
    private void UpdateTrayText()
    {
        // L'infobulle native est remplacée par le récapitulatif affiché au survol.
        _tray.Text = string.Empty;
        if (_hoverForm.Visible)
            _hoverLabel.Text = BuildSummary();
    }

    // Récapitulatif de tous les réglages, affiché au survol de l'icône.
    private string BuildSummary()
    {
        string state = _caseOff ? "en veille" : _toggle.Checked ? "activé" : "désactivé";
        Program.PanelLayout layout = Program.ResolveLayout(Program.PerformanceLayout, _screenRotation.Current);
        string[] shown = layout.Order.Where(kind => (layout.Visible & kind) != 0)
            .Select(LayoutEditor.Label).ToArray();
        string panels = shown.Length == 0 ? "aucun" : string.Join(", ", shown);

        string sleep;
        if (_sleepMinutes > 0)
        {
            int delay = Math.Max(0, Array.IndexOf(SleepMinuteOptions, _sleepMinutes));
            int target = Math.Max(0, Array.IndexOf(SleepTargetOptions, _sleepTarget));
            string window = SleepWindowLabels[_sleepWindow == Program.SleepWindow.Night ? 1 : 0];
            sleep = SleepLabels[delay] + " · " + SleepTargetLabels[target] + " · " + window;
        }
        else
        {
            sleep = "désactivée";
        }

        string rgb = _argbMode switch
        {
            "Off" => "éteint",
            "Auto" => "auto (21 h – 7 h)",
            _ => "allumé",
        };

        var lines = new List<string>
        {
            Row("Profil", Program.LoadProfileName()),
            Row("Écran LCD", state),
            Row("Image", Path.GetFileName(_imagePath)),
            Row("Diaporama", _slideshowEnabled
                ? "toutes les " + _slideshowSeconds + " s"
                : "désactivé"),
            Row("Fréquence", _intervalSeconds.ToString("0.##", CultureInfo.CurrentCulture) + " s"),
            Row("Alignement", layout.Alignment == Program.PanelAlignment.Bottom ? "en bas" : "en haut"),
            Row("Tableaux", panels),
            Row("Veille", sleep),
            Row("Alarme", _alarmEnabled
                ? (_alarmCpu == _alarmGpu && _alarmGpu == _alarmSsd
                    ? _alarmCpu + " °C"
                    : "CPU " + _alarmCpu + " · GPU " + _alarmGpu + " · SSD " + _alarmSsd)
                : "désactivée"),
            Row("Thème", Theme.Current.Name),
            Row("RGB", rgb),
            Row("Mode jeu", Program.PerformanceMode ? "performance" : "normal"),
            Row("Démarrage", Program.IsStartupInstalled() ? "avec Windows" : "manuel"),
        };
        return string.Join(Environment.NewLine, lines);
    }

    private static string Row(string label, string value) => label.PadRight(11) + " " + value;

    private void CheckHover()
    {
        if (!_hoverArmed)
            return;

        Point position = Cursor.Position;
        if (Math.Abs(position.X - _hoverAnchor.X) > 40 || Math.Abs(position.Y - _hoverAnchor.Y) > 40)
        {
            HideHover();
            return;
        }

        if (!_hoverForm.Visible && (DateTime.Now - _hoverSince).TotalMilliseconds >= 550)
            ShowHover(position);
    }

    private void ShowHover(Point position)
    {
        _hoverLabel.Text = BuildSummary();
        _hoverForm.PerformLayout();

        Size size = _hoverForm.Size;
        Rectangle area = Screen.FromPoint(position).WorkingArea;
        int x = Math.Clamp(position.X - size.Width / 2, area.Left + 4, Math.Max(area.Left + 4, area.Right - size.Width - 4));
        int y = position.Y - size.Height - 16;
        if (y < area.Top + 4)
            y = position.Y + 24;

        _hoverForm.Location = new Point(x, y);
        _hoverForm.Show();
    }

    private void HideHover()
    {
        _hoverArmed = false;
        _hoverForm.Hide();
    }

    // Petite fenêtre sans bord, sans activation ni entrée dans la barre des tâches.
    private sealed class HoverForm : Form
    {
        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                parameters.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return parameters;
            }
        }
    }

    private Program.SleepStatus CurrentSleepStatus() =>
        Program.BuildSleepStatus(_sleepMinutes, _sleepTarget, _sleepWindow, _caseOff || _monitorOff);

    // Appelé chaque seconde : met en veille le(s) écran(s) choisi(s) après le délai d'inactivité.
    private void CheckIdle()
    {
        long now = Environment.TickCount64;
        ApplyPendingCoolingSpeeds();
        foreach (CoolingControl channel in CoolingHardware.Channels.OrderBy(channel => channel.Label, MenuOrder))
        {
            if (channel.TakeWarning() is string warning)
            {
                if (channel.Current.ManualSpeed is null)
                    SaveCoolingSpeed(channel, null);
                ShowBalloon(warning, ToolTipIcon.Warning);
            }
        }
        ThermalInfo.HealthSnapshot health = ThermalInfo.GetHealth(now);
        CheckOverheat(health, now);
        UpdateTemperatureIcons(health.Tray);

        // Une surchauffe prime sur la mise en veille.
        bool alarm = health.Overheat is not null;

        bool inWindow = Program.IsWithinSleepWindow(_sleepWindow);
        if (inWindow != _inSleepWindow)
        {
            _inSleepWindow = inWindow;
            UpdateTrayText();
        }

        bool timeout = false;
        if (_sleepMinutes > 0 && inWindow)
        {
            uint idle = Program.GetIdleMilliseconds();
            timeout = idle >= (uint)(_sleepMinutes * 60_000);
        }

        bool caseWanted = timeout && !alarm && (_sleepTarget & Program.SleepTarget.Case) != 0;
        if (caseWanted != _caseOff)
        {
            _caseOff = caseWanted;
            if (caseWanted)
                SleepCase();
            else
                WakeCase();
        }

        bool monitorWanted = timeout && !alarm && (_sleepTarget & Program.SleepTarget.Computer) != 0;
        if (monitorWanted)
        {
            if (!_monitorOff)
            {
                _monitorOff = true;
                Program.TurnOffMonitor();
            }
        }
        else
        {
            _monitorOff = false;
        }

        // FPS du jeu au premier plan (démarre la capture au premier jeu plein écran).
        FpsSampler.Sample(_ignoredGameApplications);
        bool screenChanged = UpdateScreenRotation();
        if (FpsSampler.ConsumeError() is string fpsError)
            ShowBalloon(fpsError, ToolTipIcon.Warning);

        ProcessSampler.Sample();

        // Entrée ou sortie du mode performance : ajuste la cadence de rafraîchissement.
        if (Program.PerformanceLayout != _lastPerformance)
        {
            ApplyIntervals();
            screenChanged = true;
        }
        if (screenChanged)
            UpdateTrayText();
    }

    private void UpdateTemperatureIcons(ThermalInfo.TrayTemperatures temperatures)
    {
        _cpuTray.Update(temperatures.CpuPackage);
        _gpuTray.Update(temperatures.RadeonCore);
    }

    private void EditGameExclusions()
    {
        if (FocusOpenDialog<GameExclusionsForm>())
            return;
        using var form = new GameExclusionsForm(_ignoredGameApplications);
        if (ShowDialogOnce(form) != DialogResult.OK)
            return;
        try
        {
            _ignoredGameApplications = GameDetection.SaveIgnoredApplications(form.Applications);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("mode jeu (applications ignorées) : " + ex.Message);
            ShowBalloon("Impossible d’enregistrer les applications ignorées.", ToolTipIcon.Warning);
        }
    }

    private void ToggleTaskbarMonitor(ToolStripMenuItem item)
    {
        try
        {
            TaskbarMonitorSettings.SaveVisible(item.Checked);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            item.Checked = !item.Checked;
            Program.WriteLog("Bandeau système (réglage) : " + ex.Message);
            ShowBalloon("Impossible d’enregistrer le réglage du bandeau système.", ToolTipIcon.Warning);
            return;
        }

        SetTaskbarMonitorVisible(item.Checked);
    }

    private void ChooseTaskbarFont()
    {
        if (FocusOpenDialog<TaskbarFontForm>())
            return;
        using var form = new TaskbarFontForm(TaskbarMonitorSettings.LoadFont());
        if (ShowDialogOnce(form) != DialogResult.OK)
            return;

        try
        {
            TaskbarMonitorSettings.SaveFont(form.Selection);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (police) : " + ex.Message);
            ShowBalloon("Impossible d’enregistrer la police du bandeau.", ToolTipIcon.Warning);
            return;
        }

        _taskbarMonitor?.SetFont(form.Selection);
    }

    private void ChooseTaskbarLayout()
    {
        if (FocusOpenDialog<TaskbarLayoutForm>())
            return;
        using var form = new TaskbarLayoutForm(TaskbarMonitorSettings.LoadDisplay(),
            TaskbarMonitorSettings.LoadFont(), () => _renderer.TaskbarSnapshot);
        if (ShowDialogOnce(form) != DialogResult.OK)
            return;

        try
        {
            TaskbarMonitorSettings.SaveDisplay(form.Selection);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Bandeau système (disposition) : " + ex.Message);
            ShowBalloon("Impossible d’enregistrer la disposition du bandeau.", ToolTipIcon.Warning);
            return;
        }

        if (_taskbarMonitor is not null)
        {
            _renderer.TaskbarDisplay = form.Selection;
            _taskbarMonitor.SetDisplay(form.Selection);
        }
    }

    private void SetTaskbarMonitorVisible(bool visible)
    {
        if (visible)
        {
            TaskbarDisplaySettings display = TaskbarMonitorSettings.LoadDisplay();
            _taskbarMonitor ??= new TaskbarMonitorForm(TaskbarMonitorSettings.LoadFont(), display);
            _renderer.TaskbarDisplay = display;
            _taskbarMonitor.UpdateDisplay(_renderer.TaskbarSnapshot, Environment.TickCount64);
        }
        else
        {
            _renderer.TaskbarDisplay = null;
            _taskbarMonitor?.Dispose();
            _taskbarMonitor = null;
        }
    }

    private ToolStripMenuItem AddCoolingSubMenu(TrayMenu menu)
    {
        var cooling = menu.CreateItem("Refroidissement", TrayMenu.Symbol.Cooling);
        foreach (CoolingControl channel in CoolingHardware.Channels)
        {
            var item = new ToolStripMenuItem(channel.Label);
            var automatic = new ToolStripMenuItem("Automatique", null, (_, _) =>
            {
                SaveCoolingSpeed(channel, null);
                channel.Request(null);
            });
            var manual = new ToolStripMenuItem("Vitesse manuelle…", null, (_, _) => ChooseCoolingSpeed(channel));
            var message = new ToolStripMenuItem { Enabled = false };
            item.DropDownItems.AddRange(new ToolStripItem[] { automatic, manual, message });

            void Refresh()
            {
                CoolingControl.Status status = channel.Current;
                string rpm = status.Rpm is float rpmValue && float.IsFinite(rpmValue)
                    ? $" · {rpmValue:0} tr/min" : "";
                string duty = status.Duty is float dutyValue && float.IsFinite(dutyValue)
                    ? $" · {dutyValue:0} %" : "";
                item.Text = channel.Label + rpm + duty;
                automatic.Checked = status.ManualSpeed is null;
                manual.Checked = status.ManualSpeed is not null;
                manual.Enabled = status.UnavailableReason is null;
                string? detail = status.UnavailableReason;
                if (detail is null && status.ManualSpeed is int speed)
                    detail = status.Confirmed ? $"Consigne : {speed} %" : $"Vérification de la consigne : {speed} %";
                message.Visible = detail is not null;
                message.Text = detail ?? "";
            }

            cooling.DropDownOpening += (_, _) => Refresh();
            item.DropDownOpening += (_, _) => Refresh();
            cooling.DropDownItems.Add(item);
        }
        menu.Items.Add(cooling);
        return cooling;
    }

    private void ChooseCoolingSpeed(CoolingControl channel)
    {
        CoolingControl.Status status = channel.Current;
        if (status.UnavailableReason is string reason)
        {
            ShowBalloon(reason, ToolTipIcon.Warning);
            return;
        }
        if (FocusOpenDialog<CoolingSpeedForm>())
            return;

        using var form = new CoolingSpeedForm(channel.Label, status);
        if (ShowDialogOnce(form) == DialogResult.OK)
        {
            SaveCoolingSpeed(channel, form.Speed);
            channel.Request(form.Speed);
        }
    }

    private ThermalInfo.OverheatInfo? _lastOverheat;
    private readonly long _thermalWatchStartedAt = Environment.TickCount64;
    private bool _thermalWarningShown;
    private const long ThermalWarningGraceMs = 10_000;

    // Prévient (une fois par épisode) quand un composant surchauffe.
    private void CheckOverheat(ThermalInfo.HealthSnapshot health, long now)
    {
        if (!_alarmEnabled || !health.IsUnavailable)
            _thermalWarningShown = false;
        else if (!_thermalWarningShown && now - _thermalWatchStartedAt >= ThermalWarningGraceMs)
        {
            _thermalWarningShown = true;
            const string message = "Capteurs thermiques indisponibles : l’alarme de surchauffe est inactive.";
            Program.WriteLog(message);
            ShowBalloon(message, ToolTipIcon.Warning);
        }

        ThermalInfo.OverheatInfo? current = health.Overheat;
        if (current is null)
        {
            _lastOverheat = null;
            return;
        }

        if (_lastOverheat is null || _lastOverheat.Component != current.Component)
        {
            Program.WriteLog("SURCHAUFFE " + current.Component + " : "
                + current.Temperature.ToString("0", CultureInfo.InvariantCulture) + " °C");
            ShowBalloon("SURCHAUFFE " + current.Component + " : "
                    + current.Temperature.ToString("0", CultureInfo.InvariantCulture) + " °C"
                    + Environment.NewLine + "Éteignez l'ordinateur.",
                ToolTipIcon.Error);

            // L'alarme prime sur la veille : on rallume l'écran du boîtier et du PC.
            if (_caseOff)
            {
                _caseOff = false;
                WakeCase();
            }

            if (_monitorOff)
            {
                _monitorOff = false;
                Program.TurnOnMonitor();
            }
        }

        _lastOverheat = current;
    }

    // Vérifie que les règles de blocage réseau existent ; les crée au besoin
    // (une demande d'élévation a lieu la première fois).
    private void EnsureFirewallRules()
    {
        string? exe = Environment.ProcessPath;
        if (exe is null)
            return;

        bool? present = FirewallBlock.RulesPresent(exe);
        if (present == true)
            return;
        if (present is null)
        {
            const string message = "pare-feu : état des règles impossible à vérifier.";
            Program.WriteLog(message);
            Post(() => ShowBalloon(message, ToolTipIcon.Warning));
            return;
        }

        try
        {
            if (FirewallBlock.IsElevated())
            {
                FirewallBlock.CreateRules(exe);
            }
            else
            {
                // Relance une copie élevée de l'application uniquement pour créer les règles.
                var info = new ProcessStartInfo(exe, "--firewall-rules")
                {
                    UseShellExecute = true,
                    Verb = "runas",
                };
                using Process? child = Process.Start(info);
                if (child is null)
                    throw new InvalidOperationException("Impossible de lancer la création des règles.");
                if (!child.WaitForExit(120_000))
                {
                    try
                    {
                        child.Kill();
                    }
                    catch
                    {
                        // déjà terminé
                    }
                    throw new InvalidOperationException("La création des règles de pare-feu a expiré.");
                }
                if (child.ExitCode != 0)
                    throw new InvalidOperationException("La création des règles de pare-feu a échoué (code "
                        + child.ExitCode + ").");
            }

            if (FirewallBlock.RulesPresent(exe) != true)
                throw new InvalidOperationException(
                    "Les règles de pare-feu ne bloquent pas effectivement l'application.");
            Program.WriteLog("pare-feu : règles de blocage vérifiées.");
        }
        catch (Exception ex)
        {
            Program.WriteLog("pare-feu : " + ex.Message);
            Post(() => ShowBalloon("Règles de blocage réseau non créées : " + ex.Message,
                ToolTipIcon.Warning));
        }
    }

    private void SleepCase()
    {
        _lcd.Enabled = false;
        _tray.Icon = _iconOff;
        UpdateTrayText();
    }

    private void WakeCase()
    {
        _lcd.Enabled = _toggle.Checked;
        _tray.Icon = _toggle.Checked ? _iconOn : _iconOff;
        UpdateTrayText();
        if (_toggle.Checked)
            _renderer.RemakeBase();
    }

    // Ouvre une boîte de dialogue Windows standard pour choisir une image.
    private void ChooseImage()
    {
        string? folder = Path.GetDirectoryName(_imagePath);
        using var dialog = new OpenFileDialog
        {
            Title = "Choisir l'image de l'écran LCD",
            Filter = "Toutes les images (*.png;*.jpg;*.jpeg;*.bmp;*.gif)"
                + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
                + "|Images PNG (*.png)|*.png"
                + "|Images JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg"
                + "|Tous les fichiers|*.*",
            CheckFileExists = true,
            InitialDirectory = Directory.Exists(folder)
                ? folder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        };

        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        ImageCrop? crop = null;
        try
        {
            using var source = Image.FromFile(dialog.FileName);
            if (source.Width != Program.PanelWidth || source.Height != Program.PanelHeight)
            {
                if (FocusOpenDialog<CropForm>())
                    return;
                using var framing = new CropForm(source, Program.LoadImageCrop(dialog.FileName));
                if (ShowDialogOnce(framing) != DialogResult.OK)
                    return;
                crop = framing.Crop;
            }
        }
        catch (Exception ex)
        {
            Ui.ShowMessage("Cette image ne peut pas être ouverte :\n" + ex.Message, "EcranLCD",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Bitmap replacement;
        try
        {
            replacement = Program.LoadPanelImage(dialog.FileName, crop);
        }
        catch (Exception ex)
        {
            Ui.ShowMessage("Cette image ne peut pas être ouverte :\n" + ex.Message, "EcranLCD",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _renderer.SetSource(replacement);
        StopSlideshow(false);

        _imagePath = dialog.FileName;
        Program.SaveImagePath(_imagePath);
        Program.SaveImageCrop(_imagePath, crop);
        ShowBalloon("Image affichée : " + Path.GetFileName(_imagePath), ToolTipIcon.Info);
    }

    private void OnLcdError(string message)
    {
        Program.WriteLog("LCD : " + message);
        void Show() => ShowBalloon(message, ToolTipIcon.Warning);
        if (_sync is null)
            Show();
        else
            _sync.Post(_ => Show(), null);
    }

    private void ShowBalloon(string message, ToolTipIcon icon)
    {
        _tray.BalloonTipTitle = "EcranLCD";
        _tray.BalloonTipText = message;
        _tray.BalloonTipIcon = icon;
        _tray.ShowBalloonTip(4000);
    }

    private static bool LoadEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(Program.SettingsKeyPath);
        return key?.GetValue("Enabled") is int value ? value != 0 : true;
    }

    private static void SaveEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(Program.SettingsKeyPath);
        key.SetValue("Enabled", enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    protected override void ExitThreadCore()
    {
        _exiting = true;
        FpsSampler.StopCapture();

        try
        {
            Program.SnapshotActiveProfileOnExit();
        }
        catch (Exception ex)
        {
            Program.WriteLog("profil (sortie) : " + ex.Message);
        }

        StopDiskLight(!_argbOff);
        _hotkeyHook.Dispose();
        _captureFrame?.Close();
        _slideshowTimer.Stop();
        _slideshowTimer.Dispose();
        _idle.Stop();
        _idle.Dispose();
        _taskbarMonitorTimer.Stop();
        _taskbarMonitorTimer.Dispose();
        _argbTimer?.Stop();
        _argbTimer?.Dispose();
        _hoverTimer.Stop();
        _hoverTimer.Dispose();
        _hoverForm.Dispose();
        _tray.Visible = false;
        _taskbarMonitor?.Dispose();
        _cpuTray.Dispose();
        _gpuTray.Dispose();
        _tray.ContextMenuStrip?.Dispose();
        _renderer.Dispose();
        _lcd.Dispose();
        _tray.Dispose();
        _marshal.Dispose();
        _sessionEnd.Dispose();
        _iconOn.Dispose();
        _iconOff.Dispose();
        base.ExitThreadCore();
    }
}

// Fenêtre de disposition : liste à cocher et aperçu, alignement, fréquence,
// largeur et transparence réunis, avec refus des dispositions qui débordent.
internal sealed class LayoutForm : Form
{
    private readonly LayoutPane[] _screens;
    private readonly LayoutPane _game;
    private readonly Program.PanelLayout _initialGame;

    public LayoutForm(Func<Program.PanelLayout, Bitmap?> preview, double interval,
        ScreenRotation.Screen[]? screens = null)
    {
        Interval = interval;
        Text = "Disposition des écrans";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(24, 24, 28);
        ClientSize = new Size(760, 800);
        ForeColor = Ui.TextColor;

        screens ??= Program.DefaultScreens(Program.DesktopLayout);
        if (screens.Length != ScreenRotation.ScreenCount)
            throw new ArgumentException("Il faut exactement trois écrans.", nameof(screens));

        var tabs = new TabControl { Dock = DockStyle.Fill };
        _screens = screens.Select(screen => new LayoutPane(screen.Layout, preview, interval,
            gaming: false, screenOptions: true, screen.Enabled, screen.Seconds)
        {
            Dock = DockStyle.Fill,
        }).ToArray();
        for (int i = 0; i < _screens.Length; i++)
        {
            var tab = new TabPage($"Écran {i + 1}");
            tab.Controls.Add(_screens[i]);
            tabs.TabPages.Add(tab);
        }

        var screenMembership = new ScreenMembership();
        screenMembership.Register(_screens.Select(pane => pane.Editor).ToArray());

        var gameTab = new TabPage("En jeu");
        _game = new LayoutPane(Program.ResolveLayout(playing: true), preview, interval, gaming: true)
        {
            Dock = DockStyle.Fill,
        };
        _initialGame = _game.Draft;
        gameTab.Controls.Add(_game);
        tabs.TabPages.Add(gameTab);

        var validate = Ui.DialogButton("Valider", DialogResult.OK, new Size(90, 30));
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        var reset = Ui.DialogButton("Réinitialiser", DialogResult.None, new Size(110, 30));
        reset.Click += (_, _) =>
        {
            LayoutPane current = tabs.SelectedIndex < _screens.Length
                ? _screens[tabs.SelectedIndex] : _game;
            current.ResetTables();
        };

        void UpdateValidate()
        {
            bool anyEnabled = _screens.Any(pane => pane.ScreenEnabled);
            bool desktopFits = true;
            for (int i = 0; i < _screens.Length; i++)
            {
                LayoutPane pane = _screens[i];
                bool fits = pane.Fits;
                tabs.TabPages[i].Text = $"Écran {i + 1}" + (fits ? "" : " (déborde)");
                // Quand aucun écran n'est coché, la rotation affiche le premier.
                if (pane.ScreenEnabled || (!anyEnabled && i == 0))
                    desktopFits &= fits;
            }
            bool gameFits = _game.Fits;
            gameTab.Text = gameFits ? "En jeu" : "En jeu (déborde)";
            validate.Enabled = desktopFits && gameFits;
        }

        foreach (LayoutPane pane in _screens)
        {
            pane.Changed += (_, _) => UpdateValidate();
            pane.IntervalChanged += value =>
            {
                Interval = value;
                foreach (LayoutPane screen in _screens)
                    screen.SetInterval(value);
            };
        }
        _game.Changed += (_, _) => UpdateValidate();
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8, 7, 8, 7),
            BackColor = Color.FromArgb(32, 32, 38),
        };
        buttons.Controls.Add(validate);
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(reset);
        AcceptButton = validate;
        CancelButton = cancel;
        var tabSpacing = new Panel
        {
            Dock = DockStyle.Top,
            Height = 10,
            BackColor = Color.FromArgb(24, 24, 28),
        };
        var leftSpacing = new Panel
        {
            Dock = DockStyle.Left,
            Width = 10,
            BackColor = Color.FromArgb(24, 24, 28),
        };
        var rightSpacing = new Panel
        {
            Dock = DockStyle.Right,
            Width = 10,
            BackColor = Color.FromArgb(24, 24, 28),
        };
        Controls.Add(tabs);
        Controls.Add(tabSpacing);
        Controls.Add(leftSpacing);
        Controls.Add(rightSpacing);
        Controls.Add(buttons);
        UpdateValidate();
        tabs.SelectedIndexChanged += (_, _) =>
        {
            UpdateValidate();
            PerformLayout();
            LayoutPane selected = tabs.SelectedIndex < _screens.Length
                ? _screens[tabs.SelectedIndex] : _game;
            selected.MatchPreviewSizes();
        };
    }

    internal ScreenRotation.Screen[] Screens => _screens.Select(pane => pane.Screen).ToArray();

    internal Program.PanelLayout? EditedGameLayout
    {
        get
        {
            Program.PanelLayout draft = _game.Draft;
            bool unchanged = draft.Order.SequenceEqual(_initialGame.Order)
                && (draft with { Order = _initialGame.Order }) == _initialGame;
            return unchanged ? null : draft;
        }
    }

    internal double Interval { get; private set; }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        MatchPreviewSizes();
        Activate();
    }

    private void MatchPreviewSizes()
    {
        foreach (LayoutPane pane in _screens)
            pane.MatchPreviewSizes();
        _game.MatchPreviewSizes();
    }

}

internal sealed class LayoutPane : Panel
{
    private static readonly double[] IntervalValues = { 0.25, 0.5, 1.0 };
    private static readonly string[] IntervalLabels = { "0,25 s", "0,5 s", "1 s" };
    private const int PreviewMargin = 10;
    private const int SliderStep = 10;

    private readonly LayoutEditor _editor;
    private readonly Panel _previewArea;
    private readonly Panel _previewHost;
    private readonly Label _previewTitle;
    private readonly LivePreview _livePreview;
    private Size? _matchedPreviewSize;
    private readonly FlowLayoutPanel _settings;
    private readonly FlowLayoutPanel _widthSettings;
    private readonly Label _cpuCoresLabel;
    private readonly ComboBox _cpuCoresCombo;
    private readonly bool _gaming;
    private readonly Button _alignmentButton;
    private readonly Button _intervalButton;
    private Program.PanelAlignment _alignment;
    private double _interval;
    private int _cpuCoresColumns;
    private int _panelWidthPercent;
    private int _panelTransparency;
    private readonly CheckBox? _screenEnabled;
    private readonly NumericUpDown? _screenSeconds;

    internal event EventHandler? Changed;
    internal event Action<double>? IntervalChanged;

    internal LayoutPane(Program.PanelLayout layout, Func<Program.PanelLayout, Bitmap?> preview,
        double interval, bool gaming, bool screenOptions = false, bool enabled = true,
        int seconds = ScreenRotation.DefaultSeconds)
    {
        BackColor = Color.FromArgb(24, 24, 28);
        _gaming = gaming;
        _alignment = layout.Alignment;
        _interval = interval;
        _cpuCoresColumns = layout.CpuCoresColumns;
        _panelWidthPercent = layout.WidthPercent;
        _panelTransparency = layout.Transparency;

        _editor = new LayoutEditor(layout, gaming) { Dock = DockStyle.Fill };

        var previewTitle = new Label
        {
            Text = gaming ? "Aperçu en jeu · FPS mesurés pendant la partie" : "Aperçu en direct",
            Dock = DockStyle.Bottom,
            Height = 20,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(170, 170, 180),
            Font = new Font("Segoe UI", 8f),
        };
        var previewArea = new Panel
        {
            Dock = DockStyle.Right,
            Width = 300,
            BackColor = Color.FromArgb(14, 14, 18),
        };
        var previewHost = new Panel
        {
            Width = 300,
            Padding = Padding.Empty,
            BackColor = Color.FromArgb(14, 14, 18),
        };
        _previewArea = previewArea;
        _previewHost = previewHost;
        _previewArea.Resize += (_, _) => PositionPreview();
        Controls.Add(_previewHost);
        var livePreview = new LivePreview(() => Draft, preview) { Dock = DockStyle.Fill };
        livePreview.SetUpdateInterval(gaming ? 250 : (int)Math.Round(_interval * 1000));
        _editor.Changed += (_, _) =>
        {
            Changed?.Invoke(this, EventArgs.Empty);
            livePreview.RefreshNow();
        };
        previewHost.Controls.Add(livePreview);
        previewHost.Controls.Add(previewTitle);

        _alignmentButton = SettingButton();
        _alignmentButton.Click += (_, _) =>
        {
            _alignment = _alignment == Program.PanelAlignment.Top
                ? Program.PanelAlignment.Bottom
                : Program.PanelAlignment.Top;
            _editor.Alignment = _alignment;
            _editor.Invalidate();
            UpdateSettingTexts();
            Changed?.Invoke(this, EventArgs.Empty);
            livePreview.RefreshNow();
        };
        _intervalButton = SettingButton();
        _intervalButton.Click += (_, _) =>
        {
            int index = Math.Max(0, Array.IndexOf(IntervalValues, _interval));
            IntervalChanged?.Invoke(IntervalValues[(index + 1) % IntervalValues.Length]);
        };

        var settings = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 4),
            BackColor = Color.FromArgb(24, 24, 28),
        };
        _settings = settings;
        _settings.Resize += (_, _) => CenterSettings();
        settings.Controls.Add(_alignmentButton);
        _intervalButton.Visible = !gaming;
        settings.Controls.Add(_intervalButton);

        // Choix de la disposition du tableau « Processeurs logiques ».
        int coreCount = Math.Max(1, Environment.ProcessorCount);
        var cpuCoresLabel = new Label
        {
            Text = "Processeurs logiques :",
            AutoSize = true,
            ForeColor = Color.FromArgb(170, 170, 180),
            Font = new Font("Segoe UI", 8.5f),
            Margin = new Padding(0, 8, 2, 0),
        };
        _cpuCoresLabel = cpuCoresLabel;
        var cpuCoresCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(32, 32, 38),
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font("Segoe UI", 8.5f),
            Width = 170,
            Height = 21,
            Margin = new Padding(2, 4, 12, 3),
        };
        _cpuCoresCombo = cpuCoresCombo;
        cpuCoresCombo.Items.Add("1 colonne × " + coreCount + " lignes");
        cpuCoresCombo.Items.Add("2 colonnes × " + ((coreCount + 1) / 2) + " lignes");
        cpuCoresCombo.SelectedIndex = _cpuCoresColumns == Program.MaxCpuCoresColumns ? 1 : 0;
        // La hauteur WinForms de la liste inclut deux pixels de bordure.
        _alignmentButton.Height = Math.Max(1, cpuCoresCombo.Height - 2);
        _intervalButton.Height = Math.Max(1, cpuCoresCombo.Height - 2);
        cpuCoresCombo.SelectedIndexChanged += (_, _) =>
        {
            _cpuCoresColumns = cpuCoresCombo.SelectedIndex == 1
                ? Program.MaxCpuCoresColumns
                : Program.MinCpuCoresColumns;
            FitComboWidth();
            Changed?.Invoke(this, EventArgs.Empty);
            livePreview.RefreshNow();
        };
        settings.Controls.Add(cpuCoresLabel);
        settings.Controls.Add(cpuCoresCombo);
        UpdateSettingTexts();
        FitComboWidth();

        var widthSettings = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            WrapContents = false,
            Padding = new Padding(10, 2, 10, 2),
            BackColor = Color.FromArgb(24, 24, 28),
        };
        _widthSettings = widthSettings;
        var widthLabel = new Label
        {
            Text = "Largeur",
            AutoSize = true,
            ForeColor = Color.FromArgb(170, 170, 180),
            Font = new Font("Segoe UI", 8.5f),
            Margin = new Padding(0, 12, 8, 0),
        };
        var widthSlider = new TrackBar
        {
            Width = 140,
            Minimum = Program.MinPanelWidthPercent,
            Maximum = Program.MaxPanelWidthPercent,
            Value = _panelWidthPercent,
            TickFrequency = SliderStep,
            SmallChange = SliderStep,
            LargeChange = SliderStep,
            Margin = new Padding(0, 0, 8, 0),
            AccessibleName = "Largeur des tableaux en pourcentage",
        };
        var widthValue = new Label
        {
            Text = WidthLabel(),
            AutoSize = true,
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font("Segoe UI", 8.5f),
            Margin = new Padding(0, 12, 0, 0),
        };
        widthSlider.ValueChanged += (_, _) =>
        {
            int steppedValue = SnapToStep(widthSlider);
            if (widthSlider.Value != steppedValue)
            {
                widthSlider.Value = steppedValue;
                return;
            }
            _panelWidthPercent = steppedValue;
            widthValue.Text = WidthLabel();
            Changed?.Invoke(this, EventArgs.Empty);
            livePreview.RefreshNow();
        };
        widthSettings.Controls.Add(widthLabel);
        widthSettings.Controls.Add(widthSlider);
        widthSettings.Controls.Add(widthValue);

        var transparencyLabel = new Label
        {
            Text = "Transparence des tableaux :",
            AutoSize = true,
            ForeColor = Color.FromArgb(170, 170, 180),
            Font = new Font("Segoe UI", 8.5f),
            Margin = new Padding(0, 12, 8, 0),
        };
        var transparencySlider = new TrackBar
        {
            Width = 140,
            Minimum = Program.MinPanelTransparency,
            Maximum = Program.MaxPanelTransparency,
            Value = _panelTransparency,
            TickFrequency = SliderStep,
            SmallChange = SliderStep,
            LargeChange = SliderStep,
            Margin = new Padding(0, 0, 8, 0),
            AccessibleName = "Transparence des tableaux en pourcentage",
        };
        var transparencyValue = new Label
        {
            Text = _panelTransparency + " %",
            AutoSize = true,
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font("Segoe UI", 8.5f),
            Margin = new Padding(0, 12, 0, 0),
        };
        transparencySlider.ValueChanged += (_, _) =>
        {
            int steppedValue = SnapToStep(transparencySlider);
            if (transparencySlider.Value != steppedValue)
            {
                transparencySlider.Value = steppedValue;
                return;
            }
            _panelTransparency = steppedValue;
            transparencyValue.Text = _panelTransparency + " %";
            Changed?.Invoke(this, EventArgs.Empty);
            livePreview.RefreshNow();
        };
        widthSettings.Controls.Add(transparencyLabel);
        widthSettings.Controls.Add(transparencySlider);
        widthSettings.Controls.Add(transparencyValue);

        FlowLayoutPanel? options = null;
        if (screenOptions)
        {
            options = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 38,
                WrapContents = false,
                Padding = new Padding(10, 5, 10, 2),
                BackColor = Color.FromArgb(32, 32, 38),
            };
            _screenEnabled = new CheckBox
            {
                Text = "Activer cet écran",
                Checked = enabled,
                AutoSize = true,
                ForeColor = Color.FromArgb(220, 220, 228),
                Font = new Font("Segoe UI", 8.5f),
                Margin = new Padding(0, 3, 24, 0),
                AccessibleName = "Activer cet écran",
            };
            var durationLabel = new Label
            {
                Text = "Durée :",
                AutoSize = true,
                ForeColor = Color.FromArgb(170, 170, 180),
                Font = new Font("Segoe UI", 8.5f),
                Margin = new Padding(0, 5, 4, 0),
            };
            _screenSeconds = new NumericUpDown
            {
                Minimum = ScreenRotation.MinSeconds,
                Maximum = ScreenRotation.MaxSeconds,
                Value = Math.Clamp(seconds, ScreenRotation.MinSeconds, ScreenRotation.MaxSeconds),
                Width = 65,
                Enabled = enabled,
                AccessibleName = "Durée de l’écran en secondes",
            };
            var secondsLabel = new Label
            {
                Text = "s",
                AutoSize = true,
                ForeColor = Color.FromArgb(170, 170, 180),
                Font = new Font("Segoe UI", 8.5f),
                Margin = new Padding(4, 5, 0, 0),
            };
            _screenEnabled.CheckedChanged += (_, _) =>
            {
                _screenSeconds.Enabled = _screenEnabled.Checked;
                Changed?.Invoke(this, EventArgs.Empty);
            };
            _screenSeconds.ValueChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
            options.Controls.Add(_screenEnabled);
            options.Controls.Add(durationLabel);
            options.Controls.Add(_screenSeconds);
            options.Controls.Add(secondsLabel);
        }

        _previewTitle = previewTitle;
        _livePreview = livePreview;

        var settingsSpacing = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 10,
            BackColor = Color.FromArgb(24, 24, 28),
        };
        Controls.Add(_editor);
        Controls.Add(previewArea);
        Controls.Add(widthSettings);
        Controls.Add(settings);
        if (options is not null)
            Controls.Add(options);
        Controls.Add(settingsSpacing);
    }

    internal LayoutEditor Editor => _editor;

    internal Program.PanelLayout Draft => new(_editor.Order, _editor.VisiblePanels, _editor.AutoHeightPanels,
        _cpuCoresColumns, _alignment, _panelWidthPercent, _panelTransparency);

    internal void SetPreviewWidth(int width)
    {
        _previewArea.Width = width;
        _previewHost.Width = Math.Max(1, width - 2 * PreviewMargin);
        PositionPreview();
    }

    private void PositionPreview()
    {
        if (_previewArea is null || _previewHost is null || _widthSettings is null
            || _editor.Width <= 0 || ClientSize.Width <= 0)
            return;

        int leftBoundary = _editor.Left + (int)Math.Round(_editor.ScreenRight);
        int centerX = (leftBoundary + ClientSize.Width) / 2;
        if (_matchedPreviewSize is Size matchedSize && _previewTitle is not null && _editor.Height > 0)
        {
            int contentHeight = matchedSize.Height + _previewTitle.Height + 2 * PreviewMargin;
            int areaHeight = Math.Min(_editor.Height, contentHeight);
            int top = _editor.Top + (int)Math.Round(_editor.ScreenTop) - PreviewMargin;
            _previewArea.Dock = DockStyle.None;
            _previewArea.SetBounds(centerX - _previewArea.Width / 2, top, _previewArea.Width, areaHeight);
            _previewHost.SetBounds(centerX - _previewHost.Width / 2, top, _previewHost.Width, areaHeight);
        }
        else
        {
            _previewHost.Height = _previewArea.Height;
            _previewHost.Location = new Point(centerX - _previewHost.Width / 2, _previewArea.Top);
        }
        if (_editor.Height > 0)
            _editor.SetNoteTopBetween(_previewHost.Bottom, _widthSettings.Top);
        _previewArea.BringToFront();
        _previewHost.BringToFront();
    }

    internal void MatchPreviewSizes()
    {
        if (_editor.Width <= 0 || _livePreview.Width <= 0 || _livePreview.Height <= 0)
            return;
        if (_matchedPreviewSize is Size matchedSize)
        {
            _livePreview.SetImageSize(matchedSize);
            _editor.FreezeScreenBounds();
            _editor.AlignScreenWithFirstRow();
            CenterLivePreviewBetweenFrames();
            CenterSettings();
            return;
        }

        var size = new Size(178, 474);
        _matchedPreviewSize = size;
        _editor.SetFixedScreenSize(size);
        _livePreview.SetImageSize(size);

        int areaWidth = size.Width + 2 * PreviewMargin;
        SetPreviewWidth(areaWidth);
        _editor.FreezeScreenBounds();
        _editor.AlignScreenWithFirstRow();
        CenterLivePreviewBetweenFrames();
        CenterSettings();
    }

    private void CenterLivePreviewBetweenFrames()
    {
        if (ClientSize.Width <= 0 || _editor.Width <= 0)
            return;

        _previewArea.Width = _previewHost.Width + 2 * PreviewMargin;
        PerformLayout();
        PositionPreview();
    }

    internal bool ScreenEnabled => _screenEnabled?.Checked ?? true;

    internal ScreenRotation.Screen Screen => new(Draft, ScreenEnabled,
        (int)(_screenSeconds?.Value ?? ScreenRotation.DefaultSeconds));

    internal void SetInterval(double interval)
    {
        _interval = interval;
        _livePreview.SetUpdateInterval((int)Math.Round(interval * 1000));
        UpdateSettingTexts();
    }

    internal bool Fits => _editor.Fits;
    internal void ResetTables() => _editor.Reset();

    private static int SnapToStep(TrackBar slider)
    {
        int minimum = slider.Minimum;
        int stepped = minimum + ((slider.Value - minimum + SliderStep / 2) / SliderStep) * SliderStep;
        return Math.Clamp(stepped, minimum, slider.Maximum);
    }

    private string WidthLabel() => _panelWidthPercent + " %";

    private static Button SettingButton() => new()
    {
        AutoSize = false,
        Size = new Size(180, 21),
        FlatStyle = FlatStyle.Flat,
        UseVisualStyleBackColor = false,
        ForeColor = Color.FromArgb(220, 220, 228),
        BackColor = Color.FromArgb(32, 32, 38),
        Font = new Font("Segoe UI", 8f),
        Margin = new Padding(0, 3, 12, 3),
        Padding = new Padding(8, 0, 8, 0),
        TextAlign = ContentAlignment.MiddleCenter,
    };

    private void UpdateSettingTexts()
    {
        _alignmentButton.Text = "Alignement : "
            + (_alignment == Program.PanelAlignment.Bottom ? "en bas" : "en haut");
        FitButtonWidth(_alignmentButton);
        int index = Math.Max(0, Array.IndexOf(IntervalValues, _interval));
        _intervalButton.Text = "Fréquence de rafraîchissement : " + IntervalLabels[index];
        FitButtonWidth(_intervalButton);
        CenterSettings();
    }

    private static void FitButtonWidth(Button button)
    {
        int textWidth = TextRenderer.MeasureText(button.Text, button.Font).Width;
        button.Width = textWidth + button.Padding.Horizontal + 12;
    }

    private void FitComboWidth()
    {
        string text = _cpuCoresCombo.SelectedItem?.ToString() ?? string.Empty;
        int textWidth = TextRenderer.MeasureText(text, _cpuCoresCombo.Font).Width;
        _cpuCoresCombo.Width = textWidth + 40;
        CenterSettings();
    }

    internal void CenterSettings()
    {
        if (_settings is null || _cpuCoresLabel is null || _cpuCoresCombo is null)
            return;

        int contentWidth = OuterWidth(_alignmentButton)
            + (_gaming ? 0 : OuterWidth(_intervalButton))
            + OuterWidth(_cpuCoresLabel) + OuterWidth(_cpuCoresCombo);
        int spacing = Math.Max(0, (_settings.ClientSize.Width - contentWidth) / 2);
        int marginBias = (_cpuCoresCombo.Margin.Right - _alignmentButton.Margin.Left) / 2;
        int leftSpacing = Math.Max(0, spacing + marginBias);
        int rightSpacing = Math.Max(0, spacing - marginBias);
        _settings.Padding = new Padding(leftSpacing, 4, rightSpacing, 4);
    }

    private static int OuterWidth(Control control) => control.Width + control.Margin.Horizontal;
}

// Éditeur de disposition : liste à cocher de tous les tableaux à gauche, aperçu à
// l'échelle de l'écran à droite (seuls les tableaux cochés y figurent, déplaçables).
internal sealed class LayoutEditor : Control
{
    private const int MarginPx = 10;
    private const int ListWidth = 190;
    private const int RowHeight = 20;
    private const int AutoZoneWidth = 58;

    private readonly List<Program.PanelKind> _order = new();
    private readonly HashSet<Program.PanelKind> _enabled = new();
    private readonly HashSet<Program.PanelKind> _autoHeight = new();
    private readonly bool _gaming;
    private ScreenMembership? _membership;
    private int _dragIndex = -1;
    private int _driveCount = -1;
    private float _scale = 1f;
    private RectangleF _screen;
    private Size? _fixedScreenSize;
    private RectangleF? _fixedScreenBounds;
    private int? _noteTop;

    internal float ScreenRight => _screen.Right;
    internal float ScreenTop => _screen.Top;

    public event EventHandler? Changed;

    public LayoutEditor() : this(Program.DesktopLayout, gaming: false)
    {
    }

    internal LayoutEditor(Program.PanelLayout layout, bool gaming)
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(18, 18, 22);
        Cursor = Cursors.Hand;
        _gaming = gaming;
        Alignment = layout.Alignment;
        SetTables(layout.Order, layout.Visible, layout.AutoHeight);
    }

    private void SetTables(IEnumerable<Program.PanelKind> order, Program.PanelKind visible, Program.PanelKind autoHeight)
    {
        _order.Clear();
        _enabled.Clear();
        _autoHeight.Clear();
        var choices = _gaming ? order : order.Where(kind =>
            kind != Program.PanelKind.Performance && kind != Program.PanelKind.Fps);
        _order.AddRange(choices.OrderByDescending(kind => (visible & kind) != 0));

        foreach (Program.PanelKind kind in _order)
        {
            if ((visible & kind) != 0)
                _enabled.Add(kind);
            if (Program.IsAutoHeightPanel(kind) && (autoHeight & kind) != 0)
                _autoHeight.Add(kind);
        }
    }

    public Program.PanelKind[] Order => _order.ToArray();

    public Program.PanelKind VisiblePanels =>
        _enabled.Aggregate(Program.PanelKind.None, (set, kind) => set | kind);

    public Program.PanelKind AutoHeightPanels =>
        _autoHeight.Aggregate(Program.PanelKind.None, (set, kind) => set | kind);

    // Alignement de la pile dans l'aperçu (mis à jour par la fenêtre).
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Program.PanelAlignment Alignment { get; set; }

    // Vrai si la disposition tient dans l'écran (horloge élastique comprise).
    public bool Fits
    {
        get
        {
            using Graphics g = CreateGraphics();
            return FitsWith(g);
        }
    }

    public void Reset()
    {
        SetTables(_gaming ? Program.DefaultGamePanelOrder : Program.EditablePanelOrder,
            _gaming ? Program.DefaultGamePanels : Program.DefaultVisiblePanels, Program.DefaultAutoHeightPanels);
        _dragIndex = -1;
        _membership?.Refresh();
        Changed?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    private int Drives
    {
        get
        {
            if (_driveCount < 0)
                _driveCount = Program.ReadDrives().Length;
            return _driveCount;
        }
    }

    // Hauteurs effectives de chaque entrée (0 pour les tableaux masqués), horloge
    // élastique comprise - même règle que l'application.
    private float[] Heights(Graphics g)
    {
        var heights = Program.ComputeHeights(Order, VisiblePanels, AutoHeightPanels, g, Drives);
        return _order.Select(kind => heights.GetValueOrDefault(kind)).ToArray();
    }

    private bool FitsWith(Graphics g)
    {
        float[] heights = Heights(g);
        float total = 0;
        int count = 0;
        for (int i = 0; i < _order.Count; i++)
        {
            if (!_enabled.Contains(_order[i]))
                continue;
            total += heights[i];
            count++;
        }
        total += Math.Max(0, count - 1) * Program.PanelGap;
        return total <= Program.StackAvailableHeight + 0.5f;
    }

    internal float MaximumPreviewScale
    {
        get
        {
            float areaLeft = ListWidth + MarginPx;
            float areaWidth = Math.Max(40, Width - areaLeft - MarginPx);
            float areaHeight = Math.Max(40, Height - 2 * MarginPx - 18);
            return Math.Max(0.05f, Math.Min(areaWidth / Program.PanelWidth,
                areaHeight / Program.PanelHeight));
        }
    }

    internal void SetFixedScreenSize(Size size)
    {
        _fixedScreenBounds = null;
        _fixedScreenSize = size;
        UpdateMetrics();
        Invalidate();
    }

    internal void FreezeScreenBounds()
    {
        _fixedScreenBounds = _screen;
        UpdateMetrics();
        Invalidate();
    }

    internal void AlignScreenWithFirstRow()
    {
        Size size = _fixedScreenSize ?? new Size((int)_screen.Width, (int)_screen.Height);
        _fixedScreenBounds = new RectangleF(ListWidth + MarginPx + 30, MarginPx, size.Width, size.Height);
        _screen = _fixedScreenBounds.Value;
        Invalidate();
    }

    internal void SetNoteTopBetween(int liveBottom, int nextTop)
    {
        if (Height <= 0)
            return;
        int centeredTop = liveBottom + (nextTop - liveBottom - 14) / 2;
        _noteTop = Math.Clamp(centeredTop - Top, MarginPx, Height - MarginPx - 14);
        Invalidate();
    }

    private void UpdateMetrics()
    {
        float areaLeft = ListWidth + MarginPx;
        float areaWidth = Math.Max(40, Width - areaLeft - MarginPx);
        float areaHeight = Math.Max(40, Height - 2 * MarginPx - 18);
        if (_fixedScreenBounds is RectangleF fixedBounds)
        {
            _scale = fixedBounds.Width / Program.PanelWidth;
            _screen = fixedBounds;
            return;
        }
        if (_fixedScreenSize is Size fixedSize)
        {
            _scale = fixedSize.Width / (float)Program.PanelWidth;
            _screen = new RectangleF(areaLeft + (areaWidth - fixedSize.Width) / 2f,
                MarginPx + (areaHeight - fixedSize.Height) / 2f, fixedSize.Width, fixedSize.Height);
            return;
        }

        _scale = MaximumPreviewScale;
        float w = Program.PanelWidth * _scale;
        float h = Program.PanelHeight * _scale;
        _screen = new RectangleF(areaLeft + (areaWidth - w) / 2f,
            MarginPx + (areaHeight - h) / 2f, w, h);
    }

    // Blocs des tableaux cochés, dans l'ordre, avec leur index dans la liste.
    private List<(int Index, RectangleF Block)> Blocks(Graphics g)
    {
        UpdateMetrics();
        float[] heights = Heights(g);

        float total = 0;
        int enabled = 0;
        for (int i = 0; i < _order.Count && _enabled.Contains(_order[i]); i++)
        {
            total += heights[i];
            enabled++;
        }
        total += Math.Max(0, enabled - 1) * Program.PanelGap;

        // Même règle que l'application : collé en haut ou en bas de l'écran.
        float offset = Alignment == Program.PanelAlignment.Top
            ? Program.PanelTop
            : Program.PanelTop + Math.Max(0, Program.StackAvailableHeight - total);

        var blocks = new List<(int, RectangleF)>(_order.Count);
        float y = _screen.Top + offset * _scale;
        float x = _screen.Left + Program.PanelLeft * _scale;
        float width = Program.PanelWidthPx * _scale;
        for (int i = 0; i < _order.Count && _enabled.Contains(_order[i]); i++)
        {
            float height = heights[i] * _scale;
            blocks.Add((i, new RectangleF(x, y, width, height)));
            y += height + Program.PanelGap * _scale;
        }
        return blocks;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        UpdateMetrics();

        bool fits = FitsWith(g);
        DrawList(g);

        using (var screenBrush = new SolidBrush(Color.Black))
            g.FillRectangle(screenBrush, _screen);
        using (var border = new Pen(fits ? Color.FromArgb(70, 70, 80) : Color.FromArgb(239, 68, 68), 2f))
            g.DrawRectangle(border, _screen.X, _screen.Y, _screen.Width, _screen.Height);

        foreach ((int index, RectangleF block) in Blocks(g))
            DrawBlock(g, block, _order[index], index == _dragIndex);

        using var note = new SolidBrush(fits
            ? Ui.TextColor
            : Ui.AlertText);
        g.DrawString(fits
                ? "Cochez dans la liste · glissez dans l'aperçu pour réordonner"
                : "Dépassement de l'écran : réduisez le nombre de tableaux",
            Ui.Small, note, new RectangleF(MarginPx, _noteTop ?? Height - MarginPx - 12, Width - 2 * MarginPx, 14));
    }

    // Liste de tous les tableaux avec leur case à cocher.
    private void DrawList(Graphics g)
    {
        for (int i = 0; i < _order.Count; i++)
        {
            bool enabled = _enabled.Contains(_order[i]);
            float y = MarginPx + i * RowHeight;
            var box = new RectangleF(8, y + 4, 11, 11);
            using (var pen = new Pen(enabled ? Theme.Current.Accent1 : Color.FromArgb(90, 90, 100)))
                g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
            if (enabled)
            {
                using var check = new SolidBrush(Theme.Current.Accent1);
                g.FillRectangle(check, box.X + 2.5f, box.Y + 2.5f, box.Width - 5, box.Height - 5);
            }

            using var text = new SolidBrush(enabled ? Ui.TextColor : Ui.SecondaryText);
            g.DrawString(LabelWithScreens(_order[i]), Ui.Small, text, 26, y + 1);

            // Case « Auto » : active ou non l'étirement du tableau pour occuper l'écran.
            Program.PanelKind kind = _order[i];
            if (Program.IsAutoHeightPanel(kind))
            {
                bool auto = _autoHeight.Contains(kind);
                RectangleF autoBox = AutoBoxRect(y);
                using (var pen = new Pen(auto ? Theme.Current.Accent1 : Color.FromArgb(90, 90, 100)))
                    g.DrawRectangle(pen, autoBox.X, autoBox.Y, autoBox.Width, autoBox.Height);
                if (auto)
                {
                    using var check = new SolidBrush(Theme.Current.Accent1);
                    g.FillRectangle(check, autoBox.X + 2.5f, autoBox.Y + 2.5f,
                        autoBox.Width - 5, autoBox.Height - 5);
                }

                using var autoText = new SolidBrush(enabled ? Ui.TextColor : Ui.SecondaryText);
                g.DrawString("Auto", Ui.Small, autoText, autoBox.Right + 4, y + 1);
            }
        }
    }

    private static RectangleF AutoBoxRect(float y) =>
        new(ListWidth - AutoZoneWidth + 12, y + 4, 11, 11);

    private void DrawBlock(Graphics g, RectangleF block, Program.PanelKind kind, bool dragging)
    {
        Color accent = Theme.Current.Accent1;
        using (var brush = new SolidBrush(Color.FromArgb(46, accent)))
            g.FillRectangle(brush, block);
        using (var pen = new Pen(dragging ? Theme.Current.Accent2 : accent, dragging ? 2.5f : 1f))
            g.DrawRectangle(pen, block.X, block.Y, block.Width, block.Height);

        using var text = new SolidBrush(Color.White);
        g.DrawString(Label(kind), Ui.Small, text, block.X + 6, block.Y + 3);

        if (block.Height >= 24)
        {
            using var dim = new SolidBrush(Color.White);
            string size = Math.Round(block.Height / _scale) + " px";
            SizeF measure = g.MeasureString(size, Ui.Small);
            g.DrawString(size, Ui.Small, dim, block.Right - 8 - measure.Width, block.Y + 3);
        }
    }

    internal static string Label(Program.PanelKind kind) => kind switch
    {
        Program.PanelKind.Clock => "Horloge",
        Program.PanelKind.Disks => "Disques",
        Program.PanelKind.Network => "Réseau",
        Program.PanelKind.Fps => "FPS du jeu",
        Program.PanelKind.Performance => "Bandeau performance",
        Program.PanelKind.System => "Système",
        Program.PanelKind.Temperature => "Températures",
        Program.PanelKind.Frequencies => "Fréquences CPU / GPU",
        Program.PanelKind.Sleep => "Mise en veille",
        Program.PanelKind.Hardware => "Matériel",
        Program.PanelKind.Processes => "Processus",
        Program.PanelKind.Fans => "Ventilateurs",
        Program.PanelKind.Power => "Alimentation",
        Program.PanelKind.GpuAdvanced => "GPU avancé",
        Program.PanelKind.Storage => "SSD",
        Program.PanelKind.Memory => "Mémoire",
        Program.PanelKind.NetworkAdvanced => "Réseau avancé",
        Program.PanelKind.Audio => "Audio",
        Program.PanelKind.DailyTraffic => "Trafic du jour",
        Program.PanelKind.CpuCores => "Processeurs logiques",
        _ => kind.ToString(),
    };

    internal void SetMembership(ScreenMembership membership) => _membership = membership;

    private string LabelWithScreens(Program.PanelKind kind) =>
        Label(kind) + (_membership?.GetSuffix(kind) ?? string.Empty);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;

        // Liste à cocher, à gauche.
        if (e.X < ListWidth)
        {
            if (e.Y < MarginPx)
                return;
            int row = (e.Y - MarginPx) / RowHeight;
            if (row >= 0 && row < _order.Count)
            {
                Program.PanelKind kind = _order[row];
                if (Program.IsAutoHeightPanel(kind) && e.X >= ListWidth - AutoZoneWidth)
                    ToggleAutoHeight(kind);
                else
                    Toggle(row);
                return;
            }
            return;
        }

        using Graphics g = CreateGraphics();
        foreach ((int index, RectangleF block) in Blocks(g))
        {
            if (!block.Contains(e.X, e.Y))
                continue;
            _dragIndex = index;
            Capture = true;
            Cursor = Cursors.SizeNS;
            Invalidate();
            return;
        }
    }

    // Coche ou décoche un tableau : les cochés restent groupés en tête de liste.
    // Le tableau « Processeurs logiques » est exclusif : le cocher décoche tous les
    // autres tableaux, et en cocher un autre le décoche automatiquement.
    internal void Toggle(int index)
    {
        Program.PanelKind kind = _order[index];
        if (!_enabled.Remove(kind))
        {
            if (kind == Program.PanelKind.CpuCores)
                _enabled.Clear();
            else
                _enabled.Remove(Program.PanelKind.CpuCores);
            _enabled.Add(kind);
        }

        var sorted = _order.Where(k => _enabled.Contains(k))
            .Concat(_order.Where(k => !_enabled.Contains(k)))
            .ToList();
        _order.Clear();
        _order.AddRange(sorted);
        _dragIndex = -1;
        _membership?.Refresh();
        Changed?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    // Active ou désactive la hauteur automatique d'un tableau concerné.
    private void ToggleAutoHeight(Program.PanelKind kind)
    {
        if (!_autoHeight.Remove(kind))
            _autoHeight.Add(kind);
        Changed?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragIndex < 0)
            return;

        using Graphics g = CreateGraphics();
        int target = -1;
        foreach ((int index, RectangleF block) in Blocks(g))
        {
            if (e.Y >= block.Top && e.Y <= block.Bottom)
                target = index;
        }
        if (e.Y > _screen.Bottom)
            target = Math.Max(0, _enabled.Count - 1);

        if (target < 0 || target == _dragIndex)
            return;

        Program.PanelKind item = _order[_dragIndex];
        _order.RemoveAt(_dragIndex);
        _order.Insert(target, item);
        _dragIndex = target;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragIndex < 0)
            return;
        _dragIndex = -1;
        Capture = false;
        Cursor = Cursors.Hand;
        Invalidate();
    }
}

// Miniature en direct de l'écran LCD, rafraîchie plusieurs fois par seconde.
internal sealed class LivePreview : Control
{
    private readonly Func<Program.PanelLayout> _layout;
    private readonly Func<Program.PanelLayout, Bitmap?> _snapshot;
    private readonly System.Windows.Forms.Timer _timer;
    private Bitmap? _frame;
    private Size? _fixedImageSize;
    private bool _rendering;
    private int _revision;

    public LivePreview(Func<Program.PanelLayout> layout, Func<Program.PanelLayout, Bitmap?> snapshot)
    {
        _layout = layout;
        _snapshot = snapshot;
        DoubleBuffered = true;
        BackColor = Color.Black;

        _timer = new System.Windows.Forms.Timer { Interval = 250 };
        _timer.Tick += (_, _) =>
        {
            if (Visible)
                RefreshFrame();
        };
        _timer.Start();
    }

    private async void RefreshFrame()
    {
        if (_rendering || IsDisposed || Disposing)
            return;

        _rendering = true;
        int revision = _revision;
        Bitmap? frame = null;
        try
        {
            // Copie la disposition sur le thread UI, puis compose hors de celui-ci.
            Program.PanelLayout layout = _layout();
            frame = await Task.Run(() => _snapshot(layout));
            if (frame is null || IsDisposed || Disposing || revision != _revision)
                return;
            _frame?.Dispose();
            _frame = frame;
            frame = null;
            Invalidate();
        }
        catch
        {
            // un aperçu ne doit jamais faire tomber l'application
        }
        finally
        {
            frame?.Dispose();
            _rendering = false;
            if (revision != _revision && !IsDisposed && !Disposing && Visible)
                RefreshFrame();
        }
    }

    // Rafraîchit immédiatement l'aperçu après un réglage (liste déroulante…).
    public void RefreshNow()
    {
        _revision++;
        RefreshFrame();
    }

    // Cadence de rafraîchissement de l'aperçu (suit la fréquence choisie).
    public void SetUpdateInterval(int milliseconds) => _timer.Interval = Math.Max(100, milliseconds);

    internal void SetImageSize(Size size)
    {
        _fixedImageSize = size;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Color.Black);
        if (_frame is null)
            return;

        Size imageSize;
        if (_fixedImageSize is Size fixedSize)
        {
            imageSize = fixedSize;
        }
        else
        {
            float scale = Math.Min(Width / (float)Program.PanelWidth, Height / (float)Program.PanelHeight);
            imageSize = new Size((int)Math.Round(Program.PanelWidth * scale),
                (int)Math.Round(Program.PanelHeight * scale));
        }
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(_frame, (Width - imageSize.Width) / 2f, (Height - imageSize.Height) / 2f,
            imageSize.Width, imageSize.Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
            _frame?.Dispose();
        }
        base.Dispose(disposing);
    }
}

// Crochet clavier global (WH_KEYBOARD_LL) : la touche F7 fonctionne même si un
// autre programme l'a déjà enregistrée comme raccourci global.
internal sealed class GlobalKeyHook : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;

    private static readonly object HookGate = new();
    private static readonly HashSet<Delegate> ActiveCallbacks = new();

    internal static int ActiveCallbackCount
    {
        get { lock (HookGate) return ActiveCallbacks.Count; }
    }

    internal static void TrackCallback(Delegate callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        lock (HookGate)
            ActiveCallbacks.Add(callback);
    }

    internal static void UntrackCallback(Delegate callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        lock (HookGate)
            ActiveCallbacks.Remove(callback);
    }

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    private readonly uint _virtualKey;
    private readonly HookProc _callback;
    private IntPtr _hook;
    private bool _down;

    public event Action? Pressed;

    public GlobalKeyHook(uint virtualKey)
    {
        _virtualKey = virtualKey;
        _callback = OnKey;
    }

    public bool Install()
    {
        if (_hook != IntPtr.Zero)
            return true;
        _down = false;
        IntPtr hook = SetWindowsHookEx(WhKeyboardLl, _callback, GetModuleHandle(null), 0);
        if (hook == IntPtr.Zero)
            return false;
        _hook = hook;
        TrackCallback(_callback);
        return true;
    }

    public void Uninstall()
    {
        if (_hook == IntPtr.Zero)
            return;
        if (!UnhookWindowsHookEx(_hook))
        {
            // Garder le callback enraciné tant que Windows conserve le hook.
            Program.WriteLog("Capture F7 : désinstallation du crochet échouée (code "
                + Marshal.GetLastWin32Error().ToString(CultureInfo.InvariantCulture) + ").");
            return;
        }
        _hook = IntPtr.Zero;
        _down = false;
        UntrackCallback(_callback);
    }

    private IntPtr OnKey(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && Marshal.ReadInt32(lParam) == (int)_virtualKey)
        {
            if (wParam == (IntPtr)WmKeyDown || wParam == (IntPtr)WmSysKeyDown)
            {
                // Ignore la répétition automatique de la touche maintenue.
                bool repeat = _down;
                _down = true;
                if (!repeat)
                    Pressed?.Invoke();
                return (IntPtr)1;
            }
            if (wParam == (IntPtr)WmKeyUp || wParam == (IntPtr)WmSysKeyUp)
            {
                _down = false;
                return (IntPtr)1;
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose() => Uninstall();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}

// Cadre 360 × 960 déplaçable sur tout l'écran ; la capture est enregistrée
// en PNG dans le dossier Diaporama à côté de l'exécutable.
internal sealed class CaptureFrameForm : Form
{
    private bool _dragging;
    private Point _dragCursor;
    private Point _dragOrigin;
    private bool _busy;

    public event Action<string>? Captured;

    public CaptureFrameForm()
    {
        Text = "Capture 360 × 960";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        KeyPreview = true;
        BackColor = Color.FromArgb(8, 14, 28);
        Opacity = 0.4;
        Cursor = Cursors.SizeAll;
        DoubleBuffered = true;

        Size = new Size(Program.PanelWidth, Program.PanelHeight);
        Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = ClampToDesktop(new Point(
            work.Left + (work.Width - Program.PanelWidth) / 2,
            work.Top + (work.Height - Program.PanelHeight) / 2));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ForceForeground(Handle);
        Activate();
        Focus();
    }

    // Prend le premier plan malgré le verrouillage de Windows (F7 vient d'un crochet).
    private static void ForceForeground(IntPtr window)
    {
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        uint foregroundThread = foreground == IntPtr.Zero
            ? 0
            : NativeMethods.GetWindowThreadProcessId(foreground, out _);
        uint currentThread = GetCurrentThreadId();
        bool attached = foregroundThread != 0 && foregroundThread != currentThread
            && AttachThreadInput(currentThread, foregroundThread, true);
        try
        {
            ShowWindow(window, 5);
            BringWindowToTop(window);
            SetForegroundWindow(window);
        }
        finally
        {
            if (attached)
                AttachThreadInput(currentThread, foregroundThread, false);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint attachTo, bool value);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Enter:
                CaptureNow();
                return true;
            case Keys.Escape:
                Close();
                return true;
            case Keys.Left:
                MoveBy(-1, 0);
                return true;
            case Keys.Right:
                MoveBy(1, 0);
                return true;
            case Keys.Up:
                MoveBy(0, -1);
                return true;
            case Keys.Down:
                MoveBy(0, 1);
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        _dragging = true;
        _dragCursor = Cursor.Position;
        _dragOrigin = Location;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging)
            return;
        Point cursor = Cursor.Position;
        Location = ClampToDesktop(new Point(
            _dragOrigin.X + cursor.X - _dragCursor.X,
            _dragOrigin.Y + cursor.Y - _dragCursor.Y));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
        Capture = false;
    }

    private void MoveBy(int dx, int dy) =>
        Location = ClampToDesktop(new Point(Left + dx, Top + dy));

    private static Point ClampToDesktop(Point location)
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        int maxX = Math.Max(bounds.Left, bounds.Right - Program.PanelWidth);
        int maxY = Math.Max(bounds.Top, bounds.Bottom - Program.PanelHeight);
        return new Point(
            Math.Clamp(location.X, bounds.Left, maxX),
            Math.Clamp(location.Y, bounds.Top, maxY));
    }

    // Masque le cadre, capture la zone 360 × 960 puis enregistre le PNG.
    public void CaptureNow()
    {
        if (_busy || IsDisposed)
            return;
        _busy = true;

        Rectangle area = new(Location, new Size(Width, Height));
        Hide();
        Application.DoEvents();
        Thread.Sleep(150);
        Application.DoEvents();

        Bitmap? bitmap = null;
        try
        {
            bitmap = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bitmap))
                g.CopyFromScreen(area.Location, Point.Empty, area.Size, CopyPixelOperation.SourceCopy);

            string path = Program.SaveCaptureImage(bitmap, Program.DefaultSlideshowFolder);
            Captured?.Invoke(path);
            Close();
        }
        catch (Exception ex)
        {
            _busy = false;
            Show();
            Activate();
            Ui.ShowMessage(this, "Capture impossible :\n" + ex.Message, "EcranLCD",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            bitmap?.Dispose();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;

        using (var border = new Pen(Color.FromArgb(251, 191, 36), 4f))
            g.DrawRectangle(border, 2, 2, Width - 5, Height - 5);

        using (var bar = new SolidBrush(Color.FromArgb(230, 18, 24, 38)))
            g.FillRectangle(bar, 4, 4, Width - 8, 62);
        using (var title = new SolidBrush(Color.FromArgb(250, 204, 21)))
        using (var titleFont = new Font("Segoe UI", 11f, FontStyle.Bold))
            g.DrawString("Capture 360 × 960", titleFont, title, 14, 10);
        using (var info = new SolidBrush(Color.FromArgb(235, 235, 240)))
            g.DrawString("Glisser : déplacer · Entrée ou F7 : capturer · Échap : annuler",
                Ui.Small, info, 14, 36);

        // Repères centraux discrets pour viser la zone.
        using var guide = new Pen(Color.FromArgb(120, 251, 191, 36)) { DashStyle = DashStyle.Dash };
        int cx = Width / 2;
        int cy = Height / 2;
        g.DrawLine(guide, cx, cy - 24, cx, cy + 24);
        g.DrawLine(guide, cx - 24, cy, cx + 24, cy);
    }
}

// Saisie du nom pour créer ou dupliquer un profil.
internal sealed class ProfileNameForm : Form
{
    private readonly TextBox _name;
    private readonly Label _error;

    public string ProfileName => _name.Text.Trim();

    public ProfileNameForm(string? sourceProfile = null, bool rename = false)
    {
        Text = rename ? "Renommer le profil en cours"
            : sourceProfile is null ? "Nouveau profil" : "Dupliquer le profil en cours";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.FromArgb(220, 220, 228);
        ClientSize = new Size(380, 150);

        Controls.Add(new Label
        {
            Text = "Nom du profil :",
            Location = new Point(16, 16),
            AutoSize = true,
            ForeColor = Color.FromArgb(251, 191, 36),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        });
        _name = new TextBox
        {
            Location = new Point(16, 42),
            Size = new Size(348, 24),
            BackColor = Color.FromArgb(32, 32, 38),
            ForeColor = Color.FromArgb(220, 220, 228),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9.5f),
            Text = sourceProfile is null ? "Nouveau profil" : rename ? sourceProfile : "Copie de " + sourceProfile,
        };
        Controls.Add(_name);

        _error = new Label
        {
            Location = new Point(16, 72),
            Size = new Size(348, 20),
            ForeColor = Ui.AlertText,
            Font = new Font("Segoe UI", 8.5f),
        };
        Controls.Add(_error);

        var validate = Ui.DialogButton("Valider", DialogResult.None, new Size(90, 30));
        validate.Location = new Point(176, 108);
        validate.Click += (_, _) =>
        {
            string? error = Program.ValidateProfileName(_name.Text, rename ? null : sourceProfile);
            if (error is null && rename)
            {
                if (string.Equals(ProfileName, sourceProfile, StringComparison.Ordinal))
                    error = "Choisissez un nouveau nom.";
                else if (!string.Equals(ProfileName, sourceProfile, StringComparison.OrdinalIgnoreCase)
                    && Program.ProfileExists(ProfileName))
                    error = "Un profil porte déjà ce nom.";
            }
            if (error is not null)
            {
                _error.Text = error;
                _name.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
        };
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(274, 108);
        Controls.Add(validate);
        Controls.Add(cancel);
        AcceptButton = validate;
        CancelButton = cancel;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _name.SelectAll();
        _name.Focus();
    }
}

// Fenêtre du diaporama : dossier d'images, durée d'affichage et activation.
internal sealed class SlideshowForm : Form
{
    private readonly TextBox _folderText;
    private readonly Label _count;
    private readonly NumericUpDown _seconds;
    private readonly CheckBox _enabled;
    private readonly Button _validate;
    private string _folder;
    private int _imageCount;

    public SlideshowForm(string folder, int seconds, bool enabled)
    {
        _folder = string.IsNullOrWhiteSpace(folder) ? Program.DefaultSlideshowFolder : folder;
        Text = "Diaporama d'images";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.FromArgb(220, 220, 228);
        ClientSize = new Size(480, 268);

        Controls.Add(Ui.SectionLabel("Dossier d'images", 12));
        _folderText = new TextBox
        {
            Location = new Point(16, 32),
            Size = new Size(330, 24),
            ReadOnly = true,
            BackColor = Color.FromArgb(32, 32, 38),
            ForeColor = Color.FromArgb(220, 220, 228),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9f),
        };
        Controls.Add(_folderText);

        var browse = new Button
        {
            Text = "Parcourir…",
            Location = new Point(354, 31),
            Size = new Size(110, 26),
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = Color.FromArgb(45, 45, 54),
            ForeColor = Color.FromArgb(220, 220, 228),
        };
        browse.Click += (_, _) => Browse();
        Controls.Add(browse);

        _count = new Label
        {
            Location = new Point(16, 62),
            AutoSize = true,
            ForeColor = Color.FromArgb(170, 170, 180),
            Font = new Font("Segoe UI", 8.5f),
        };
        Controls.Add(_count);

        Controls.Add(Ui.SectionLabel("Durée d'affichage", 94));
        _seconds = new NumericUpDown
        {
            Location = new Point(16, 114),
            Size = new Size(90, 24),
            Minimum = Program.MinSlideshowSeconds,
            Maximum = Program.MaxSlideshowSeconds,
            Value = Program.NormalizeSlideshowSeconds(seconds),
            BackColor = Color.FromArgb(32, 32, 38),
            ForeColor = Color.FromArgb(220, 220, 228),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9f),
        };
        Controls.Add(_seconds);
        Controls.Add(new Label
        {
            Text = "secondes par image",
            Location = new Point(114, 118),
            AutoSize = true,
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font("Segoe UI", 9f),
        });

        _enabled = new CheckBox
        {
            Text = "Activer le diaporama",
            Location = new Point(16, 152),
            AutoSize = true,
            Checked = enabled,
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font("Segoe UI", 9f),
        };
        _enabled.CheckedChanged += (_, _) => UpdateValidate();
        Controls.Add(_enabled);

        Controls.Add(new Label
        {
            Text = "Dossier par défaut et captures F7 : Diaporama, à côté d’EcranLCD.exe.\n"
                + "Chaque image garde son propre cadrage.",
            Location = new Point(16, 178),
            AutoSize = true,
            ForeColor = Ui.SecondaryText,
            Font = new Font("Segoe UI", 8.5f),
        });

        _validate = Ui.DialogButton("Valider", DialogResult.OK, new Size(90, 30));
        _validate.Location = new Point(276, 224);
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(374, 224);
        Controls.Add(_validate);
        Controls.Add(cancel);
        AcceptButton = _validate;
        CancelButton = cancel;

        UpdateFolderText();
    }

    public string Folder => _folder;

    public int Seconds => (int)_seconds.Value;

    public bool SlideshowEnabled => _enabled.Checked;

    private void Browse()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Choisir le dossier des images du diaporama",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
            SelectedPath = Directory.Exists(_folder) ? _folder : Program.DefaultSlideshowFolder,
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _folder = dialog.SelectedPath;
        UpdateFolderText();
    }

    private void UpdateFolderText()
    {
        _folderText.Text = _folder;
        _imageCount = Program.ListSlideshowImages(_folder).Length;
        _count.Text = _imageCount switch
        {
            0 => "Aucune image trouvée dans ce dossier.",
            1 => "1 image trouvée.",
            _ => _imageCount + " images trouvées.",
        };
        _count.ForeColor = _imageCount > 0
            ? Color.FromArgb(134, 239, 172)
            : Ui.SecondaryText;
        UpdateValidate();
    }

    private void UpdateValidate() => _validate.Enabled = !_enabled.Checked || _imageCount > 0;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
    }
}

// Fenêtre de réglages de l'éclairage ARGB : mode et couleur, appliqués immédiatement.
internal sealed class ArgbForm : Form
{
    private readonly TrayContext _owner;
    private readonly RadioButton _on;
    private readonly RadioButton _off;
    private readonly RadioButton _auto;
    private readonly CheckBox _diskLight;
    private readonly ComboBox _diskZone;
    private readonly FlowLayoutPanel _zonePanel;
    private readonly Button _zoneReset;
    private readonly List<(ArgbZone Zone, Button Button, Label State)> _zoneRows = new();
    private readonly List<(Button Button, Color Color)> _swatches = new();
    private readonly List<(DiskLightColorSlot Slot, string Label, Button Button)> _diskColorButtons = new();
    private readonly Button _customColor;
    private readonly Button _imagePalette;
    private readonly Button _mixPalette;
    private readonly ToolTip _tip;
    private bool _updating;

    public ArgbForm(TrayContext owner)
    {
        _owner = owner;
        Text = "Éclairage ARGB";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.FromArgb(220, 220, 228);
        ClientSize = new Size(420, 568);

        Controls.Add(Ui.SectionLabel("Mode", 12));
        var modeRow = new FlowLayoutPanel
        {
            Location = new Point(16, 32),
            Size = new Size(388, 30),
            BackColor = Color.Transparent,
            WrapContents = false,
        };
        _on = ModeRadio("Allumé");
        _off = ModeRadio("Éteint");
        _auto = ModeRadio("Automatique (21 h - 7 h)");
        _on.Click += (_, _) => _owner.SetArgbMode("On");
        _off.Click += (_, _) => _owner.SetArgbMode("Off");
        _auto.Click += (_, _) => _owner.SetArgbMode("Auto");
        modeRow.Controls.AddRange(new Control[] { _on, _off, _auto });
        Controls.Add(modeRow);

        Controls.Add(Ui.SectionLabel("Couleur", 70));
        var colorRow = new FlowLayoutPanel
        {
            Location = new Point(16, 90),
            Size = new Size(388, 30),
            BackColor = Color.Transparent,
            WrapContents = false,
        };
        _tip = Ui.CreateToolTip();
        foreach ((string name, Color value) in TrayContext.ArgbColorPresets)
        {
            Color color = value;
            var button = new Button
            {
                Size = new Size(34, 24),
                Margin = new Padding(2),
                BackColor = color,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 80);
            button.Click += (_, _) => _owner.ApplyArgbColor(color);
            _tip.SetToolTip(button, name);
            colorRow.Controls.Add(button);
            _swatches.Add((button, color));
        }

        _customColor = Ui.DialogButton("…", DialogResult.None, new Size(34, 24));
        _customColor.Margin = new Padding(2);
        _customColor.AccessibleName = "Couleur personnalisée";
        _customColor.Click += (_, _) => _owner.ChooseArgbColor();
        colorRow.Controls.Add(_customColor);
        Controls.Add(colorRow);

        _imagePalette = Ui.DialogButton("Palette depuis une image…", DialogResult.None, new Size(196, 27));
        _imagePalette.Location = new Point(16, 124);
        _imagePalette.Click += (_, _) => ChoosePaletteImage();
        _tip.SetToolTip(_imagePalette, "Répartit les couleurs vives de l’image entre les zones et les états du voyant disque.");
        Controls.Add(_imagePalette);

        _mixPalette = Ui.DialogButton("Mélanger", DialogResult.None, new Size(184, 27));
        _mixPalette.Location = new Point(220, 124);
        _mixPalette.Click += (_, _) => _owner.ShuffleArgbImagePalette();
        _tip.SetToolTip(_mixPalette, "Réattribue les couleurs de la dernière image aux zones et au voyant disque.");
        Controls.Add(_mixPalette);

        _diskLight = new CheckBox
        {
            Text = "Voyant d'activité disque",
            Location = new Point(16, 164),
            AutoSize = true,
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font("Segoe UI", 8.5f),
        };
        _tip.SetToolTip(_diskLight, "Couleur choisie au repos sur la zone sélectionnée ; couleurs de lecture, d'écriture et des deux activités réglables ci-dessous.");
        _diskLight.Click += (_, _) => _owner.SetDiskActivityEnabled(_diskLight.Checked);
        Controls.Add(_diskLight);

        _diskZone = new ComboBox
        {
            Location = new Point(16, 188),
            Size = new Size(388, 24),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(45, 45, 54),
            ForeColor = Color.FromArgb(220, 220, 228),
            FlatStyle = FlatStyle.Flat,
        };
        _tip.SetToolTip(_diskZone, "Zone utilisée par le voyant d'activité disque.");
        foreach (ArgbZone zone in ArgbZone.UiCatalog)
            _diskZone.Items.Add(new ZoneChoice(zone.Id, zone.DisplayName));
        _diskZone.SelectedIndexChanged += (_, _) =>
        {
            if (!_updating && _diskZone.SelectedItem is ZoneChoice choice)
                _owner.SetDiskLightZone(choice.Id);
        };
        Controls.Add(_diskZone);

        Controls.Add(new Label
        {
            Text = "Couleurs du voyant (cliquer pour modifier) :",
            Location = new Point(16, 218),
            AutoSize = true,
            ForeColor = Ui.TextColor,
            Font = new Font("Segoe UI", 8.5f),
        });
        (DiskLightColorSlot Slot, string Label, string Tip)[] diskSlots =
        [
            (DiskLightColorSlot.Read, "Lecture", "Couleur du voyant pendant la lecture disque."),
            (DiskLightColorSlot.Write, "Écriture", "Couleur du voyant pendant l'écriture disque."),
            (DiskLightColorSlot.Both, "Lecture/écriture", "Couleur du voyant quand lecture et écriture ont lieu ensemble."),
        ];
        int diskColorX = 16;
        foreach ((DiskLightColorSlot slot, string label, string tip) in diskSlots)
        {
            var button = new Button
            {
                Location = new Point(diskColorX, 238),
                Size = new Size(124, 34),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                Font = new Font("Segoe UI", 8f),
                TextAlign = ContentAlignment.MiddleCenter,
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 80);
            DiskLightColorSlot selectedSlot = slot;
            button.Click += (_, _) => _owner.ChooseDiskLightColor(selectedSlot);
            _tip.SetToolTip(button, tip);
            Controls.Add(button);
            _diskColorButtons.Add((slot, label, button));
            diskColorX += 132;
        }

        Controls.Add(Ui.SectionLabel("Zones", 276));
        _zonePanel = new FlowLayoutPanel
        {
            Location = new Point(16, 296),
            Size = new Size(388, 228),
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.FromArgb(18, 18, 22),
        };
        foreach (ArgbZone zone in ArgbZone.UiCatalog)
            _zonePanel.Controls.Add(CreateZoneRow(zone));
        Controls.Add(_zonePanel);

        _zoneReset = Ui.DialogButton("Retirer les couleurs de zones", DialogResult.None, new Size(190, 26));
        _zoneReset.Location = new Point(16, 530);
        _zoneReset.Click += (_, _) => _owner.ResetArgbZones();
        Controls.Add(_zoneReset);

        var close = Ui.DialogButton("Fermer", DialogResult.OK, new Size(90, 30));
        close.Location = new Point(314, 530);
        Controls.Add(close);
        AcceptButton = close;
        CancelButton = close;
    }

    private void ChoosePaletteImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Choisir une image pour l’éclairage ARGB",
            Filter = "Images (PNG, JPEG, BMP, GIF)|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            CheckFileExists = true,
            RestoreDirectory = true,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _owner.ApplyArgbImagePalette(dialog.FileName);
    }

    // Une ligne par zone : nom de la zone, bouton de couleur et nom de la couleur.
    private Panel CreateZoneRow(ArgbZone zone)
    {
        var row = new Panel
        {
            Size = new Size(356, 26),
            Margin = new Padding(0, 1, 0, 1),
            BackColor = Color.Transparent,
        };
        row.Controls.Add(new Label
        {
            Text = zone.DisplayName,
            Location = new Point(4, 5),
            Size = new Size(150, 18),
            ForeColor = Ui.TextColor,
            Font = new Font("Segoe UI", 8.5f),
        });

        var button = new Button
        {
            Location = new Point(158, 2),
            Size = new Size(72, 22),
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = Color.FromArgb(45, 45, 54),
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font("Consolas", 8f),
            Text = "Couleur…",
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 80);
        button.Click += (_, _) => _owner.ChooseArgbZoneColor(zone.Id);
        row.Controls.Add(button);

        var state = new Label
        {
            Location = new Point(236, 5),
            Size = new Size(114, 18),
            ForeColor = Color.FromArgb(170, 170, 180),
            Font = new Font("Segoe UI", 8.5f),
        };
        row.Controls.Add(state);

        _zoneRows.Add((zone, button, state));
        return row;
    }

    // Nom de la couleur : nom exact de la palette, sinon teinte la plus proche.
    internal static string ArgbColorName(int packed)
    {
        Color color = Color.FromArgb((packed >> 16) & 0xFF, (packed >> 8) & 0xFF, packed & 0xFF);
        string best = "Couleur";
        int bestDistance = int.MaxValue;
        foreach ((string name, Color preset) in TrayContext.ArgbColorPresets)
        {
            int dr = preset.R - color.R;
            int dg = preset.G - color.G;
            int db = preset.B - color.B;
            int distance = dr * dr + dg * dg + db * db;
            if (distance == 0)
                return name;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = name;
            }
        }
        return "≈ " + best;
    }

    // Élément de la liste des zones : identifiant et libellé.
    private sealed record ZoneChoice(string Id, string Text)
    {
        public override string ToString() => Text;
    }

    private static RadioButton ModeRadio(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = Color.FromArgb(220, 220, 228),
        Margin = new Padding(0, 3, 16, 3),
    };

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _owner.ArgbStateChanged += RefreshState;
        RefreshState();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _owner.ArgbStateChanged -= RefreshState;
        _tip.Dispose();
        base.OnFormClosed(e);
    }

    // Reflète l'état courant : mode, couleur choisie et opération en cours.
    private void RefreshState()
    {
        _on.Checked = _owner.ArgbMode == "On";
        _off.Checked = _owner.ArgbMode == "Off";
        _auto.Checked = _owner.ArgbMode == "Auto";

        int? current = Program.LoadArgbColor();
        _diskLight.Checked = _owner.DiskActivityEnabled;

        var zones = Program.LoadArgbZoneColors();
        string diskZoneId = Program.LoadDiskLightZone();
        _updating = true;
        for (int i = 0; i < _diskZone.Items.Count; i++)
        {
            if (_diskZone.Items[i] is ZoneChoice choice && choice.Id == diskZoneId)
                _diskZone.SelectedIndex = i;
        }
        _updating = false;
        bool diskZoneReady = ArgbLighting.EffectivePacked(current, zones, diskZoneId) is not null;

        foreach ((Button button, Color color) in _swatches)
        {
            int packed = (color.R << 16) | (color.G << 8) | color.B;
            bool selected = current == packed;
            button.FlatAppearance.BorderSize = selected ? 3 : 1;
            button.FlatAppearance.BorderColor = selected ? Color.White : Color.FromArgb(70, 70, 80);
        }

        bool enabled = !_owner.ArgbBusy;
        _on.Enabled = _off.Enabled = _auto.Enabled = enabled;
        _diskLight.Enabled = enabled && diskZoneReady;
        _diskZone.Enabled = enabled && _owner.DiskActivityEnabled;
        _zonePanel.Enabled = enabled;
        _zoneReset.Enabled = enabled;
        foreach ((Button button, _) in _swatches)
            button.Enabled = enabled;
        _customColor.Enabled = enabled;
        _imagePalette.Enabled = enabled;
        _mixPalette.Enabled = enabled && Program.LoadArgbPalette().Distinct().Count() > 1;

        foreach ((DiskLightColorSlot slot, string label, Button button) in _diskColorButtons)
        {
            int packed = Program.LoadDiskLightColor(slot);
            Color color = Color.FromArgb((packed >> 16) & 0xFF, (packed >> 8) & 0xFF, packed & 0xFF);
            button.BackColor = color;
            button.ForeColor = Ui.TextOnColor(color);
            button.Text = label + "\n#" + packed.ToString("X6", CultureInfo.InvariantCulture);
            button.Enabled = enabled;
        }

        foreach ((ArgbZone zone, Button button, Label state) in _zoneRows)
        {
            int? packed = ArgbLighting.EffectivePacked(current, zones, zone.Id);
            bool own = zones.ContainsKey(zone.Id);
            button.Enabled = enabled;
            if (packed is int value)
            {
                Color color = Color.FromArgb((value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF);
                button.BackColor = color;
                button.ForeColor = Ui.TextOnColor(color);
                button.Text = "#" + value.ToString("X6", System.Globalization.CultureInfo.InvariantCulture);
                state.Text = ArgbColorName(value) + (own ? "" : " (générale)");
            }
            else
            {
                button.BackColor = Color.FromArgb(45, 45, 54);
                button.ForeColor = Color.FromArgb(220, 220, 228);
                button.Text = "Couleur…";
                state.Text = "Aucune";
            }
        }
    }
}

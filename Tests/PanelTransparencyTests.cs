using System.Reflection;

namespace EcranLCD.Tests;

[Collection("Layout")]
public class PanelTransparencyTests
{
    [Theory]
    [InlineData(null, 100)]
    [InlineData("", 100)]
    [InlineData("invalide", 100)]
    [InlineData("0", 70)]
    [InlineData("49", 70)]
    [InlineData("50", 70)]
    [InlineData("70", 70)]
    [InlineData("75", 75)]
    [InlineData("100", 100)]
    [InlineData("150", 100)]
    public void ParsePanelWidthPercent_BorneLaValeur(string? value, int expected)
    {
        Assert.Equal(expected, Program.ParsePanelWidthPercent(value));
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("invalide", 0)]
    [InlineData("-10", 0)]
    [InlineData("35", 35)]
    [InlineData("50", 50)]
    [InlineData("60", 50)]
    [InlineData("100", 50)]
    [InlineData("150", 50)]
    public void ParsePanelTransparency_BorneLaValeur(string? value, int expected)
    {
        Assert.Equal(expected, Program.ParsePanelTransparency(value));
    }

    [Fact]
    public void PanelTransparency_AdapteUniquementLAlphaDuFond()
    {
        int savedTransparency = Program.PanelTransparency;
        Theme savedTheme = Theme.Current;
        try
        {
            Theme.Current = Theme.Classique;
            Program.PanelTransparency = 0;
            Assert.Equal(Theme.Classique.PanelAlpha, Ui.Panel.Color.A);

            Program.PanelTransparency = 25;
            int expected = (int)Math.Round(Theme.Classique.PanelAlpha * 0.5);
            Assert.Equal(expected, Ui.Panel.Color.A);
            Assert.Equal(Theme.Classique.PanelColor, Color.FromArgb(255, Ui.Panel.Color));

            Program.PanelTransparency = 50;
            Assert.Equal(0, Ui.Panel.Color.A);
            Assert.Equal(50, Program.PanelTransparency);
            Program.PanelTransparency = 100;
            Assert.Equal(50, Program.PanelTransparency);
            Program.PanelTransparency = 150;
            Assert.Equal(50, Program.PanelTransparency);
        }
        finally
        {
            Program.PanelTransparency = savedTransparency;
            Theme.Current = savedTheme;
        }
    }

    [Fact]
    public void ComposeBase_TransparenceMaximalePreserveLImageHorsEtSousLeTableau()
    {
        Program.PanelKind[] savedOrder = Program.PanelOrder;
        Program.PanelKind savedVisible = Program.VisiblePanels;
        Program.PanelKind savedAutoHeight = Program.AutoHeightPanels;
        int savedColumns = Program.CpuCoresColumns;
        Program.PanelAlignment savedAlignment = Program.Alignment;
        bool savedPerformance = Program.PerformanceMode;
        int savedWidthPercent = Program.PanelWidthPercent;
        int savedTransparency = Program.PanelTransparency;
        Theme savedTheme = Theme.Current;
        Color background = Color.FromArgb(12, 34, 56);
        using var source = new Bitmap(Program.PanelWidth, Program.PanelHeight);
        using (Graphics graphics = Graphics.FromImage(source))
            graphics.Clear(background);

        try
        {
            Theme.Current = Theme.Classique;
            lock (Program.LayoutGate)
                Program.PerformanceMode = false;
            Program.PublishLayout(savedOrder, Program.PanelKind.Disks, Program.PanelKind.None,
                1, Program.PanelAlignment.Top, () => { });

            Program.PanelWidthPercent = 100;
            Program.PanelTransparency = 0;
            using Bitmap opaque = Program.ComposeBase(source, Array.Empty<Program.DriveSnapshot>());
            Program.PanelTransparency = 50;
            using Bitmap transparent = Program.ComposeBase(source, Array.Empty<Program.DriveSnapshot>());

            // Le bas du tableau des disques est vide : seuls son fond et son liseré
            // sont dessinés à cet endroit.
            Assert.NotEqual(background, opaque.GetPixel(180, 40));
            Assert.Equal(background, transparent.GetPixel(180, 40));

            // Hors du tableau, l'image est strictement identique dans les deux rendus.
            Assert.Equal(background, opaque.GetPixel(180, 50));
            Assert.Equal(opaque.GetPixel(180, 50), transparent.GetPixel(180, 50));
            Assert.Equal(background, source.GetPixel(180, 40));
        }
        finally
        {
            Program.PublishLayout(savedOrder, savedVisible, savedAutoHeight,
                savedColumns, savedAlignment, () =>
                {
                    Program.PanelWidthPercent = savedWidthPercent;
                    Program.PanelTransparency = savedTransparency;
                    Theme.Current = savedTheme;
                });
            lock (Program.LayoutGate)
                Program.PerformanceMode = savedPerformance;
        }
    }

    [Fact]
    public void ComposeBase_Largeur50CentreLeTableauSansModifierLEImage()
    {
        Program.PanelKind[] savedOrder = Program.PanelOrder;
        Program.PanelKind savedVisible = Program.VisiblePanels;
        Program.PanelKind savedAutoHeight = Program.AutoHeightPanels;
        int savedColumns = Program.CpuCoresColumns;
        Program.PanelAlignment savedAlignment = Program.Alignment;
        bool savedPerformance = Program.PerformanceMode;
        int savedWidthPercent = Program.PanelWidthPercent;
        int savedTransparency = Program.PanelTransparency;
        Theme savedTheme = Theme.Current;
        Color background = Color.FromArgb(12, 34, 56);
        using var source = new Bitmap(Program.PanelWidth, Program.PanelHeight);
        using (Graphics graphics = Graphics.FromImage(source))
            graphics.Clear(background);

        try
        {
            Theme.Current = Theme.Classique;
            lock (Program.LayoutGate)
                Program.PerformanceMode = false;
            Program.PublishLayout(savedOrder, Program.PanelKind.Disks, Program.PanelKind.None,
                1, Program.PanelAlignment.Top, () => { });
            Program.PanelTransparency = 0;

            Program.PanelWidthPercent = 100;
            using Bitmap full = Program.ComposeBase(source, Array.Empty<Program.DriveSnapshot>());
            Program.PanelWidthPercent = 70;
            using Bitmap half = Program.ComposeBase(source, Array.Empty<Program.DriveSnapshot>());

            Assert.NotEqual(background, full.GetPixel(30, 40));
            Assert.Equal(background, half.GetPixel(30, 40));
            Assert.NotEqual(background, half.GetPixel(180, 40));
            Assert.Equal(full.GetPixel(180, 50), half.GetPixel(180, 50));
            Assert.Equal(background, source.GetPixel(30, 40));

            // Le tableau dynamique rétrécit aussi, mais le mot « Système » garde sa largeur.
            Program.VisiblePanels = Program.PanelKind.System;
            using Bitmap narrowSystem = Program.ComposeFrameBitmap(source, 0, null, null, null, default);
            Program.PanelWidthPercent = 100;
            using Bitmap wideSystem = Program.ComposeFrameBitmap(source, 0, null, null, null, default);
            Assert.InRange(TitleWidth(wideSystem), 40, 80);
            Assert.InRange(TitleWidth(narrowSystem), TitleWidth(wideSystem) - 2, TitleWidth(wideSystem) + 2);

            Program.PanelWidthPercent = 20;
            Assert.Equal(70, Program.PanelWidthPercent);
            Program.PanelWidthPercent = 150;
            Assert.Equal(100, Program.PanelWidthPercent);
        }
        finally
        {
            Program.PublishLayout(savedOrder, savedVisible, savedAutoHeight,
                savedColumns, savedAlignment, () =>
                {
                    Program.PanelWidthPercent = savedWidthPercent;
                    Program.PanelTransparency = savedTransparency;
                    Theme.Current = savedTheme;
                });
            lock (Program.LayoutGate)
                Program.PerformanceMode = savedPerformance;
        }

        static int TitleWidth(Bitmap frame)
        {
            int[] columns = Enumerable.Range(16, 320)
                .Where(x => Enumerable.Range(12, 18).Any(y => frame.GetPixel(x, y).R > 90))
                .ToArray();
            return columns.Length > 0 ? columns[^1] - columns[0] + 1 : 0;
        }
    }

    [Fact]
    public void LayoutForm_CurseursModifientLesReglagesAAValider()
    {
        int savedWidthPercent = Program.PanelWidthPercent;
        int savedTransparency = Program.PanelTransparency;
        try
        {
            Program.PanelWidthPercent = 100;
            Program.PanelTransparency = 20;
            using var form = new LayoutForm(_ => null, 0.5);
            form.Show();
            Application.DoEvents();
            TabControl tabs = form.Controls.OfType<TabControl>().Single();
            LayoutPane desktop = tabs.TabPages[0].Controls.OfType<LayoutPane>().Single();
            LayoutPane game = tabs.TabPages[3].Controls.OfType<LayoutPane>().Single();
            TrackBar[] sliders = desktop.Controls.OfType<FlowLayoutPanel>()
                .SelectMany(panel => panel.Controls.OfType<TrackBar>())
                .ToArray();
            TrackBar widthSlider = sliders.Single(slider =>
                slider.AccessibleName == "Largeur des tableaux en pourcentage");
            TrackBar transparencySlider = sliders.Single(slider =>
                slider.AccessibleName == "Transparence des tableaux en pourcentage");
            Assert.Same(widthSlider.Parent, transparencySlider.Parent);
            Button[] settingButtons = desktop.Controls.OfType<FlowLayoutPanel>()
                .SelectMany(panel => panel.Controls.OfType<Button>())
                .Where(button => button.Text.StartsWith("Alignement") || button.Text.StartsWith("Fréquence"))
                .ToArray();
            ComboBox coresCombo = desktop.Controls.OfType<FlowLayoutPanel>()
                .SelectMany(panel => panel.Controls.OfType<ComboBox>()).Single();

            Assert.Equal(2, settingButtons.Length);
            FlowLayoutPanel settings = (FlowLayoutPanel)coresCombo.Parent!;
            Assert.True(coresCombo.Right <= settings.ClientSize.Width,
                $"Liste hors cadre : right={coresCombo.Right}, client={settings.ClientSize.Width}, padding={settings.Padding}.");
            Assert.All(settingButtons, button => Assert.Equal(coresCombo.Height, button.Height));
            Assert.All(settingButtons, button => Assert.True(button.Width >=
                TextRenderer.MeasureText(button.Text, button.Font).Width + button.Padding.Horizontal));
            Assert.Contains(desktop.Controls.OfType<Panel>(),
                panel => panel.Dock == DockStyle.Bottom && panel.Height == 10);

            Assert.Equal(70, widthSlider.Minimum);
            Assert.Equal(100, widthSlider.Maximum);
            Assert.Equal(100, widthSlider.Value);
            widthSlider.Value = 70;
            Assert.Equal(70, form.Screens[0].Layout.WidthPercent);
            Assert.Equal(100, Program.PanelWidthPercent);
            Assert.Contains(widthSlider.Parent!.Controls.OfType<Label>(), label => label.Text == "Largeur");
            Assert.Contains(widthSlider.Parent.Controls.OfType<Label>(), label => label.Text == "70 %");
            widthSlider.Value = 80;
            Assert.Contains(widthSlider.Parent.Controls.OfType<Label>(), label => label.Text == "Largeur");
            Assert.Contains(widthSlider.Parent.Controls.OfType<Label>(), label => label.Text == "80 %");
            widthSlider.Value = 75;
            Assert.Equal(80, widthSlider.Value);
            Assert.Equal(80, form.Screens[0].Layout.WidthPercent);
            widthSlider.Value = 73;
            Assert.Equal(70, widthSlider.Value);
            Assert.Equal(70, form.Screens[0].Layout.WidthPercent);

            Assert.Equal(20, transparencySlider.Value);
            transparencySlider.Value = 45;
            Assert.Equal(50, transparencySlider.Value);
            Assert.Equal(50, form.Screens[0].Layout.Transparency);
            Assert.Equal(20, Program.PanelTransparency);

            CheckBox enabled = desktop.Controls.OfType<FlowLayoutPanel>()
                .SelectMany(panel => panel.Controls.OfType<CheckBox>())
                .Single(check => check.AccessibleName == "Activer cet écran");
            NumericUpDown seconds = desktop.Controls.OfType<FlowLayoutPanel>()
                .SelectMany(panel => panel.Controls.OfType<NumericUpDown>())
                .Single(input => input.AccessibleName == "Durée de l’écran en secondes");
            Assert.True(enabled.Checked);
            Assert.True(seconds.Enabled);
            seconds.Value = 30;
            enabled.Checked = false;
            Assert.False(seconds.Enabled);
            Assert.False(form.Screens[0].Enabled);
            Assert.Equal(30, form.Screens[0].Seconds);

            Assert.Null(form.EditedGameLayout);
            tabs.SelectedIndex = 3;
            TrackBar gameWidth = game.Controls.OfType<FlowLayoutPanel>()
                .SelectMany(panel => panel.Controls.OfType<TrackBar>())
                .Single(slider => slider.AccessibleName == widthSlider.AccessibleName);
            Assert.Equal(100, gameWidth.Value);
            gameWidth.Value = 70;
            Assert.Equal(70, form.EditedGameLayout!.WidthPercent);
            Assert.Equal(70, form.Screens[0].Layout.WidthPercent);
            Assert.Equal(100, Program.PanelWidthPercent);
            Assert.DoesNotContain(Program.PanelKind.Fps, desktop.Controls.OfType<LayoutEditor>().Single().Order);
            Assert.Contains(Program.PanelKind.Fps, game.Controls.OfType<LayoutEditor>().Single().Order);
        }
        finally
        {
            Program.PanelWidthPercent = savedWidthPercent;
            Program.PanelTransparency = savedTransparency;
        }
    }

    [Fact]
    public void LaFrequenceEstPartageeEntreLesOngletsBureau()
    {
        using var form = new LayoutForm(_ => null, 0.5);
        form.Show();
        Application.DoEvents();
        TabControl tabs = form.Controls.OfType<TabControl>().Single();

        tabs.SelectedIndex = 1;
        IntervalButton(1).PerformClick();
        Assert.Equal(1.0, form.Interval);
        Assert.Equal(IntervalButton(1).Text, IntervalButton(0).Text);
        Assert.Equal(IntervalButton(1).Text, IntervalButton(2).Text);

        tabs.SelectedIndex = 2;
        IntervalButton(2).PerformClick();
        Assert.Equal(0.25, form.Interval);
        Assert.Equal(IntervalButton(2).Text, IntervalButton(0).Text);
        Assert.Equal(IntervalButton(2).Text, IntervalButton(1).Text);

        Button IntervalButton(int tab) => tabs.TabPages[tab].Controls.OfType<LayoutPane>().Single()
            .Controls.OfType<FlowLayoutPanel>().SelectMany(panel => panel.Controls.OfType<Button>())
            .Single(button => button.Text.StartsWith("Fréquence", StringComparison.Ordinal));
    }

    [Fact]
    public void UnClicDansLaMargeNeBasculePasLePremierTableau()
    {
        var layout = Program.DesktopLayout with
        {
            Order = [Program.PanelKind.Clock],
            Visible = Program.PanelKind.Clock,
        };
        using var editor = new LayoutEditor(layout, gaming: false);
        MethodInfo mouseDown = typeof(LayoutEditor).GetMethod("OnMouseDown",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        mouseDown.Invoke(editor, [new MouseEventArgs(MouseButtons.Left, 1, 12, 9, 0)]);
        Assert.Equal(Program.PanelKind.Clock, editor.VisiblePanels);

        mouseDown.Invoke(editor, [new MouseEventArgs(MouseButtons.Left, 1, 12, 15, 0)]);
        Assert.Equal(Program.PanelKind.None, editor.VisiblePanels);
    }

    [Fact]
    public void SeulsLesEcransUtilisesDoiventTenirDansLaDisposition()
    {
        var compact = Program.DesktopLayout with { Visible = Program.PanelKind.Clock };
        var overflow = compact with { Visible = Program.PanelKind.All & ~Program.PanelKind.Fps };
        ScreenRotation.Screen[] screens =
        [
            new(overflow, false, 15),
            new(compact, true, 15),
            new(compact, false, 15),
        ];
        using var form = new LayoutForm(_ => null, 0.5, screens);
        var validate = Assert.IsAssignableFrom<Button>(form.AcceptButton);
        var tabs = form.Controls.OfType<TabControl>().Single();
        CheckBox first = ScreenToggle(0);
        CheckBox second = ScreenToggle(1);

        Assert.True(validate.Enabled);
        first.Checked = true;
        Assert.False(validate.Enabled);
        first.Checked = false;
        Assert.True(validate.Enabled);
        second.Checked = false;
        Assert.False(validate.Enabled);

        CheckBox ScreenToggle(int index) => tabs.TabPages[index].Controls.OfType<LayoutPane>().Single()
            .Controls.OfType<FlowLayoutPanel>().SelectMany(panel => panel.Controls.OfType<CheckBox>())
            .Single(checkBox => checkBox.Text == "Activer cet écran");
    }

    [Fact]
    public void UnApercuBloqueNeBloquePasLesModificationsSuivantes()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var updated = new ManualResetEventSlim();
        var layout = Program.DesktopLayout with { WidthPercent = 100 };
        int renders = 0;
        using var preview = new LivePreview(() => layout, draft =>
        {
            if (Interlocked.Increment(ref renders) == 1)
            {
                started.Set();
                release.Wait(TimeSpan.FromSeconds(5));
            }
            if (draft.WidthPercent == 80)
                updated.Set();
            return null;
        });
        preview.SetUpdateInterval(60_000);

        try
        {
            preview.RefreshNow();
            Assert.True(started.Wait(TimeSpan.FromSeconds(2)));
            layout = layout with { WidthPercent = 80 };
            preview.RefreshNow();
            Assert.Equal(1, Volatile.Read(ref renders));
        }
        finally
        {
            release.Set();
        }

        Assert.True(SpinWait.SpinUntil(() =>
        {
            Application.DoEvents();
            return updated.IsSet;
        }, TimeSpan.FromSeconds(5)));
        Assert.Equal(2, Volatile.Read(ref renders));
    }

    [Fact]
    public void LesDeuxApercusOntExactementLaMemeTaille()
    {
        using var form = new LayoutForm(_ => null, 0.5);
        form.Show();
        Application.DoEvents();
        try
        {
            TabControl tabs = form.Controls.OfType<TabControl>().Single();
            LayoutPane pane = tabs.TabPages[0].Controls.OfType<LayoutPane>().Single();
            LayoutEditor editor = pane.Controls.OfType<LayoutEditor>().Single();
            FieldInfo screenField = typeof(LayoutEditor).GetField("_screen",
                BindingFlags.Instance | BindingFlags.NonPublic)!;

            pane.MatchPreviewSizes();
            Application.DoEvents();

            var screen = (RectangleF)screenField.GetValue(editor)!;
            LivePreview live = FindDescendant<LivePreview>(pane)!;
            FieldInfo sizeField = typeof(LivePreview).GetField("_fixedImageSize",
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            var liveSize = (Size?)sizeField.GetValue(live);

            Assert.NotNull(liveSize);
            Assert.True(liveSize.Value.Height >= 200, $"Aperçu trop petit : {liveSize.Value.Height} pixels.");
            Assert.Equal(178, liveSize.Value.Width);
            Assert.Equal(474, liveSize.Value.Height);
            Assert.Equal(230f, screen.Left);
            Assert.Equal(10f, screen.Top);
            Assert.Equal(screen.Width, liveSize.Value.Width);
            Assert.Equal(screen.Height, liveSize.Value.Height);

            Panel host = (Panel)live.Parent!;
            Panel previewArea = pane.Controls.OfType<Panel>().Single(panel => panel.Width == host.Width + 20);
            int hostLeft = host.Left;
            int leftBoundary = editor.Left + (int)Math.Round(screen.Right);
            int leftGap = hostLeft - leftBoundary;
            int rightGap = pane.ClientSize.Width - hostLeft - host.Width;
            Assert.Equal(liveSize.Value.Width, host.Width);
            Assert.Equal(host.Width + 20, previewArea.Width);
            Assert.Equal(liveSize.Value.Height + 40, host.Height);
            Assert.Equal(liveSize.Value.Height + 40, previewArea.Height);
            Assert.Equal(editor.Top + (int)Math.Round(screen.Top), host.Top + 10);
            FieldInfo noteField = typeof(LayoutEditor).GetField("_noteTop",
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            int? noteTop = (int?)noteField.GetValue(editor);
            FlowLayoutPanel widthSettings = (FlowLayoutPanel)FindDescendant<TrackBar>(pane)!.Parent!;
            int expectedNoteTop = Math.Clamp(host.Bottom + (widthSettings.Top - host.Bottom - 14) / 2 - editor.Top,
                10, editor.Height - 24);
            Assert.True(noteTop.HasValue);
            Assert.Equal(expectedNoteTop, noteTop.Value);
            Assert.True(Math.Abs(leftGap - rightGap) <= 1,
                $"Espaces inégaux : gauche={leftGap}, droite={rightGap}.");
        }
        finally
        {
            form.Close();
        }
    }

    private static T? FindDescendant<T>(Control parent) where T : Control
    {
        foreach (Control child in parent.Controls)
        {
            if (child is T match)
                return match;
            T? nested = FindDescendant<T>(child);
            if (nested is not null)
                return nested;
        }
        return null;
    }
}

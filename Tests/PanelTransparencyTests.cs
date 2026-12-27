namespace EcranLCD.Tests;

[Collection("Layout")]
public class PanelTransparencyTests
{
    [Theory]
    [InlineData(null, 100)]
    [InlineData("", 100)]
    [InlineData("invalide", 100)]
    [InlineData("0", 50)]
    [InlineData("49", 50)]
    [InlineData("50", 50)]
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
    [InlineData("100", 100)]
    [InlineData("150", 100)]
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

            Program.PanelTransparency = 50;
            int expected = (int)Math.Round(Theme.Classique.PanelAlpha * 0.5);
            Assert.Equal(expected, Ui.Panel.Color.A);
            Assert.Equal(Theme.Classique.PanelColor, Color.FromArgb(255, Ui.Panel.Color));

            Program.PanelTransparency = 100;
            Assert.Equal(0, Ui.Panel.Color.A);
            Assert.Equal(100, Program.PanelTransparency);
            Program.PanelTransparency = 150;
            Assert.Equal(100, Program.PanelTransparency);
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
            Program.PanelTransparency = 100;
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
            Program.PanelWidthPercent = 50;
            using Bitmap half = Program.ComposeBase(source, Array.Empty<Program.DriveSnapshot>());

            Assert.NotEqual(background, full.GetPixel(30, 40));
            Assert.Equal(background, half.GetPixel(30, 40));
            Assert.NotEqual(background, half.GetPixel(180, 40));
            Assert.Equal(full.GetPixel(180, 50), half.GetPixel(180, 50));
            Assert.Equal(background, source.GetPixel(30, 40));

            Program.PanelWidthPercent = 20;
            Assert.Equal(50, Program.PanelWidthPercent);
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
    }

    [Fact]
    public void LayoutForm_CurseursModifientLesReglagesAAValider()
    {
        int savedWidthPercent = Program.PanelWidthPercent;
        int savedTransparency = Program.PanelTransparency;
        try
        {
            Program.PanelWidthPercent = 100;
            Program.PanelTransparency = 25;
            using var form = new LayoutForm((_, _, _, _, _, _, _) => null, 0.5);
            TrackBar[] sliders = form.Controls.OfType<FlowLayoutPanel>()
                .SelectMany(panel => panel.Controls.OfType<TrackBar>())
                .ToArray();
            TrackBar widthSlider = sliders.Single(slider =>
                slider.AccessibleName == "Largeur des tableaux en pourcentage");
            TrackBar transparencySlider = sliders.Single(slider =>
                slider.AccessibleName == "Transparence des tableaux en pourcentage");

            Assert.Equal(50, widthSlider.Minimum);
            Assert.Equal(100, widthSlider.Maximum);
            Assert.Equal(100, widthSlider.Value);
            widthSlider.Value = 75;
            Assert.Equal(75, form.PanelWidthPercent);
            Assert.Equal(100, Program.PanelWidthPercent);

            Assert.Equal(25, transparencySlider.Value);
            transparencySlider.Value = 60;
            Assert.Equal(60, form.PanelTransparency);
            Assert.Equal(25, Program.PanelTransparency);
        }
        finally
        {
            Program.PanelWidthPercent = savedWidthPercent;
            Program.PanelTransparency = savedTransparency;
        }
    }
}

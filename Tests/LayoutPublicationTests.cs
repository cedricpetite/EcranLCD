namespace EcranLCD.Tests;

// Publication de la disposition : aucun lecteur ne doit voir un état partiel.
[Collection("Layout")]
public class LayoutPublicationTests
{
    [Fact]
    public void LaDispositionEnJeuNeRemplacePasLesReglagesDuBureau()
    {
        Program.PanelLayout? savedGame = Program.GameLayout;
        Program.PanelKind savedVisible = Program.VisiblePanels;
        try
        {
            Program.VisiblePanels = Program.PanelKind.CpuCores;
            Program.PanelLayout desktop = Program.DesktopLayout;
            Program.GameLayout = null;
            Assert.Equal(Program.PanelKind.CpuCores, Program.ResolveLayout(playing: true).Visible);

            var game = desktop with
            {
                Order = [Program.PanelKind.Fps, Program.PanelKind.Temperature],
                Visible = Program.PanelKind.Fps | Program.PanelKind.Temperature,
                WidthPercent = 70,
            };
            Program.GameLayout = game;
            Assert.Same(game, Program.ResolveLayout(playing: true));
            Assert.Equal(desktop, Program.ResolveLayout(playing: false));
            Assert.Equal(desktop.WidthPercent, Program.PanelWidthPercent);
        }
        finally
        {
            Program.GameLayout = savedGame;
            Program.VisiblePanels = savedVisible;
        }
    }

    [Fact]
    public void PublishLayout_BloqueLesLecteursPendantTouteLaPublication()
    {
        Program.PanelKind[] savedOrder = Program.PanelOrder;
        Program.PanelKind savedVisible = Program.VisiblePanels;
        Program.PanelKind savedAutoHeight = Program.AutoHeightPanels;
        int savedColumns = Program.CpuCoresColumns;
        Program.PanelAlignment savedAlignment = Program.Alignment;

        using var callbackStarted = new ManualResetEventSlim();
        using var readerAttempting = new ManualResetEventSlim();
        using var readerEntered = new ManualResetEventSlim();
        Exception? readerError = null;
        var reader = new Thread(() =>
        {
            try
            {
                callbackStarted.Wait();
                readerAttempting.Set();
                lock (Program.LayoutGate)
                    readerEntered.Set();
            }
            catch (Exception ex)
            {
                readerError = ex;
            }
        })
        { IsBackground = true, Name = "Test-layout-reader" };
        reader.Start();

        try
        {
            Program.PanelKind[] newOrder = savedOrder.ToArray();
            const Program.PanelKind newVisible = Program.PanelKind.Clock | Program.PanelKind.Disks;

            Program.PublishLayout(newOrder, newVisible, Program.PanelKind.Network, 2,
                Program.PanelAlignment.Bottom, () =>
                {
                    callbackStarted.Set();
                    Assert.True(readerAttempting.Wait(TimeSpan.FromSeconds(2)));
                    Assert.False(readerEntered.Wait(TimeSpan.FromMilliseconds(100)),
                        "Le lecteur est entré pendant la publication.");
                    Assert.True(Monitor.IsEntered(Program.LayoutGate));
                    Assert.Same(newOrder, Program.PanelOrder);
                    Assert.Equal(newVisible, Program.VisiblePanels);
                    Assert.Equal(Program.PanelKind.Network, Program.AutoHeightPanels);
                    Assert.Equal(2, Program.CpuCoresColumns);
                    Assert.Equal(Program.PanelAlignment.Bottom, Program.Alignment);
                });

            Assert.True(readerEntered.Wait(TimeSpan.FromSeconds(2)),
                "Le lecteur n'est pas entré après la publication.");
            Assert.True(reader.Join(TimeSpan.FromSeconds(2)));
            Assert.Null(readerError);
        }
        finally
        {
            callbackStarted.Set();
            reader.Join(TimeSpan.FromSeconds(2));
            Program.PublishLayout(savedOrder, savedVisible, savedAutoHeight,
                savedColumns, savedAlignment, () => { });
        }
    }
}

[Collection("Layout")]
public class LayoutMetricsTests
{
    [Fact]
    public void FrameMetrics_ConserveLeMemeInstantanéPendantLaComposition()
    {
        Program.PanelKind[] savedOrder = Program.PanelOrder;
        Program.PanelKind savedVisible = Program.VisiblePanels;
        Program.PanelKind savedAutoHeight = Program.AutoHeightPanels;
        int savedColumns = Program.CpuCoresColumns;
        Program.PanelAlignment savedAlignment = Program.Alignment;
        bool savedPerformance = Program.PerformanceMode;
        using var bitmap = new Bitmap(Program.PanelWidth, Program.PanelHeight);
        using var graphics = Graphics.FromImage(bitmap);

        try
        {
            lock (Program.LayoutGate)
                Program.PerformanceMode = false;
            Program.PanelKind[] order = Program.EditablePanelOrder.ToArray();
            Program.PublishLayout(order,
                Program.PanelKind.Clock | Program.PanelKind.Network,
                Program.PanelKind.Network, 1, Program.PanelAlignment.Top, () => { });

            Program.BeginFrameMetrics(graphics, 2);
            float clockHeight = Program.PanelHeightOf(Program.PanelKind.Clock, graphics, 2);
            float networkHeight = Program.PanelHeightOf(Program.PanelKind.Network, graphics, 2);

            // Le changement global ne doit pas modifier l'instantané déjà commencé.
            Program.PublishLayout(order, Program.PanelKind.System,
                Program.PanelKind.System, 2, Program.PanelAlignment.Bottom, () => { });
            Assert.Equal(clockHeight, Program.PanelHeightOf(Program.PanelKind.Clock, graphics, 2));
            Assert.Equal(networkHeight, Program.PanelHeightOf(Program.PanelKind.Network, graphics, 2));
            Assert.Equal(0, Program.PanelHeightOf(Program.PanelKind.System, graphics, 2));

            Program.EndFrameMetrics();
            Assert.Equal(0, Program.PanelHeightOf(Program.PanelKind.Clock, graphics, 2));
            Assert.True(Program.PanelHeightOf(Program.PanelKind.System, graphics, 2) > 0);
        }
        finally
        {
            Program.EndFrameMetrics();
            Program.PublishLayout(savedOrder, savedVisible, savedAutoHeight,
                savedColumns, savedAlignment, () => { });
            lock (Program.LayoutGate)
                Program.PerformanceMode = savedPerformance;
        }
    }
}

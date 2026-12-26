namespace EcranLCD.Tests;

// Publication de la disposition : aucun lecteur ne doit voir un état partiel.
[Collection("Layout")]
public class LayoutPublicationTests
{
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

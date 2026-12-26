using Xunit;

namespace EcranLCD.Tests;

[Collection("Layout")]
public class CpuCoresTests
{
    [Fact]
    public void Push_ConserveUneCourbeParProcesseur()
    {
        using var sampler = new CpuCoreSampler(2);
        sampler.Push(new[] { 10.0, 20.0 });
        sampler.Push(new[] { 30.0, 40.0 });

        Assert.Equal(2, sampler.CoreCount);
        Assert.Equal(2, sampler.Count);
        Assert.Equal(30, sampler.Now(0));
        Assert.Equal(40, sampler.Now(1));
        Assert.Equal(10, sampler.At(0, 0));
        Assert.Equal(30, sampler.At(0, 1));
        Assert.Equal(20, sampler.At(1, 0));
        Assert.Equal(40, sampler.At(1, 1));
        Assert.Equal(35, sampler.AverageNow);
    }

    [Fact]
    public void Push_BorneLesValeursEntre0Et100()
    {
        using var sampler = new CpuCoreSampler(2);
        sampler.Push(new[] { -12.0, 155.0 });

        Assert.Equal(0, sampler.Now(0));
        Assert.Equal(100, sampler.Now(1));
    }

    [Fact]
    public void At_EtNow_IgnorentLesProcesseursInconnus()
    {
        using var sampler = new CpuCoreSampler(2);
        sampler.Push(new[] { 10.0, 20.0 });

        Assert.Equal(0, sampler.Now(-1));
        Assert.Equal(0, sampler.Now(2));
        Assert.Equal(0, sampler.At(2, 0));
    }

    [Fact]
    public void Sample_LitLesProcesseursLogiques()
    {
        using var sampler = new CpuCoreSampler();
        sampler.Sample();
        Thread.Sleep(120);
        sampler.Sample();

        Assert.True(sampler.CoreCount > 0);
        Assert.Equal(2, sampler.Count);
        for (int core = 0; core < sampler.CoreCount; core++)
            Assert.InRange(sampler.Now(core), 0, 100);
    }

    [Theory]
    [InlineData((int)(Program.PanelKind.Clock | Program.PanelKind.CpuCores | Program.PanelKind.Network),
        (int)Program.PanelKind.CpuCores)]
    [InlineData((int)Program.PanelKind.CpuCores, (int)Program.PanelKind.CpuCores)]
    [InlineData((int)(Program.PanelKind.Clock | Program.PanelKind.Network),
        (int)(Program.PanelKind.Clock | Program.PanelKind.Network))]
    [InlineData((int)Program.PanelKind.None, 0)]
    public void NormalizeVisiblePanels_RendLeTableauCpuExclusif(int input, int expected)
    {
        Assert.Equal((Program.PanelKind)expected,
            Program.NormalizeVisiblePanels((Program.PanelKind)input));
    }

    [Fact]
    public void PanelKind_CpuCores_NEstPasDansTousLesTableaux()
    {
        Assert.Equal(Program.PanelKind.None, Program.PanelKind.All & Program.PanelKind.CpuCores);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData("", 1)]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    [InlineData("0", 1)]
    [InlineData("9", 2)]
    [InlineData("deux", 1)]
    public void ParseCpuCoresColumns_AccepteUneOuDeuxColonnes(string? value, int expected)
    {
        Assert.Equal(expected, Program.ParseCpuCoresColumns(value));
    }

    [Fact]
    public void CpuCoresColumns_BorneEntre1Et2()
    {
        int saved = Program.CpuCoresColumns;
        try
        {
            Program.CpuCoresColumns = 2;
            Assert.Equal(2, Program.CpuCoresColumns);
            Program.CpuCoresColumns = 0;
            Assert.Equal(1, Program.CpuCoresColumns);
            Program.CpuCoresColumns = 5;
            Assert.Equal(2, Program.CpuCoresColumns);
        }
        finally
        {
            Program.CpuCoresColumns = saved;
        }
    }

    [Fact]
    public void LayoutEditor_LeTableauCpuEstExclusif()
    {
        Program.PanelKind savedVisible = Program.VisiblePanels;
        Program.PanelKind[] savedOrder = Program.PanelOrder;
        Program.PanelKind savedAuto = Program.AutoHeightPanels;
        try
        {
            Program.PanelKind[] order = Program.EditablePanelOrder.ToArray();
            Program.PanelOrder = order;
            Program.VisiblePanels = Program.PanelKind.All & ~Program.PanelKind.Fps;
            Program.AutoHeightPanels = Program.DefaultAutoHeightPanels;
            using var editor = new LayoutEditor();

            int cpuRow = Array.IndexOf(editor.Order, Program.PanelKind.CpuCores);
            Assert.True(cpuRow >= 0);
            editor.Toggle(cpuRow);
            Assert.Equal(Program.PanelKind.CpuCores, editor.VisiblePanels);
            Assert.Equal(Program.PanelKind.CpuCores, editor.Order[0]);

            editor.Toggle(1); // Horloge, décochée : cocher un autre tableau décoche les processeurs
            Assert.Equal(Program.PanelKind.Clock, editor.VisiblePanels);
            Assert.Equal(Program.PanelKind.Clock, editor.Order[0]);

            editor.Reset();
            Assert.Equal(Program.DefaultVisiblePanels, editor.VisiblePanels);
        }
        finally
        {
            Program.VisiblePanels = savedVisible;
            Program.PanelOrder = savedOrder;
            Program.AutoHeightPanels = savedAuto;
        }
    }
}

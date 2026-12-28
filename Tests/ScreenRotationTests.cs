namespace EcranLCD.Tests;

[Collection("Layout")]
public class ScreenRotationTests
{
    private static Program.PanelLayout Layout(Program.PanelKind panel, int width = 90) =>
        new([panel], panel, Program.PanelKind.None, 1, Program.PanelAlignment.Top, width, 20);

    private static ScreenRotation.Screen[] Screens(bool first = true, bool second = true, bool third = true) =>
    [
        new(Layout(Program.PanelKind.System), first, 15),
        new(Layout(Program.PanelKind.Network, 70), second, 5),
        new(Layout(Program.PanelKind.Temperature, 80), third, 30),
    ];

    [Fact]
    public void LaRotationUtiliseLesDureesPropresEtReprendApresLeJeu()
    {
        var rotation = new ScreenRotation(Screens());
        Assert.Equal(Program.PanelKind.System, rotation.Current.Order[0]);
        rotation.Update(0, paused: false);
        rotation.Update(5000, paused: false);
        rotation.Update(5000, paused: true);
        rotation.Update(60000, paused: true);
        rotation.Update(61000, paused: false);
        rotation.Update(70999, paused: false);
        Assert.Equal(Program.PanelKind.System, rotation.Current.Order[0]);

        rotation.Update(71000, paused: false);
        Assert.Equal(Program.PanelKind.Network, rotation.Current.Order[0]);
        rotation.Update(75999, paused: false);
        Assert.Equal(Program.PanelKind.Network, rotation.Current.Order[0]);
        rotation.Update(76000, paused: false);
        Assert.Equal(Program.PanelKind.Temperature, rotation.Current.Order[0]);

        rotation.Update(76000, paused: true);
        rotation.Update(90000, paused: true);
        rotation.Update(90001, paused: false);
        rotation.Update(120000, paused: false);
        Assert.Equal(Program.PanelKind.Temperature, rotation.Current.Order[0]);
        rotation.Update(120001, paused: false);
        Assert.Equal(Program.PanelKind.System, rotation.Current.Order[0]);
    }

    [Fact]
    public void ValiderConserveLeMemeOngletEtSonTempsRestant()
    {
        var rotation = new ScreenRotation(Screens());
        rotation.Update(0, paused: false);
        rotation.Update(15_000, paused: false);
        rotation.Update(17_000, paused: false);

        ScreenRotation.Screen[] edited = Screens(first: false);
        var newLayout = Layout(Program.PanelKind.Network, 80);
        edited[1] = edited[1] with { Layout = newLayout };
        rotation.SetScreens(edited);

        Assert.Same(newLayout, rotation.Current);
        rotation.Update(19_999, paused: false);
        Assert.Same(newLayout, rotation.Current);
        rotation.Update(20_000, paused: false);
        Assert.Same(edited[2].Layout, rotation.Current);

        edited = Screens(third: false);
        rotation.SetScreens(edited);
        Assert.Same(edited[0].Layout, rotation.Current);
    }

    [Fact]
    public void SeulsLesEcransCochesParticipentALaRotation()
    {
        var rotation = new ScreenRotation(Screens(first: false));
        Assert.Equal(2, rotation.EnabledCount);
        Assert.Equal(Program.PanelKind.Network, rotation.Current.Order[0]);
        rotation.Update(0, paused: false);
        rotation.Update(5000, paused: false);
        Assert.Equal(Program.PanelKind.Temperature, rotation.Current.Order[0]);
        rotation.Update(5000, paused: false);
        rotation.Update(35000, paused: false);
        Assert.Equal(Program.PanelKind.Network, rotation.Current.Order[0]);
    }

    [Fact]
    public void UnSeulEcranResteFixeEtTousDecochesAffichentLePremier()
    {
        var single = new ScreenRotation(Screens(first: false, third: false));
        Assert.Equal(1, single.EnabledCount);
        Assert.Equal(Program.PanelKind.Network, single.Current.Order[0]);
        single.Update(0, paused: false);
        single.Update(60000, paused: false);
        Assert.Equal(Program.PanelKind.Network, single.Current.Order[0]);

        var none = new ScreenRotation(Screens(first: false, second: false, third: false));
        Assert.Equal(0, none.EnabledCount);
        Assert.Equal(Program.PanelKind.System, none.Current.Order[0]);
        none.Update(0, paused: false);
        none.Update(60000, paused: false);
        Assert.Equal(Program.PanelKind.System, none.Current.Order[0]);
    }

    [Fact]
    public void LaDispositionEnJeuPasseAvantLEcranSansModifierLesEcrans()
    {
        Program.PanelLayout? saved = Program.GameLayout;
        try
        {
            var rotation = new ScreenRotation(Screens());
            Program.PanelLayout screen = rotation.Current;
            Assert.Equal(screen, Program.ResolveLayout(playing: false, screen));

            var game = screen with
            {
                Order = [Program.PanelKind.Fps, Program.PanelKind.Temperature],
                Visible = Program.PanelKind.Fps | Program.PanelKind.Temperature,
                WidthPercent = 70,
            };
            Program.GameLayout = game;
            Assert.Same(game, Program.ResolveLayout(playing: true, rotation.Current));
            Assert.Equal(screen, Program.ResolveLayout(playing: false, rotation.Current));
        }
        finally
        {
            Program.GameLayout = saved;
        }
    }
}

namespace EcranLCD.Tests;

public class ScreenMembershipTests
{
    [Fact]
    public void LesNumerosDEcranSuiventLesCoches()
    {
        var firstLayout = new Program.PanelLayout(
            [Program.PanelKind.Power, Program.PanelKind.System], Program.PanelKind.Power,
            Program.PanelKind.None, 1, Program.PanelAlignment.Top, 90, 20);
        var secondLayout = firstLayout;
        var thirdLayout = firstLayout with { Visible = Program.PanelKind.System };
        using var first = new LayoutEditor(firstLayout, gaming: false);
        using var second = new LayoutEditor(secondLayout, gaming: false);
        using var third = new LayoutEditor(thirdLayout, gaming: false);
        var membership = new ScreenMembership();
        membership.Register(first, second, third);

        Assert.Equal(" (1,2)", membership.GetSuffix(Program.PanelKind.Power));
        Assert.Equal(" (3)", membership.GetSuffix(Program.PanelKind.System));
        Assert.Equal(string.Empty, membership.GetSuffix(Program.PanelKind.Disks));

        third.Toggle(Array.IndexOf(third.Order, Program.PanelKind.Power));
        Assert.Equal(" (1,2,3)", membership.GetSuffix(Program.PanelKind.Power));

        first.Toggle(Array.IndexOf(first.Order, Program.PanelKind.Power));
        Assert.Equal(" (2,3)", membership.GetSuffix(Program.PanelKind.Power));
    }
}

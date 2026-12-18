namespace EcranLCD.Tests;

// Mémorisation d'un mode ARGB : instantané sur disque puis restauration.
public class ArgbModeStateTests
{
    [Fact]
    public void FromPuisToMode_ConserveLesChamps()
    {
        var mode = new RgbMode
        {
            Index = 2,
            Name = "Static",
            Value = 7,
            Flags = 0x40,
            SpeedMin = 1,
            SpeedMax = 5,
            BrightnessMin = 0,
            BrightnessMax = 100,
            ColorsMin = 1,
            ColorsMax = 3,
            Speed = 2,
            Brightness = 80,
            Direction = 1,
            ColorMode = 3,
            Colors = { new RgbColor(1, 2, 3), new RgbColor(255, 0, 128) },
        };

        RgbMode copy = ArgbModeState.From(mode).ToMode();

        Assert.Equal(mode.Index, copy.Index);
        Assert.Equal(mode.Name, copy.Name);
        Assert.Equal(mode.Value, copy.Value);
        Assert.Equal(mode.Flags, copy.Flags);
        Assert.Equal(mode.Brightness, copy.Brightness);
        Assert.Equal(mode.ColorMode, copy.ColorMode);
        Assert.Equal(2, copy.Colors.Count);
        Assert.Equal("FF0080", copy.Colors[1].ToString());
    }
}

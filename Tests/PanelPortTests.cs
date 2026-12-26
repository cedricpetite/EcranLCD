using Microsoft.Win32;

namespace EcranLCD.Tests;

public class PanelPortTests
{
    private static string NewRoot() =>
        @"Software\EcranLCD-Tests\" + Guid.NewGuid().ToString("N");

    [Fact]
    public void FindPanelPort_RetourneLePortDuPeripheriqueIdentifie()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey usb = Registry.CurrentUser.CreateSubKey(root);
            using RegistryKey parameters = usb.CreateSubKey(
                @"VID_33C3&PID_1234\Instance\Device Parameters");
            parameters.SetValue("PortName", "COM42");

            Assert.Equal("COM42", Program.FindPanelPort(usb));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void FindPanelPort_SansPeripheriqueIdentifie_NeDevineAucunPort()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey usb = Registry.CurrentUser.CreateSubKey(root);
            using RegistryKey other = usb.CreateSubKey(@"VID_1234&PID_5678\Instance\Device Parameters");
            other.SetValue("PortName", "COM99");

            Assert.Null(Program.FindPanelPort(usb));
            Assert.Null(Program.FindPanelPort(null));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }
}

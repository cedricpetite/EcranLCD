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

            Assert.Equal("COM42", Program.FindPanelPort(usb,
                instance => instance == @"USB\VID_33C3&PID_1234\Instance"));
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

            Assert.Null(Program.FindPanelPort(usb, _ => true));
            Assert.Null(Program.FindPanelPort(null, _ => true));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }

    [Fact]
    public void LaReconnexionIgnoreLesAnciensPortsDuLcd()
    {
        string root = NewRoot();
        try
        {
            using RegistryKey usb = Registry.CurrentUser.CreateSubKey(root);
            using RegistryKey ancien = usb.CreateSubKey(@"VID_33C3&PID_1234\01\Device Parameters");
            ancien.SetValue("PortName", "COM41");
            using RegistryKey nouveau = usb.CreateSubKey(@"VID_33C3&PID_1234\02\Device Parameters");
            nouveau.SetValue("PortName", "COM42");

            Assert.Null(Program.FindPanelPort(usb, _ => false));
            Assert.Equal("COM42", Program.FindPanelPort(usb,
                instance => instance == @"USB\VID_33C3&PID_1234\02"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(root, false);
        }
    }
}

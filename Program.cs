using System.Windows.Forms;

namespace AuraMixerVolumeSync;

/// <summary>
/// Main entry point for the application
/// </summary>
static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        // Create and run the tray application
        using var trayApp = new TrayApplication();
        Application.Run();
    }
}

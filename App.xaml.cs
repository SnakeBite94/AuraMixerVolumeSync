using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace AuraMixerVolumeSync;

/// <summary>
/// WPF Application entry point
/// </summary>
public partial class App : Application
{
    private TrayIconViewModel? _trayViewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Initialize tray icon with view model
        _trayViewModel = new TrayIconViewModel();
        var trayIcon = (Hardcodet.Wpf.TaskbarNotification.TaskbarIcon)FindResource("TrayIcon");
        trayIcon.DataContext = _trayViewModel;

        // Set ContextMenu DataContext (ContextMenus don't inherit DataContext automatically)
        if (trayIcon.ContextMenu != null)
        {
            trayIcon.ContextMenu.DataContext = _trayViewModel;
        }

        // Extract icon from executable
        try
        {
            var exePath = Environment.ProcessPath ??
                          Path.Combine(AppContext.BaseDirectory, "AuraMixerVolumeSync.exe");
            var icon = Icon.ExtractAssociatedIcon(exePath);
            if (icon != null)
            {
                trayIcon.Icon = icon;
            }
        }
        catch
        {
            // Icon will use default if extraction fails
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayViewModel?.Dispose();
        base.OnExit(e);
    }
}

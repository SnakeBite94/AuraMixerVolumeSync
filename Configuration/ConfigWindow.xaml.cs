using System.Windows;

namespace AuraMixerVolumeSync;

/// <summary>
/// Configuration window for Aura Mixer Volume Sync
/// </summary>
public partial class ConfigWindow : Window
{
    public ConfigWindow(AppSettings settings, SyncService? syncService = null)
    {
        InitializeComponent();

        var viewModel = new ConfigWindowViewModel(settings, syncService);
        viewModel.DialogResultRequested += (_, result) =>
        {
            DialogResult = result;
            Close();
        };

        DataContext = viewModel;

        // Refresh status when window loads
        Loaded += (_, _) => viewModel.RefreshStatus();
    }
}

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace AuraMixerVolumeSync;

/// <summary>
/// View model for the system tray icon
/// </summary>
public class TrayIconViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly AppSettings _settings;
    private SyncService? _syncService;
    private bool _syncEnabled;
    private bool _disposed;

    public TrayIconViewModel()
    {
        _settings = AppSettings.Load();
        _syncEnabled = _settings.SyncEnabled;

        // Initialize commands
        ToggleSyncCommand = new RelayCommand(ToggleSync);
        OpenConfigCommand = new RelayCommand(OpenConfig);
        ExitCommand = new RelayCommand(Exit);

        // Start sync if enabled
        if (_syncEnabled)
        {
            StartSyncService();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool SyncEnabled
    {
        get => _syncEnabled;
        set
        {
            if (SetProperty(ref _syncEnabled, value))
            {
                _settings.SyncEnabled = value;
                _settings.Save();
            }
        }
    }

    public ICommand ToggleSyncCommand { get; }
    public ICommand OpenConfigCommand { get; }
    public ICommand ExitCommand { get; }

    private void StartSyncService()
    {
        if (string.IsNullOrWhiteSpace(_settings.BearerToken))
        {
            ShowBalloonTip("Configuration Required", "Opening configuration dialog - please enter your Aura Mixer API settings.");
            OpenConfig();
            return;
        }

        _syncService?.Dispose();
        _syncService = new SyncService(_settings.ChannelName, _settings.BearerToken, _settings.DeviceName, _settings.Port);
        _syncService.StatusChanged += OnSyncStatusChanged;

        Task.Run(async () =>
        {
            try
            {
                await _syncService.StartAsync();
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Failed to start sync service: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        });
    }

    private void ToggleSync()
    {
        SyncEnabled = !SyncEnabled;

        if (SyncEnabled)
        {
            StartSyncService();
        }
        else
        {
            Task.Run(async () =>
            {
                if (_syncService != null)
                    await _syncService.StopAsync();
            });
        }
    }

    private void OpenConfig()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            // Show config window (don't stop sync - just show current state)
            var configWindow = new ConfigWindow(_settings, _syncService);
            if (configWindow.ShowDialog() == true)
            {
                // Settings saved - restart sync service with new settings
                var wasRunning = _syncService?.IsRunning ?? false;

                if (wasRunning)
                {
                    Task.Run(async () => await _syncService!.StopAsync()).Wait();
                }

                if (_settings.SyncEnabled)
                {
                    SyncEnabled = true;
                    StartSyncService();
                }
            }
            // If cancelled, keep sync running as-is
        });
    }

    private void Exit()
    {
        Application.Current.Shutdown();
    }

    private void OnSyncStatusChanged(object? sender, string status)
    {
        if (_settings.ShowNotifications)
        {
            ShowBalloonTip("Aura Mixer Sync", status);
        }
    }

    private void ShowBalloonTip(string title, string message)
    {
        // TaskbarIcon will handle balloon tips via its ShowBalloonTip method
        // We'll expose this via a custom event if needed
    }

    public void Dispose()
    {
        if (_disposed) return;

        _syncService?.Dispose();
        _disposed = true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}

using System.Windows.Forms;

namespace AuraMixerVolumeSync;

/// <summary>
/// System tray application that manages the sync service
/// </summary>
class TrayApplication : IDisposable
{
    private readonly NotifyIcon _trayIcon;
    private readonly AppSettings _settings;
    private SyncService? _syncService;
    private ToolStripMenuItem? _syncEnabledItem;
    private bool _disposed;

    public TrayApplication()
    {
        // Load settings
        _settings = AppSettings.Load();

        // Extract icon from executable (set via ApplicationIcon in .csproj)
        Icon? appIcon = null;
        try
        {
            var exePath = Environment.ProcessPath ??
                          Path.Combine(AppContext.BaseDirectory, "AuraMixerVolumeSync.exe");
            appIcon = Icon.ExtractAssociatedIcon(exePath);
        }
        catch
        {
            // Fallback to system icon if extraction fails
        }

        // Create tray icon
        _trayIcon = new NotifyIcon
        {
            Icon = appIcon ?? SystemIcons.Application,
            Text = "Aura Mixer Volume Sync",
            Visible = true
        };

        // Create context menu
        var contextMenu = new ContextMenuStrip();

        _syncEnabledItem = new ToolStripMenuItem("Sync Enabled", null, OnToggleSync)
        {
            Checked = _settings.SyncEnabled,
            CheckOnClick = true
        };

        var configureItem = new ToolStripMenuItem("Configure...", null, OnConfigure);
        var separator = new ToolStripSeparator();
        var exitItem = new ToolStripMenuItem("Exit", null, OnExit);

        contextMenu.Items.AddRange(new ToolStripItem[]
        {
            _syncEnabledItem,
            configureItem,
            separator,
            exitItem
        });

        _trayIcon.ContextMenuStrip = contextMenu;
        _trayIcon.DoubleClick += OnDoubleClick;

        // Initialize and start sync service
        if (_settings.SyncEnabled)
        {
            StartSyncService();
        }
    }

    private void StartSyncService()
    {
        // Validate settings before starting - open config if not configured
        if (string.IsNullOrWhiteSpace(_settings.BearerToken))
        {
            _trayIcon.ShowBalloonTip(3000, "Configuration Required",
                "Opening configuration dialog - please enter your Aura Mixer API settings.",
                ToolTipIcon.Info);
            OnConfigure(null, EventArgs.Empty);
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
                ShowError($"Failed to start sync service: {ex.Message}");
            }
        });
    }

    private void OnToggleSync(object? sender, EventArgs e)
    {
        if (sender is ToolStripMenuItem item)
        {
            _settings.SyncEnabled = item.Checked;
            _settings.Save();

            if (item.Checked)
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
    }

    private void OnConfigure(object? sender, EventArgs e)
    {
        // Stop sync before showing config
        var wasRunning = _syncService?.IsRunning ?? false;
        if (wasRunning)
        {
            Task.Run(async () => await _syncService!.StopAsync()).Wait();
        }

        // Show config dialog
        using var dialog = new ConfigDialog(_settings, _syncService);
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            // Restart sync service with new settings
            if (_settings.SyncEnabled && _syncEnabledItem != null)
            {
                _syncEnabledItem.Checked = true;
                StartSyncService();
            }
        }
        else if (wasRunning)
        {
            // Restore sync if it was running
            Task.Run(async () => await _syncService!.StartAsync());
        }
    }

    private void OnDoubleClick(object? sender, EventArgs e)
    {
        OnConfigure(sender, e);
    }

    private void OnExit(object? sender, EventArgs e)
    {
        _trayIcon.Visible = false;
        Application.Exit();
    }

    private void OnSyncStatusChanged(object? sender, string status)
    {
        if (_settings.ShowNotifications)
        {
            _trayIcon.ShowBalloonTip(2000, "Aura Mixer Sync", status, ToolTipIcon.Info);
        }
    }

    private void ShowError(string message)
    {
        MessageBox.Show(
            message,
            "Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    public void Dispose()
    {
        if (_disposed) return;

        _syncService?.Dispose();
        _trayIcon?.Dispose();
        _disposed = true;
    }
}

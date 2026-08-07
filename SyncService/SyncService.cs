namespace AuraMixerVolumeSync;

/// <summary>
/// Coordinates volume synchronization between Windows audio device and Aura Mixer
/// </summary>
public class SyncService : IDisposable
{
    private readonly WindowsAudioMonitor _audioMonitor;
    private readonly AuraGrpcClient _auraClient;
    private readonly string _channelName;
    private bool _isRunning;
    private bool _disposed;
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    public event EventHandler<string>? StatusChanged;

    public bool IsRunning => _isRunning;
    public DateTime LastSyncTime { get; private set; } = DateTime.MinValue;
    public int SyncCount { get; private set; }

    public SyncService(string channelName, string bearerToken, string deviceName = "VB-Audio Virtual Cable", int port = 51477)
    {
        _channelName = channelName;

        // Initialize components
        _audioMonitor = new WindowsAudioMonitor(deviceName);
        _auraClient = new AuraGrpcClient(bearerToken, $"http://127.0.0.1:{port}");

        // Subscribe to volume changes
        _audioMonitor.VolumeChanged += OnWindowsVolumeChanged;
    }

    public async Task StartAsync()
    {
        if (_isRunning) return;

        await _syncLock.WaitAsync();
        try
        {
            // Connect to Aura Mixer
            await _auraClient.ConnectAsync();
            RaiseStatus("Connected to Aura Mixer");

            // Use configured channel name
            RaiseStatus($"Using channel: {_channelName}");

            // Start monitoring Windows audio
            await _audioMonitor.StartMonitoringAsync();
            RaiseStatus("Monitoring VB-Cable volume");

            _isRunning = true;
            RaiseStatus("Sync started successfully");
        }
        catch (Exception ex)
        {
            _isRunning = false;
            RaiseStatus($"Error: {ex.Message}");
            throw;
        }
        finally
        {
            _syncLock.Release();
        }
    }

    public async Task StopAsync()
    {
        if (!_isRunning) return;

        await _syncLock.WaitAsync();
        try
        {
            _audioMonitor.StopMonitoring();
            _isRunning = false;
            RaiseStatus("Sync stopped");
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private async void OnWindowsVolumeChanged(object? sender, VolumeChangedEventArgs e)
    {
        if (!_isRunning) return;

        // Prevent concurrent syncs
        if (!await _syncLock.WaitAsync(0))
            return;

        try
        {
            // Convert Windows volume (0-1) to dB
            var volumeDb = AuraGrpcClient.WindowsVolumeToDb(e.VolumeLevel);

            // Handle muted state
            if (e.Muted)
            {
                volumeDb = -80.0f; // Effective mute in dB
            }

            // Sync to Aura Mixer
            await _auraClient.SetChannelFaderAsync(_channelName, volumeDb);

            // Update stats
            LastSyncTime = DateTime.Now;
            SyncCount++;

            // Log sync (optional, for debugging)
            var logMsg = $"[{DateTime.Now:HH:mm:ss}] Channel='{_channelName}' | WinVol={e.VolumeLevel:F3} ({e.VolumeLevel:P0}) → {volumeDb:F2} dB | Response=200 OK";
            Console.WriteLine(logMsg);
            System.Diagnostics.Debug.WriteLine(logMsg);
        }
        catch (Exception ex)
        {
            RaiseStatus($"Sync error: {ex.Message}");
            Console.WriteLine($"Error syncing volume: {ex}");
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private void RaiseStatus(string status)
    {
        StatusChanged?.Invoke(this, status);
    }

    public void Dispose()
    {
        if (_disposed) return;

        _audioMonitor?.Dispose();
        _auraClient?.Dispose();
        _syncLock?.Dispose();
        _disposed = true;
    }
}

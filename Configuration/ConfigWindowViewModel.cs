using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace AuraMixerVolumeSync;

/// <summary>
/// View model for the configuration window
/// </summary>
public class ConfigWindowViewModel : INotifyPropertyChanged
{
    private readonly AppSettings _settings;
    private readonly SyncService? _syncService;
    private readonly Dictionary<string, string> _channelMap = new();

    private string _statusText = "⚫ Sync stopped";
    private string _port = "51477";
    private string _bearerToken = "";
    private string? _selectedDevice;
    private string? _selectedChannel;
    private bool _autostartEnabled;
    private bool _showNotifications = true;
    private bool _channelPickerEnabled;

    public ConfigWindowViewModel(AppSettings settings, SyncService? syncService = null)
    {
        _settings = settings;
        _syncService = syncService;

        // Initialize collections
        AudioDevices = new ObservableCollection<string>();
        Channels = new ObservableCollection<string>();

        // Initialize commands
        RefreshDevicesCommand = new RelayCommand(RefreshDevices);
        LoadChannelsCommand = new AsyncRelayCommand(() => LoadChannelsAsync());
        TestConnectionCommand = new AsyncRelayCommand(TestConnectionAsync);
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(Cancel);

        // Load initial data
        LoadSettings();
        LoadAudioDevices();

        // Auto-load channels if we have token and port
        if (!string.IsNullOrWhiteSpace(_settings.BearerToken) && _settings.Port > 0)
        {
            _ = LoadChannelsAsync();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<bool>? DialogResultRequested;

    // Properties
    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public string Port
    {
        get => _port;
        set => SetProperty(ref _port, value);
    }

    public string BearerToken
    {
        get => _bearerToken;
        set => SetProperty(ref _bearerToken, value);
    }

    public string? SelectedDevice
    {
        get => _selectedDevice;
        set => SetProperty(ref _selectedDevice, value);
    }

    public string? SelectedChannel
    {
        get => _selectedChannel;
        set => SetProperty(ref _selectedChannel, value);
    }

    public bool AutostartEnabled
    {
        get => _autostartEnabled;
        set => SetProperty(ref _autostartEnabled, value);
    }

    public bool ShowNotifications
    {
        get => _showNotifications;
        set => SetProperty(ref _showNotifications, value);
    }

    public bool ChannelPickerEnabled
    {
        get => _channelPickerEnabled;
        set => SetProperty(ref _channelPickerEnabled, value);
    }

    public ObservableCollection<string> AudioDevices { get; }
    public ObservableCollection<string> Channels { get; }

    // Commands
    public ICommand RefreshDevicesCommand { get; }
    public ICommand LoadChannelsCommand { get; }
    public ICommand TestConnectionCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }

    private void LoadSettings()
    {
        Port = _settings.Port.ToString();
        BearerToken = _settings.BearerToken;
        AutostartEnabled = _settings.AutostartEnabled;
        ShowNotifications = _settings.ShowNotifications;
    }

    public void RefreshStatus()
    {
        StatusText = GetStatusText();
    }

    private string GetStatusText()
    {
        if (_syncService == null || !_syncService.IsRunning)
        {
            return "⚫ Sync stopped";
        }

        var lastSync = _syncService.LastSyncTime == DateTime.MinValue
            ? "Never"
            : _syncService.LastSyncTime.ToString("HH:mm:ss");

        return $"🟢 Syncing  |  Last sync: {lastSync}  |  Count: {_syncService.SyncCount}";
    }

    private void RefreshDevices()
    {
        LoadAudioDevices();
    }

    private void LoadAudioDevices()
    {
        try
        {
            AudioDevices.Clear();

            var deviceEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            deviceEnumerator.EnumAudioEndpoints(EDataFlow.eRender, DeviceState.DEVICE_STATE_ACTIVE, out var collection);
            collection.GetCount(out var count);

            for (uint i = 0; i < count; i++)
            {
                collection.Item(i, out var device);
                device.OpenPropertyStore(StorageAccessMode.STGM_READ, out var propertyStore);

                var propKey = new PropertyKey
                {
                    fmtid = new Guid(0xa45c254e, 0xdf1c, 0x4efd, 0x80, 0x20, 0x67, 0xd1, 0x46, 0xa8, 0x50, 0xe0),
                    pid = 14
                };

                propertyStore.GetValue(ref propKey, out var propVariant);
                var deviceName = System.Runtime.InteropServices.Marshal.PtrToStringUni(propVariant.ptr);
                Ole32.PropVariantClear(ref propVariant);

                if (!string.IsNullOrEmpty(deviceName))
                {
                    AudioDevices.Add(deviceName);
                }
            }

            // Select saved device, or default Windows device
            if (!string.IsNullOrEmpty(_settings.DeviceName) && AudioDevices.Contains(_settings.DeviceName))
            {
                SelectedDevice = _settings.DeviceName;
            }
            else
            {
                // Get Windows default playback device
                try
                {
                    deviceEnumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out var defaultDevice);
                    defaultDevice.OpenPropertyStore(StorageAccessMode.STGM_READ, out var propertyStore);

                    var propKey = new PropertyKey
                    {
                        fmtid = new Guid(0xa45c254e, 0xdf1c, 0x4efd, 0x80, 0x20, 0x67, 0xd1, 0x46, 0xa8, 0x50, 0xe0),
                        pid = 14
                    };

                    propertyStore.GetValue(ref propKey, out var propVariant);
                    var defaultDeviceName = System.Runtime.InteropServices.Marshal.PtrToStringUni(propVariant.ptr);
                    Ole32.PropVariantClear(ref propVariant);

                    if (!string.IsNullOrEmpty(defaultDeviceName) && AudioDevices.Contains(defaultDeviceName))
                    {
                        SelectedDevice = defaultDeviceName;
                    }
                    else if (AudioDevices.Count > 0)
                    {
                        SelectedDevice = AudioDevices[0];
                    }
                }
                catch
                {
                    // Fallback to first device
                    if (AudioDevices.Count > 0)
                    {
                        SelectedDevice = AudioDevices[0];
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to enumerate audio devices:\n{ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task LoadChannelsAsync()
    {
        if (string.IsNullOrWhiteSpace(BearerToken))
            return;

        if (!int.TryParse(Port, out int port) || port < 1 || port > 65535)
            return;

        try
        {
            var client = new AuraGrpcClient(BearerToken, $"http://127.0.0.1:{port}");
            await client.ConnectAsync();

            var channels = await client.GetChannelsAsync();

            _channelMap.Clear();
            Channels.Clear();

            foreach (var (id, name) in channels)
            {
                _channelMap[name] = id;
                Channels.Add(name);
            }

            if (Channels.Count > 0)
            {
                ChannelPickerEnabled = true;

                var savedId = _settings.ChannelName;
                var matchingName = _channelMap.FirstOrDefault(x => x.Value == savedId).Key;
                SelectedChannel = matchingName ?? Channels[0];
            }

            client.Dispose();
        }
        catch
        {
            // Silently fail - user can retry with 🔄 button
        }
    }

    private async Task TestConnectionAsync()
    {
        if (!int.TryParse(Port, out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show("Please enter a valid port number (1-65535).", "Invalid Port",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(BearerToken))
        {
            MessageBox.Show("Please enter the Bearer Token before testing.", "Missing Token",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrEmpty(SelectedChannel))
        {
            MessageBox.Show("Please select a channel first.\nClick 🔄 to discover available channels.",
                "No Channel Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var channelId = _channelMap[SelectedChannel];

            var testClient = new AuraGrpcClient(BearerToken, $"http://127.0.0.1:{port}");
            await testClient.ConnectAsync();

            await testClient.SetChannelFaderAsync(channelId, -20.0f);
            await Task.Delay(300);
            await testClient.SetChannelFaderAsync(channelId, +6.0f);
            await Task.Delay(300);
            await testClient.SetChannelFaderAsync(channelId, 0.0f);

            MessageBox.Show($"✓ Connection successful!\n\nChannel: {SelectedChannel}\nID: {channelId}\n\nDid you hear '{SelectedChannel}' volume change?\n(-20 dB → +6 dB → 0 dB)\n\nNote: The GUI fader won't move, but the volume should change audibly.",
                "Test Result", MessageBoxButton.OK, MessageBoxImage.Information);

            testClient.Dispose();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"✗ Connection failed!\n\nError: {ex.Message}\n\nMake sure:\n• Aura Mixer is running\n• Open API is enabled\n• Bearer Token is correct",
                "Test Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Save()
    {
        try
        {
            // Validate
            if (string.IsNullOrEmpty(SelectedChannel))
            {
                MessageBox.Show("Please select a channel.\n\nClick 🔄 to discover available channels.",
                    "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var channelId = _channelMap.GetValueOrDefault(SelectedChannel);
            if (string.IsNullOrEmpty(channelId))
            {
                MessageBox.Show("Channel ID not found. Please reload channels.",
                    "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(BearerToken))
            {
                MessageBox.Show("Please enter the Bearer Token from Aura Mixer.\n\nFind it in: Settings → Integrations",
                    "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(Port, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Please enter a valid port number (1-65535).",
                    "Invalid Port", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(SelectedDevice))
            {
                MessageBox.Show("Please select an audio device.\n\nClick 🔄 to load available devices.",
                    "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Save
            _settings.ChannelName = channelId;
            _settings.BearerToken = BearerToken;
            _settings.Port = port;
            _settings.DeviceName = SelectedDevice;
            _settings.AutostartEnabled = AutostartEnabled;
            _settings.ShowNotifications = ShowNotifications;
            _settings.Save();

            AutostartManager.SetAutostart(_settings.AutostartEnabled);

            MessageBox.Show("Settings saved successfully!\n\nThe app will restart the sync service with the new settings.",
                "Success", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResultRequested?.Invoke(this, true);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save settings:\n{ex.Message}",
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel()
    {
        DialogResultRequested?.Invoke(this, false);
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

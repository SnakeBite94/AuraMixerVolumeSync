using System.Windows.Forms;

namespace AuraMixerVolumeSync;

/// <summary>
/// Configuration dialog for channel name, bearer token, and autostart settings
/// </summary>
public class ConfigDialog : Form
{
    private readonly AppSettings _settings;
    private readonly SyncService? _syncService;
    private ComboBox _channelComboBox = null!;
    private Dictionary<string, string> _channelMap = new(); // Name -> ID
    private TextBox _bearerTokenTextBox = null!;
    private TextBox _portTextBox = null!;
    private ComboBox _deviceComboBox = null!;
    private CheckBox _autostartCheckBox = null!;
    private CheckBox _showNotificationsCheckBox = null!;
    private Button _saveButton = null!;
    private Button _cancelButton = null!;
    private Button _loadChannelsButton = null!;
    private Button _loadDevicesButton = null!;
    private Label _statusLabel = null!;

    public ConfigDialog(AppSettings settings, SyncService? syncService = null)
    {
        _settings = settings;
        _syncService = syncService;
        InitializeComponent();
        LoadSettings();
    }

    private void InitializeComponent()
    {
        // Form properties
        Text = "Aura Mixer Volume Sync - Configuration";
        Size = new System.Drawing.Size(450, 450);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        // Status Section
        var statusGroupBox = new GroupBox
        {
            Text = "Status",
            Location = new System.Drawing.Point(20, 10),
            Size = new System.Drawing.Size(390, 60),
            ForeColor = System.Drawing.Color.FromArgb(0, 120, 215)
        };
        Controls.Add(statusGroupBox);

        _statusLabel = new Label
        {
            Location = new System.Drawing.Point(10, 20),
            Size = new System.Drawing.Size(370, 35),
            AutoSize = false,
            Font = new System.Drawing.Font("Segoe UI", 9),
            Text = GetStatusText()
        };
        statusGroupBox.Controls.Add(_statusLabel);

        // Port Label
        var portLabel = new Label
        {
            Text = "API Port:",
            Location = new System.Drawing.Point(20, 80),
            Size = new System.Drawing.Size(100, 20),
            AutoSize = false
        };
        Controls.Add(portLabel);

        // Port TextBox
        _portTextBox = new TextBox
        {
            Location = new System.Drawing.Point(130, 77),
            Size = new System.Drawing.Size(100, 25),
            Text = "51477"
        };
        Controls.Add(_portTextBox);

        // Port help
        var portHelp = new Label
        {
            Text = "(Default: 51477)",
            Location = new System.Drawing.Point(240, 80),
            Size = new System.Drawing.Size(150, 20),
            ForeColor = System.Drawing.Color.Gray,
            AutoSize = false
        };
        Controls.Add(portHelp);

        // Device Name Label
        var deviceLabel = new Label
        {
            Text = "Audio Device:",
            Location = new System.Drawing.Point(20, 110),
            Size = new System.Drawing.Size(100, 20),
            AutoSize = false
        };
        Controls.Add(deviceLabel);

        // Device ComboBox
        _deviceComboBox = new ComboBox
        {
            Location = new System.Drawing.Point(130, 107),
            Size = new System.Drawing.Size(170, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        Controls.Add(_deviceComboBox);

        // Load Devices Button
        _loadDevicesButton = new Button
        {
            Text = "Refresh",
            Location = new System.Drawing.Point(310, 105),
            Size = new System.Drawing.Size(100, 30)
        };
        _loadDevicesButton.Click += LoadDevicesButton_Click;
        Controls.Add(_loadDevicesButton);

        // Bearer Token Label
        var tokenLabel = new Label
        {
            Text = "Bearer Token:",
            Location = new System.Drawing.Point(20, 140),
            Size = new System.Drawing.Size(400, 20),
            AutoSize = false
        };
        Controls.Add(tokenLabel);

        // Bearer Token TextBox
        _bearerTokenTextBox = new TextBox
        {
            Location = new System.Drawing.Point(20, 165),
            Size = new System.Drawing.Size(390, 25),
            PlaceholderText = "Paste from Aura Mixer → Settings → Integrations",
            UseSystemPasswordChar = false,
            Font = new System.Drawing.Font("Consolas", 9)
        };
        Controls.Add(_bearerTokenTextBox);

        // Channel Label
        var channelLabel = new Label
        {
            Text = "Channel:",
            Location = new System.Drawing.Point(20, 205),
            Size = new System.Drawing.Size(400, 20),
            AutoSize = false
        };
        Controls.Add(channelLabel);

        // Channel ComboBox
        _channelComboBox = new ComboBox
        {
            Location = new System.Drawing.Point(20, 230),
            Size = new System.Drawing.Size(345, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Enabled = false
        };
        Controls.Add(_channelComboBox);

        // Load Channels Button (reload icon)
        _loadChannelsButton = new Button
        {
            Text = "🔄",
            Location = new System.Drawing.Point(370, 228),
            Size = new System.Drawing.Size(22, 22),
            Font = new System.Drawing.Font("Segoe UI", 10),
            FlatStyle = FlatStyle.System
        };
        _loadChannelsButton.Click += LoadChannelsButton_Click;
        Controls.Add(_loadChannelsButton);

        // Help label
        var helpLabel = new Label
        {
            Text = "💡 Click 'Load Channels' to discover available channels",
            Location = new System.Drawing.Point(20, 260),
            Size = new System.Drawing.Size(390, 20),
            ForeColor = System.Drawing.Color.Gray,
            AutoSize = false
        };
        Controls.Add(helpLabel);

        // Autostart CheckBox
        _autostartCheckBox = new CheckBox
        {
            Text = "Start with Windows",
            Location = new System.Drawing.Point(20, 290),
            Size = new System.Drawing.Size(390, 25),
            AutoSize = false
        };
        Controls.Add(_autostartCheckBox);

        // Show Notifications CheckBox
        _showNotificationsCheckBox = new CheckBox
        {
            Text = "Show balloon notifications",
            Location = new System.Drawing.Point(20, 320),
            Size = new System.Drawing.Size(390, 25),
            AutoSize = false
        };
        Controls.Add(_showNotificationsCheckBox);

        // Test Button
        var testButton = new Button
        {
            Text = "Test Connection",
            Location = new System.Drawing.Point(20, 360),
            Size = new System.Drawing.Size(120, 30)
        };
        testButton.Click += TestButton_Click;
        Controls.Add(testButton);

        // Save Button
        _saveButton = new Button
        {
            Text = "Save",
            Location = new System.Drawing.Point(250, 360),
            Size = new System.Drawing.Size(80, 30),
            DialogResult = DialogResult.OK
        };
        _saveButton.Click += SaveButton_Click;
        Controls.Add(_saveButton);

        // Cancel Button
        _cancelButton = new Button
        {
            Text = "Cancel",
            Location = new System.Drawing.Point(340, 360),
            Size = new System.Drawing.Size(70, 30),
            DialogResult = DialogResult.Cancel
        };
        Controls.Add(_cancelButton);

        AcceptButton = _saveButton;
        CancelButton = _cancelButton;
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

    private void LoadSettings()
    {
        _bearerTokenTextBox.Text = _settings.BearerToken;
        _portTextBox.Text = _settings.Port.ToString();
        _autostartCheckBox.Checked = _settings.AutostartEnabled;
        _showNotificationsCheckBox.Checked = _settings.ShowNotifications;

        // Load available audio devices
        LoadAudioDevices();

        // If channel ID is set, show it in the combo (will be replaced when Load Channels is clicked)
        if (!string.IsNullOrEmpty(_settings.ChannelName))
        {
            _channelComboBox.Items.Add($"[Saved: {_settings.ChannelName}]");
            _channelComboBox.SelectedIndex = 0;
        }
    }

    private void LoadDevicesButton_Click(object? sender, EventArgs e)
    {
        LoadAudioDevices();
    }

    private void LoadAudioDevices()
    {
        try
        {
            _deviceComboBox.Items.Clear();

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
                    _deviceComboBox.Items.Add(deviceName);
                }
            }

            // Try to select the saved device
            if (!string.IsNullOrEmpty(_settings.DeviceName))
            {
                var index = _deviceComboBox.Items.IndexOf(_settings.DeviceName);
                if (index >= 0)
                {
                    _deviceComboBox.SelectedIndex = index;
                }
                else if (_deviceComboBox.Items.Count > 0)
                {
                    _deviceComboBox.SelectedIndex = 0;
                }
            }
            else if (_deviceComboBox.Items.Count > 0)
            {
                _deviceComboBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to enumerate audio devices:\n{ex.Message}",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private async void LoadChannelsButton_Click(object? sender, EventArgs e)
    {
        var bearerToken = _bearerTokenTextBox.Text.Trim();

        if (string.IsNullOrEmpty(bearerToken))
        {
            MessageBox.Show(
                "Please enter the Bearer Token first.",
                "Missing Token",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        if (!int.TryParse(_portTextBox.Text.Trim(), out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show(
                "Please enter a valid port number first.",
                "Invalid Port",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _loadChannelsButton.Enabled = false;
        _loadChannelsButton.Text = "Loading...";

        try
        {
            var client = new AuraGrpcClient(bearerToken, $"http://127.0.0.1:{port}");
            await client.ConnectAsync();

            var channels = await client.GetChannelsAsync();

            _channelMap.Clear();
            _channelComboBox.Items.Clear();

            foreach (var (id, name) in channels)
            {
                _channelMap[name] = id;
                _channelComboBox.Items.Add(name);
            }

            if (_channelComboBox.Items.Count > 0)
            {
                _channelComboBox.Enabled = true;

                // Try to select the previously saved channel
                var savedId = _settings.ChannelName;
                var matchingName = _channelMap.FirstOrDefault(x => x.Value == savedId).Key;
                if (matchingName != null)
                {
                    _channelComboBox.SelectedItem = matchingName;
                }
                else
                {
                    _channelComboBox.SelectedIndex = 0;
                }

                MessageBox.Show(
                    $"✓ Found {channels.Count} channel(s)!\n\nSelect your channel from the dropdown.",
                    "Channels Loaded",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(
                    "No channels found in Aura Mixer.",
                    "No Channels",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            client.Dispose();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to load channels:\n\n{ex.Message}\n\nMake sure:\n" +
                $"• Aura Mixer is running\n" +
                $"• Open API is enabled\n" +
                $"• Bearer Token is correct",
                "Load Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _loadChannelsButton.Enabled = true;
            _loadChannelsButton.Text = "Load Channels";
        }
    }


    private async void TestButton_Click(object? sender, EventArgs e)
    {
        var bearerToken = _bearerTokenTextBox.Text.Trim();

        if (!int.TryParse(_portTextBox.Text.Trim(), out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show(
                "Please enter a valid port number (1-65535).",
                "Invalid Port",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrEmpty(bearerToken))
        {
            MessageBox.Show(
                "Please enter the Bearer Token before testing.",
                "Missing Token",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        if (_channelComboBox.SelectedItem == null)
        {
            MessageBox.Show(
                "Please select a channel first.\nClick 'Load Channels' to discover available channels.",
                "No Channel Selected",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var selectedName = _channelComboBox.SelectedItem.ToString()!;
            var channelId = _channelMap[selectedName];

            var testClient = new AuraGrpcClient(bearerToken, $"http://127.0.0.1:{port}");
            await testClient.ConnectAsync();

            // Move fader through obvious positions to test
            await testClient.SetChannelFaderAsync(channelId, -20.0f);
            await Task.Delay(300);
            await testClient.SetChannelFaderAsync(channelId, +6.0f);
            await Task.Delay(300);
            await testClient.SetChannelFaderAsync(channelId, 0.0f);

            MessageBox.Show(
                $"✓ Connection successful!\n\n" +
                $"Channel: {selectedName}\n" +
                $"ID: {channelId}\n" +
                $"API responded with 200 OK\n\n" +
                $"Did the '{selectedName}' fader move?\n" +
                $"(-20 dB → +6 dB → 0 dB)",
                "Test Result",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            testClient.Dispose();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"✗ Connection failed!\n\n" +
                $"Error: {ex.Message}\n\n" +
                $"Make sure:\n" +
                $"• Aura Mixer is running\n" +
                $"• Open API is enabled\n" +
                $"• Bearer Token is correct",
                "Test Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        try
        {
            // Validate channel selection
            if (_channelComboBox.SelectedItem == null)
            {
                MessageBox.Show(
                    "Please select a channel.\n\n" +
                    "Click 'Load Channels' to discover available channels.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            var selectedName = _channelComboBox.SelectedItem.ToString()!;
            var channelId = _channelMap.GetValueOrDefault(selectedName);

            if (string.IsNullOrEmpty(channelId))
            {
                MessageBox.Show(
                    "Channel ID not found. Please reload channels.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            // Validate bearer token
            var bearerToken = _bearerTokenTextBox.Text.Trim();
            if (string.IsNullOrEmpty(bearerToken))
            {
                MessageBox.Show(
                    "Please enter the Bearer Token from Aura Mixer.\n\n" +
                    "Find it in: Settings → Integrations → Bearer Token",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            // Validate port
            if (!int.TryParse(_portTextBox.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show(
                    "Please enter a valid port number (1-65535).",
                    "Invalid Port",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            // Validate device selection
            if (_deviceComboBox.SelectedItem == null)
            {
                MessageBox.Show(
                    "Please select an audio device.\n\n" +
                    "Click 'Refresh' to load available devices.",
                    "Validation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            var deviceName = _deviceComboBox.SelectedItem.ToString()!;

            // Save settings (save the ID, not the name)
            _settings.ChannelName = channelId;
            _settings.BearerToken = bearerToken;
            _settings.Port = port;
            _settings.DeviceName = deviceName;
            _settings.AutostartEnabled = _autostartCheckBox.Checked;
            _settings.ShowNotifications = _showNotificationsCheckBox.Checked;
            _settings.Save();

            // Update autostart in registry
            AutostartManager.SetAutostart(_settings.AutostartEnabled);

            MessageBox.Show(
                "Settings saved successfully!\n\n" +
                "The app will restart the sync service with the new settings.",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to save settings:\n{ex.Message}",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            DialogResult = DialogResult.None;
        }
    }
}

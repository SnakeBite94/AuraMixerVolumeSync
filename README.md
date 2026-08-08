# Aura Mixer Volume Sync

Syncs any Windows audio device volume with Aura Mixer's loopback channel in real-time using Aura Mixer's gRPC API.

## Features

- ✅ Real-time volume sync: Windows audio device → Aura Mixer channel
- ✅ WPF UI with MVVM architecture
- ✅ System tray application (no console window)
- ✅ Uses Aura Mixer's official Open API (gRPC)
- ✅ Auto-discovery of audio devices and channels
- ✅ Configurable audio device and channel selection
- ✅ Live status display (sync state, last sync time, count)
- ✅ Low CPU usage (event-driven, not polling)
- ✅ Handles mute state
- ✅ Configurable balloon notifications

## Requirements

- **Windows 10/11**
- **.NET 10 Runtime** (or SDK for building)
- **Aura Mixer Premium** (v0.5.1-beta or newer; Open API is a Premium feature)
- **An audio loopback device** (e.g., VB-Audio Virtual Cable, or any other loopback)

## Setup Instructions

### 1. Install an Audio Loopback Device

Install **VB-Audio Virtual Cable** or use any other audio loopback device of your choice.

### 2. Enable Aura Mixer Open API

1. Open **Aura Mixer**
2. Go to **Settings → Integrations**
3. Enable **"Open API"**
4. Copy the **Bearer Token** (you'll need this in step 4)
5. Note the **Port** (default: 51477)

### 3. Configure Aura Mixer

1. Set your loopback device as your Windows default playback device (or just have it enabled)
2. In Aura Mixer, create a **Loopback channel** from your audio device
3. Route this channel to your desired outputs (multiple headphones/speakers for example)

### 4. Configure AuraMixerVolumeSync

1. Run **AuraMixerVolumeSync.exe**
2. The app will appear in your system tray
3. **Double-click the tray icon** (or right-click → Configure...)
4. The configuration window will automatically:
   - Load your **Windows default audio device**
   - Load available **channels** from Aura Mixer (if token is already saved)
   - Select your previously saved channel
5. On first run, enter:
   - **API Port**: 51477 (default)
   - **Audio Device**: Auto-selected to Windows default (or pick manually with ⟲ button)
   - **Bearer Token**: Paste from Aura Mixer → Settings → Integrations
6. Click the **⟲ button** next to Channel to discover available channels
7. Select your loopback channel from the dropdown
8. (Optional) Click **"Test Connection"** to verify (you'll hear the volume change)
9. Click **"Save"**

The app will now sync volume changes in real-time!

## Usage

**Double-click tray icon:**
- Opens configuration window with live status

**Right-click tray icon:**
- ✅ **Sync Enabled** - Toggle sync on/off
- ⚙️ **Configure...** - Open configuration dialog
- ❌ **Exit** - Close the application

**Configuration window:**
- 🟢 Live sync status (running/stopped, last sync time, count)
- Auto-loads channels and devices
- Test connection with audible feedback

## How It Works

```
  Windows Volume Slider (Configured Audio Device)
         ↓
  [Windows Core Audio API]
         ↓
  [WindowsAudioMonitor] - Detects volume changes
         ↓
  [SyncService] - Converts linear → dB
         ↓
  [AuraGrpcClient] - gRPC call
         ↓
  Aura Mixer API (HTTP/2 + Bearer auth)
         ↓
  Sets volume on selected channel fader in Aura Mixer
```

## Troubleshooting

### "Failed to connect to Aura Mixer"
- ✅ Check Aura Mixer is running
- ✅ Verify Open API is enabled in Settings → Integrations
- ✅ Verify the Bearer Token is correct (right-click tray icon → Configure...)
- ✅ Check port 51477 is accessible (localhost only)

### "Device 'XXX' not found"
- ✅ Make sure your audio device is enabled in Windows Sound settings
- ✅ Check the device name matches exactly (right-click tray icon → Configure... → Audio Device)
- ✅ Open Windows Sound settings to verify the exact device name
- ✅ Restart Windows if you just installed a new audio device

### "Bearer Token not configured"
- ✅ Right-click the tray icon → Configure...
- ✅ Paste your Bearer Token from Aura Mixer Settings → Integrations
- ✅ Make sure Open API is enabled in Aura Mixer

### Volume not syncing
- ✅ Check "Sync Enabled" is ON in tray menu
- ✅ Verify you selected the correct channel in Configure dialog
- ✅ Use "Test Connection" in Configure dialog to verify the setup
- ✅ Check Aura Mixer console for errors

## Building from Source

```bash
# Clone or download the project
cd AuraMixerVolumeSync

# Restore packages
dotnet restore

# Build (Debug)
dotnet build

# Build (Release)
dotnet build -c Release

# Publish single-file executable
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true

# Output: bin\Release\net10.0-windows\win-x64\publish\AuraMixerVolumeSync.exe
```

## Technical Details

- **UI Framework**: WPF MVVM
- **gRPC Protocol**: HTTP/2 with Bearer token authentication
- **Windows Audio API**: Core Audio COM interfaces (IAudioEndpointVolumeCallback)
- **Volume Conversion**: Linear (0-1) → dB using `20 * log10(volume)`
- **Threading**: Async/await with SemaphoreSlim for sync safety
- **Tray Icon**: Hardcodet.NotifyIcon.Wpf (v2.0.0)

## Known Limitations

- ⚠️ One-way sync only (Windows → Aura, not Aura → Windows)
- ⚠️ Aura Mixer GUI faders don't update visually (but volume does change - this is an Aura Mixer limitation)

## Credits

- Inspired by [volume_control_for_voicemeeter](https://github.com/not-holar/volume_control_for_voicemeeter) by not-holar
- **Aura Mixer** by Ngs - https://aura-mixer.com
- **Hardcodet.NotifyIcon.Wpf** - WPF tray icon library
- **gRPC** by Google

## License

MIT License - Free to use and modify

---

**Note**: This is an unofficial third-party tool. Not affiliated with Aura Mixer developers.

For support, issues, or contributions, visit the project repository.

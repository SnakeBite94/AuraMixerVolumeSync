# Aura Mixer Volume Sync

Syncs any Windows audio device volume with Aura Mixer's loopback channel in real-time using Aura Mixer's gRPC API.

## Features

- ✅ Real-time volume sync: Windows audio device → Aura Mixer channel
- ✅ System tray application (no console window)
- ✅ Uses Aura Mixer's official Open API (gRPC)
- ✅ Configurable audio device and channel selection
- ✅ Low CPU usage (event-driven, not polling)
- ✅ Handles mute state

## Requirements

- **Windows 10/11**
- **.NET 10 Runtime** (or SDK for building)
- **Aura Mixer** (v0.5.1-beta or newer)
- **An audio loopback device** (e.g., VB-Audio Virtual Cable, or any other loopback)
- **Aura Mixer Open API enabled** (Premium feature)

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
3. Route this channel to your desired outputs

### 4. Configure AuraMixerVolumeSync

1. Run **AuraMixerVolumeSync.exe**
2. The app will appear in your system tray
3. **Right-click the tray icon → Configure...**
4. Enter:
   - **API Port**: 51477 (or your custom port)
   - **Audio Device**: Name of your loopback device (e.g., "VB-Audio Virtual Cable")
   - **Bearer Token**: Paste from Aura Mixer → Settings → Integrations
5. Click **"Load Channels"** to discover available Aura channels
6. Select your loopback channel from the dropdown
7. (Optional) Click **"Test Connection"** to verify the setup
8. Click **"Save"**

The app will now sync volume changes in real-time!

## Usage

**Right-click tray icon:**
- ✅ **Sync Enabled** - Toggle sync on/off
- ⚙️ **Configure...** - Open configuration dialog to change settings
- ❌ **Exit** - Close the application

**Double-click tray icon:**
- Shows sync status and statistics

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
  Sets selected channel fader in Aura Mixer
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

# Build
dotnet build

# Run
dotnet run
```

## Project Structure

```
AuraMixerVolumeSync/
├── Program.cs              - Main entry & tray app
├── WindowsAudioMonitor.cs  - Windows volume listener (COM API)
├── AuraGrpcClient.cs       - gRPC client for Aura Mixer
├── SyncService.cs          - Sync coordination
├── Protos/
│   └── channels.proto      - gRPC service definition
└── api-discovery/
    └── 00-API-INFO.md      - API documentation from decompiling
```

## Technical Details

- **gRPC Protocol**: HTTP/2 with Bearer token authentication
- **Windows Audio API**: Core Audio COM interfaces (IAudioEndpointVolumeCallback)
- **Volume Conversion**: Linear (0-1) → dB using `20 * log10(volume)`
- **Threading**: Async/await with SemaphoreSlim for sync safety

## Known Limitations

- ⚠️ One-way sync only (Windows → Aura, not Aura → Windows)
- ⚠️ Requires Aura Mixer Premium (Open API feature)

## Future Enhancements

- [ ] Bidirectional sync (Aura → Windows too)
- [ ] Multiple device support
- [ ] Sync presets/profiles

## Credits

- **Aura Mixer** by Ngs - https://aura-mixer.com
- **VB-Audio Virtual Cable** by VB-Audio Software
- **gRPC** by Google

## License

MIT License - Free to use and modify

---

**Note**: This is an unofficial third-party tool. Not affiliated with Aura Mixer developers.

For support, issues, or contributions, visit the project repository.

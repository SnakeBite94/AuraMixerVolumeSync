using System.Runtime.InteropServices;

namespace AuraMixerVolumeSync;

/// <summary>
/// Monitors Windows audio device volume changes using Core Audio API
/// </summary>
public class WindowsAudioMonitor : IDisposable
{
    private readonly string _deviceName;
    private IMMDeviceEnumerator? _deviceEnumerator;
    private IMMDevice? _device;
    private IAudioEndpointVolume? _endpointVolume;
    private AudioEndpointVolumeCallback? _callback;
    private bool _disposed;

    public event EventHandler<VolumeChangedEventArgs>? VolumeChanged;

    public WindowsAudioMonitor(string deviceName = "VB-Audio Virtual Cable")
    {
        _deviceName = deviceName;
    }

    public async Task StartMonitoringAsync()
    {
        await Task.Run(() =>
        {
            // Create device enumerator
            _deviceEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();

            // Find the target device (VB-Cable)
            _device = FindDeviceByName(_deviceName);
            if (_device == null)
            {
                throw new InvalidOperationException($"Device '{_deviceName}' not found");
            }

            // Get endpoint volume interface
            var iid = typeof(IAudioEndpointVolume).GUID;
            _device.Activate(ref iid, 0, IntPtr.Zero, out var obj);
            _endpointVolume = (IAudioEndpointVolume)obj;

            // Register volume change callback
            _callback = new AudioEndpointVolumeCallback(this);
            _endpointVolume.RegisterControlChangeNotify(_callback);
        });
    }

    public void StopMonitoring()
    {
        if (_endpointVolume != null && _callback != null)
        {
            _endpointVolume.UnregisterControlChangeNotify(_callback);
        }
    }

    private IMMDevice? FindDeviceByName(string name)
    {
        if (_deviceEnumerator == null) return null;

        _deviceEnumerator.EnumAudioEndpoints(EDataFlow.eRender, DeviceState.DEVICE_STATE_ACTIVE, out var collection);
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
            var deviceName = Marshal.PtrToStringUni(propVariant.ptr);
            Ole32.PropVariantClear(ref propVariant);

            if (deviceName != null && deviceName.Contains(name, StringComparison.OrdinalIgnoreCase))
            {
                return device;
            }
        }

        return null;
    }

    internal void OnVolumeChanged(float volumeLevel, bool muted)
    {
        VolumeChanged?.Invoke(this, new VolumeChangedEventArgs(volumeLevel, muted));
    }

    public void Dispose()
    {
        if (_disposed) return;

        StopMonitoring();

        if (_endpointVolume != null) Marshal.ReleaseComObject(_endpointVolume);
        if (_device != null) Marshal.ReleaseComObject(_device);
        if (_deviceEnumerator != null) Marshal.ReleaseComObject(_deviceEnumerator);

        _disposed = true;
    }

    // COM callback implementation
    private class AudioEndpointVolumeCallback : IAudioEndpointVolumeCallback
    {
        private readonly WindowsAudioMonitor _monitor;

        public AudioEndpointVolumeCallback(WindowsAudioMonitor monitor)
        {
            _monitor = monitor;
        }

        public int OnNotify(IntPtr pNotify)
        {
            var data = Marshal.PtrToStructure<AudioVolumeNotificationData>(pNotify);
            _monitor.OnVolumeChanged(data.fMasterVolume, data.bMuted);
            return 0;
        }
    }
}

public class VolumeChangedEventArgs : EventArgs
{
    public float VolumeLevel { get; }
    public bool Muted { get; }

    public VolumeChangedEventArgs(float volumeLevel, bool muted)
    {
        VolumeLevel = volumeLevel;
        Muted = muted;
    }
}

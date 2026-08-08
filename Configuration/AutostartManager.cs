using System.IO;

namespace AuraMixerVolumeSync;

/// <summary>
/// Manages Windows autostart via Registry
/// </summary>
public static class AutostartManager
{
    private const string RegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "AuraMixerVolumeSync";

    public static bool IsAutostartEnabled()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegistryKey, false);
            return key?.GetValue(AppName) != null;
        }
        catch
        {
            return false;
        }
    }

    public static void SetAutostart(bool enabled)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegistryKey, true);
            if (key == null) return;

            if (enabled)
            {
                var exePath = Environment.ProcessPath ??
                              Path.Combine(AppContext.BaseDirectory, "AuraMixerVolumeSync.exe");
                key.SetValue(AppName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(AppName, false);
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to set autostart: {ex.Message}", ex);
        }
    }
}

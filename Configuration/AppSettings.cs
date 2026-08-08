using System.IO;
using System.Text.Json;

namespace AuraMixerVolumeSync;

/// <summary>
/// Application settings stored in %LOCALAPPDATA%\AuraMixerVolumeSync\settings.json
/// </summary>
public class AppSettings
{
    public string ChannelName { get; set; } = "Mix";
    public string BearerToken { get; set; } = "";
    public int Port { get; set; } = 51477;
    public string DeviceName { get; set; } = "VB-Audio Virtual Cable";
    public bool AutostartEnabled { get; set; } = false;
    public bool SyncEnabled { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AuraMixerVolumeSync",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load settings: {ex.Message}");
        }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (directory != null && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to save settings: {ex.Message}");
            throw;
        }
    }
}

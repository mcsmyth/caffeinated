using System.Text.Json;
using System.Text.Json.Serialization;

namespace Amphetamine;

internal sealed class AppSettings
{
    public bool KeepDisplayOn { get; set; } = true;
    public bool StartWithWindows { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public DrinkStyle DrinkStyle { get; set; } = DrinkStyle.Mix;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Caffeinated");

    public static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded is not null)
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults if the settings file is missing or unreadable.
        }

        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(SettingsDirectory);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, JsonOptions));
    }
}

using System.Text.Json;

namespace GE_WikiCreator.Services;

public class AppSettings
{
    public string WikiBaseUrl { get; set; } = "";
    public string DefaultLocale { get; set; } = "de";
    public string DefaultErstelltVon { get; set; } = Environment.UserName;
}

/// <summary>
/// Speichert nicht-geheime Einstellungen (z. B. die Wiki-URL) als einfache JSON-Datei
/// im AppData-Ordner. Der API-Token gehört NICHT hierher, sondern in TokenStorage.
/// </summary>
public static class SettingsStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "GE_WikiCreator", "settings.json");

    public static AppSettings Load()
    {
        if (!File.Exists(FilePath))
            return new AppSettings();

        var json = File.ReadAllText(FilePath);
        return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(FilePath, json);
    }
}

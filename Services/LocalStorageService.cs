using System.Text.Json;
using Velvet.Models;

namespace Velvet.Services;

public class LocalStorageService
{
    private static readonly string AppDataPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Velvet");

    private static string GetFilePath(string fileName) => Path.Combine(AppDataPath, fileName);

    static LocalStorageService()
    {
        Directory.CreateDirectory(AppDataPath);
    }

    private static async Task<T?> LoadAsync<T>(string fileName) where T : class
    {
        var path = GetFilePath(fileName);
        if (!File.Exists(path)) return default;
        try
        {
            var json = await File.ReadAllTextAsync(path);
            return JsonSerializer.Deserialize<T>(json);
        }
        catch { return default; }
    }

    private static async Task SaveAsync<T>(string fileName, T data)
    {
        var path = GetFilePath(fileName);
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = false });
        await File.WriteAllTextAsync(path, json);
    }

    // My List
    public static Task<List<MediaItem>?> LoadMyListAsync()
        => LoadAsync<List<MediaItem>>("mylist.json");

    public static Task SaveMyListAsync(List<MediaItem> list)
        => SaveAsync("mylist.json", list);

    // Continue Watching
    public static Task<List<ContinueWatchingEntry>?> LoadContinueWatchingAsync()
        => LoadAsync<List<ContinueWatchingEntry>>("continue_watching.json");

    public static Task SaveContinueWatchingAsync(List<ContinueWatchingEntry> list)
        => SaveAsync("continue_watching.json", list);

    // Settings
    public static Task<AppSettings?> LoadSettingsAsync()
        => LoadAsync<AppSettings>("settings.json");

    public static Task SaveSettingsAsync(AppSettings settings)
        => SaveAsync("settings.json", settings);
}

public class AppSettings
{
    public string Language { get; set; } = "en";
    public bool AutoPlay { get; set; } = true;
    public string MenuStyle { get; set; } = "classic";
}

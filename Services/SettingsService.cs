using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using RhythmChartEditor.Models;
using RhythmChartEditor.Utilities;

namespace RhythmChartEditor.Services;

public class SettingsService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };
    public static readonly string DefaultPath = Path.Combine(AppContext.BaseDirectory, "settings.json");

    public AppSettings Load(string? path = null)
    {
        path ??= DefaultPath;
        if (!File.Exists(path)) return new AppSettings();

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            GlobalLogger.LogException(ex, System.Reflection.MethodBase.GetCurrentMethod().Name);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings, string? path = null)
    {
        path ??= DefaultPath;
        File.WriteAllText(path, JsonSerializer.Serialize(settings, Options));
    }
}

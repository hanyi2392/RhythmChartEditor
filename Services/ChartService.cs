using System.IO;
using System.Text.Json;
using RhythmChartEditor.Models;

namespace RhythmChartEditor.Services;

public class ChartService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public Chart Load(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Chart>(json) ?? new Chart();
    }

    public void Save(Chart chart, string path)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(chart, Options));
    }
}

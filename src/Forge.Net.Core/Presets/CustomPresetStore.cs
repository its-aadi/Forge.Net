namespace Forge.Net.Core.Presets;

using System.Text.Json;

public sealed record CustomPresetDefinition(
    string Name,
    string Description,
    string ProjectType,
    string TargetFramework,
    IReadOnlyList<string> FeatureIds);

public static class CustomPresetStore
{
    private static readonly string StoreDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge.Net");

    private static readonly string StorePath = Path.Combine(StoreDirectory, "presets.json");

    public static IReadOnlyList<CustomPresetDefinition> Load()
    {
        try
        {
            if (!File.Exists(StorePath))
                return [];

            var json = File.ReadAllText(StorePath);
            return JsonSerializer.Deserialize<List<CustomPresetDefinition>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static void Save(IReadOnlyList<CustomPresetDefinition> presets)
    {
        Directory.CreateDirectory(StoreDirectory);
        var json = JsonSerializer.Serialize(presets, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(StorePath, json);
    }

    public static void Upsert(CustomPresetDefinition preset)
    {
        var presets = Load()
            .Where(p => !p.Name.Equals(preset.Name, StringComparison.OrdinalIgnoreCase))
            .Append(preset)
            .ToList();
        Save(presets);
    }
}

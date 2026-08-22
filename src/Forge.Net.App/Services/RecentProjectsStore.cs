namespace Forge.Net.App.Services;

using System.IO;

public sealed record RecentProjectEntry(string Path, string Name, DateTime LastOpened);

public static class RecentProjectsStore
{
    private static readonly string StoreDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge.Net");

    private static readonly string StorePath = Path.Combine(StoreDirectory, "recent.json");
    private const int MaxEntries = 10;

    public static IReadOnlyList<RecentProjectEntry> Load()
    {
        try
        {
            if (!File.Exists(StorePath))
                return [];

            var json = File.ReadAllText(StorePath);
            var entries = System.Text.Json.JsonSerializer.Deserialize<List<RecentProjectEntry>>(json);
            return entries ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static void Add(string solutionPath)
    {
        var fullPath = Path.GetFullPath(solutionPath);
        var name = Path.GetFileNameWithoutExtension(fullPath);
        var entries = Load()
            .Where(e => !e.Path.Equals(fullPath, StringComparison.OrdinalIgnoreCase))
            .Prepend(new RecentProjectEntry(fullPath, name, DateTime.UtcNow))
            .Take(MaxEntries)
            .ToList();

        Directory.CreateDirectory(StoreDirectory);
        var json = System.Text.Json.JsonSerializer.Serialize(entries, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(StorePath, json);
    }
}

namespace Forge.Net.Core.Tasks;

public static class DbContextPatcher
{
    public static string? ApplyDbSetPatch(string existingContent, string entityName, string projectName)
    {
        var plural = Pluralize(entityName);
        var dbSetLine = $"    public DbSet<{entityName}> {plural} => Set<{entityName}>();";
        if (existingContent.Contains(dbSetLine, StringComparison.Ordinal) ||
            existingContent.Contains($"DbSet<{entityName}>", StringComparison.Ordinal))
            return existingContent;

        var usingLine = $"using {projectName}.Domain.Entities;";
        if (!existingContent.Contains(usingLine, StringComparison.Ordinal))
        {
            var namespaceIndex = existingContent.IndexOf("namespace ", StringComparison.Ordinal);
            if (namespaceIndex > 0)
                existingContent = existingContent.Insert(namespaceIndex, usingLine + Environment.NewLine + Environment.NewLine);
        }

        const string injectMarker = "// FORGE:INJECT";
        var markerIndex = existingContent.IndexOf(injectMarker, StringComparison.Ordinal);
        if (markerIndex >= 0)
        {
            var lineEnd = existingContent.IndexOf('\n', markerIndex);
            if (lineEnd < 0) lineEnd = existingContent.Length;
            return existingContent.Insert(lineEnd, Environment.NewLine + dbSetLine);
        }

        var classClose = FindAppDbContextClassInsertPoint(existingContent);
        if (classClose < 0)
            return null;

        return existingContent.Insert(classClose, dbSetLine + Environment.NewLine);
    }

    private static int FindAppDbContextClassInsertPoint(string content)
    {
        var classIndex = content.IndexOf("class AppDbContext", StringComparison.Ordinal);
        if (classIndex < 0)
            return -1;

        var braceStart = content.IndexOf('{', classIndex);
        if (braceStart < 0)
            return -1;

        var depth = 0;
        for (var i = braceStart; i < content.Length; i++)
        {
            if (content[i] == '{') depth++;
            else if (content[i] == '}')
            {
                depth--;
                if (depth == 0)
                    return i;
            }
        }

        return -1;
    }

    private static string Pluralize(string name)
    {
        if (name.EndsWith('y') && name.Length > 1 && !"aeiou".Contains(char.ToLowerInvariant(name[^2])))
            return name[..^1] + "ies";
        if (name.EndsWith('s') || name.EndsWith('x') || name.EndsWith('z') ||
            name.EndsWith("ch", StringComparison.Ordinal) || name.EndsWith("sh", StringComparison.Ordinal))
            return name + "es";
        return name + "s";
    }
}

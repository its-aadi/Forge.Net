namespace Forge.Net.Core.Tasks;

using System.Text.RegularExpressions;
using Forge.Net.Core.Analysis;

public static class FilePatchers
{
    private static readonly Regex PackageRefRegex = new(
        @"<PackageReference\s+Include\s*=\s*""([^""]+)""",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static string? MergePatch(
        string relativePath,
        string existingContent,
        string patchContent,
        ForgeProjectContext context)
    {
        var normalized = relativePath.Replace('\\', '/');

        if (normalized.EndsWith("AppDbContext.cs", StringComparison.OrdinalIgnoreCase))
        {
            if (patchContent.Contains("// FORGE:ONMODEL", StringComparison.Ordinal))
                return ApplyOnModelCreating(existingContent);

            if (patchContent.Contains("// FORGE:IMPLEMENTS", StringComparison.Ordinal))
                return ApplyDbContextImplements(existingContent, context.ProjectName);

            var entityName = ExtractEntityFromDbSetPatch(patchContent);
            if (entityName is not null)
                return DbContextPatcher.ApplyDbSetPatch(existingContent, entityName, context.ProjectName);
        }

        if (normalized.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            return ApplyCsprojPackagePatch(existingContent, patchContent, context);

        if (patchContent.Contains("// FORGE:INJECT", StringComparison.Ordinal))
            return ApplyInjectMarker(existingContent, patchContent);

        if (patchContent.Contains("// FORGE:IMPLEMENTS", StringComparison.Ordinal))
            return ApplyInterfaceImplements(existingContent, patchContent);

        return null;
    }

    private static string ApplyOnModelCreating(string existingContent)
    {
        if (existingContent.Contains("OnModelCreating(ModelBuilder", StringComparison.Ordinal))
            return existingContent;

        const string marker = "// FORGE:ONMODEL";
        var markerIndex = existingContent.IndexOf(marker, StringComparison.Ordinal);
        var methodBody = """
            protected override void OnModelCreating(ModelBuilder modelBuilder)
            {
                modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
                base.OnModelCreating(modelBuilder);
            }
            """;

        if (markerIndex >= 0)
        {
            var classClose = existingContent.LastIndexOf('}', existingContent.Length - 1);
            return existingContent.Insert(classClose, Environment.NewLine + "    " + methodBody.Replace("\n", Environment.NewLine + "    ") + Environment.NewLine);
        }

        var insertAt = existingContent.LastIndexOf('}');
        return insertAt < 0 ? existingContent : existingContent.Insert(insertAt, Environment.NewLine + "    " + methodBody + Environment.NewLine);
    }

    public static string ApplyInjectMarker(string existingContent, string patchContent)
    {
        const string injectMarker = "// FORGE:INJECT";
        var injectIndex = patchContent.IndexOf(injectMarker, StringComparison.Ordinal);
        if (injectIndex < 0)
            return existingContent;

        var injection = patchContent[(injectIndex + injectMarker.Length)..].TrimStart('\r', '\n');
        if (existingContent.Contains(injection.Trim(), StringComparison.Ordinal))
            return existingContent;

        var existingIndex = existingContent.IndexOf(injectMarker, StringComparison.Ordinal);
        if (existingIndex >= 0)
        {
            var lineEnd = existingContent.IndexOf('\n', existingIndex);
            if (lineEnd < 0) lineEnd = existingContent.Length;
            return existingContent.Insert(lineEnd, Environment.NewLine + injection);
        }

        var returnIndex = existingContent.LastIndexOf("return services;", StringComparison.Ordinal);
        if (returnIndex >= 0)
            return existingContent.Insert(returnIndex, injection + Environment.NewLine + "        ");

        return existingContent;
    }

    private static string ApplyDbContextImplements(string existingContent, string projectName)
    {
        var interfaceName = $"{projectName}.Application.Common.Interfaces.IApplicationDbContext";
        if (existingContent.Contains(interfaceName, StringComparison.Ordinal))
            return existingContent;

        var usingLine = $"using {projectName}.Application.Common.Interfaces;";
        if (!existingContent.Contains(usingLine, StringComparison.Ordinal))
        {
            var nsIndex = existingContent.IndexOf("namespace ", StringComparison.Ordinal);
            if (nsIndex > 0)
                existingContent = existingContent.Insert(nsIndex, usingLine + Environment.NewLine + Environment.NewLine);
        }

        const string target = "public sealed class AppDbContext : DbContext";
        if (existingContent.Contains("AppDbContext : DbContext, IApplicationDbContext", StringComparison.Ordinal))
            return existingContent;

        return existingContent.Replace(
            target,
            "public sealed class AppDbContext : DbContext, IApplicationDbContext",
            StringComparison.Ordinal);
    }

    private static string ApplyInterfaceImplements(string existingContent, string patchContent) =>
        existingContent;

    private static string ApplyCsprojPackagePatch(
        string existingContent,
        string patchContent,
        ForgeProjectContext context)
    {
        var packageMatch = Regex.Match(patchContent, @"Include\s*=\s*""([^""]+)""");
        if (!packageMatch.Success)
            return existingContent;

        var packageId = packageMatch.Groups[1].Value;
        if (PackageRefRegex.IsMatch(existingContent) &&
            existingContent.Contains($"Include=\"{packageId}\"", StringComparison.OrdinalIgnoreCase))
            return existingContent;

        var versionMatch = Regex.Match(patchContent, @"Version\s*=\s*""([^""]+)""");
        var version = versionMatch.Success ? versionMatch.Groups[1].Value : ResolveEfVersion(context.Framework.Moniker);
        var line = $"    <PackageReference Include=\"{packageId}\" Version=\"{version}\" />";

        var itemGroupIndex = existingContent.LastIndexOf("</ItemGroup>", StringComparison.Ordinal);
        if (itemGroupIndex < 0)
            return existingContent + Environment.NewLine + line + Environment.NewLine;

        return existingContent.Insert(itemGroupIndex, line + Environment.NewLine + "  ");
    }

    private static string ResolveEfVersion(string tfm) => tfm switch
    {
        "netcoreapp3.1" => "3.1.32",
        "net5.0" => "5.0.17",
        "net6.0" => "6.0.36",
        "net7.0" => "7.0.20",
        "net8.0" => "8.0.11",
        "net9.0" => "9.0.0",
        "net10.0" => "10.0.0",
        _ => "8.0.11"
    };

    private static string? ExtractEntityFromDbSetPatch(string patchContent)
    {
        var dbSetIndex = patchContent.IndexOf("DbSet<", StringComparison.Ordinal);
        if (dbSetIndex < 0)
            return null;

        var start = dbSetIndex + "DbSet<".Length;
        var end = patchContent.IndexOf('>', start);
        return end < 0 ? null : patchContent[start..end];
    }
}

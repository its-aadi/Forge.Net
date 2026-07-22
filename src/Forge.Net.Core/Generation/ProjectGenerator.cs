namespace Forge.Net.Core.Generation;

using System.Text;
using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Validation;

public interface IBaselineContributor
{
    void ContributeBaseline(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments);
}

public sealed class ProjectGenerator
{
    private readonly FeatureRegistry _features;
    private readonly IBaselineContributor _baseline;

    public ProjectGenerator(FeatureRegistry features, IBaselineContributor baseline)
    {
        _features = features;
        _baseline = baseline;
    }

    public ScaffoldResult Generate(ScaffoldOptions options)
    {
        var validation = ScaffoldValidator.Validate(options);
        if (!validation.IsValid)
            return ScaffoldResult.Failed(validation.Errors, validation.Warnings);

        var files = new List<GeneratedFile>();
        var packages = new List<PackageReferenceSpec>();
        var fragments = new HostFragments();

        _baseline.ContributeBaseline(options, files, packages, fragments);

        var packs = _features.ResolveSelected(options);
        foreach (var pack in packs)
            pack.Contribute(options, files, packages, fragments);

        var useSwagger = options.ProjectType == ProjectType.WebApi;
        if (options.IsLegacyHost)
        {
            files.Add(new GeneratedFile(
                $"src/{options.HostProjectName}/Program.cs",
                HostComposer.ComposeLegacyProgram(options, fragments)));
            files.Add(new GeneratedFile(
                $"src/{options.HostProjectName}/Startup.cs",
                HostComposer.ComposeLegacyStartup(options, fragments, useSwagger)));
        }
        else
        {
            files.Add(new GeneratedFile(
                $"src/{options.HostProjectName}/Program.cs",
                HostComposer.ComposeModernProgram(options, fragments, useSwagger)));
        }

        MergePackages(files, options, packages, PackageTarget.Host,
            $"src/{options.HostProjectName}/{options.HostProjectName}.csproj");
        MergePackages(files, options, packages, PackageTarget.Application,
            $"src/{options.ProjectName}.Application/{options.ProjectName}.Application.csproj");
        MergePackages(files, options, packages, PackageTarget.Infrastructure,
            $"src/{options.ProjectName}.Infrastructure/{options.ProjectName}.Infrastructure.csproj");

        MergeAppsettings(files, options, fragments);
        MergeApplicationDi(files, options, fragments);
        MergeInfrastructureDi(files, options, fragments);
        MergeSolutionProjects(files, options, fragments);

        Directory.CreateDirectory(options.SolutionRoot);
        var written = new List<string>();
        foreach (var file in files.OrderBy(f => f.RelativePath, StringComparer.OrdinalIgnoreCase))
        {
            var fullPath = Path.Combine(options.SolutionRoot, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(fullPath, file.Content);
            written.Add(fullPath);
        }

        return ScaffoldResult.Succeeded(options.SolutionRoot, written, validation.Warnings);
    }

    private static void MergePackages(
        List<GeneratedFile> files,
        ScaffoldOptions options,
        List<PackageReferenceSpec> packages,
        PackageTarget target,
        string csprojPath)
    {
        var index = files.FindIndex(f => f.RelativePath.Equals(csprojPath, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;

        var distinct = packages
            .Where(p => p.Target == target)
            .GroupBy(p => p.PackageId, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(p => p.PackageId)
            .ToList();

        if (distinct.Count == 0) return;

        var packageXml = string.Join(Environment.NewLine,
            distinct.Select(p =>
                $"    <PackageReference Include=\"{p.PackageId}\" Version=\"{p.Version}\" />"));

        var content = files[index].Content.Replace(
            "</Project>",
            $"  <ItemGroup>{Environment.NewLine}{packageXml}{Environment.NewLine}  </ItemGroup>{Environment.NewLine}</Project>");

        files[index] = files[index] with { Content = content };
    }

    private static void MergeAppsettings(
        List<GeneratedFile> files,
        ScaffoldOptions options,
        HostFragments fragments)
    {
        if (fragments.AppsettingsSections.Count == 0) return;

        var path = $"src/{options.HostProjectName}/appsettings.json";
        var index = files.FindIndex(f => f.RelativePath.Equals(path, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;

        var content = files[index].Content.TrimEnd();
        if (content.EndsWith('}'))
        {
            var sections = string.Join("," + Environment.NewLine,
                fragments.AppsettingsSections.Select(s => "  " + s.Trim().TrimStart(',').TrimEnd(',')));
            content = content[..^1].TrimEnd().TrimEnd(',') + "," + Environment.NewLine + sections + Environment.NewLine + "}";
            files[index] = files[index] with { Content = content };
        }
    }

    private static void MergeApplicationDi(
        List<GeneratedFile> files,
        ScaffoldOptions options,
        HostFragments fragments)
    {
        if (fragments.ApplicationDiLines.Count == 0 && fragments.ApplicationDiUsings.Count == 0)
            return;

        var path = $"src/{options.ProjectName}.Application/DependencyInjection.cs";
        var index = files.FindIndex(f => f.RelativePath.Equals(path, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;

        var usings = string.Join(Environment.NewLine,
            fragments.ApplicationDiUsings.Distinct().OrderBy(x => x).Select(u => $"using {u};"));
        var body = string.Join(Environment.NewLine,
            fragments.ApplicationDiLines.Select(l => "            " + l.Trim()));

        files[index] = files[index] with
        {
            Content =
                $$"""
                using Microsoft.Extensions.DependencyInjection;
                {{usings}}

                namespace {{options.ProjectName}}.Application;

                public static class DependencyInjection
                {
                    public static IServiceCollection AddApplication(this IServiceCollection services)
                    {
                {{body}}
                        return services;
                    }
                }
                """
        };
    }

    private static void MergeInfrastructureDi(
        List<GeneratedFile> files,
        ScaffoldOptions options,
        HostFragments fragments)
    {
        if (fragments.InfrastructureDiLines.Count == 0 && fragments.InfrastructureDiUsings.Count == 0)
            return;

        var path = $"src/{options.ProjectName}.Infrastructure/DependencyInjection.cs";
        var index = files.FindIndex(f => f.RelativePath.Equals(path, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;

        var usings = string.Join(Environment.NewLine,
            fragments.InfrastructureDiUsings.Distinct().OrderBy(x => x).Select(u => $"using {u};"));
        var body = string.Join(Environment.NewLine,
            fragments.InfrastructureDiLines.Select(l => "            " + l.Trim()));

        files[index] = files[index] with
        {
            Content =
                $$"""
                using Microsoft.Extensions.Configuration;
                using Microsoft.Extensions.DependencyInjection;
                {{usings}}

                namespace {{options.ProjectName}}.Infrastructure;

                public static class DependencyInjection
                {
                    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
                    {
                {{body}}
                        return services;
                    }
                }
                """
        };
    }

    private static void MergeSolutionProjects(
        List<GeneratedFile> files,
        ScaffoldOptions options,
        HostFragments fragments)
    {
        if (fragments.SolutionProjects.Count == 0) return;

        var slnPath = $"{options.ProjectName}.sln";
        var index = files.FindIndex(f => f.RelativePath.Equals(slnPath, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;

        var content = files[index].Content;
        var projectEntries = new StringBuilder();
        var configEntries = new StringBuilder();
        var nestedEntries = new StringBuilder();
        var folderGuids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var project in fragments.SolutionProjects)
        {
            var projectGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
            var path = project.RelativeCsprojPath.Replace('/', '\\');
            var folderName = project.SolutionFolderName;

            if (!folderGuids.TryGetValue(folderName, out var folderGuid))
            {
                folderGuid = TryFindSolutionFolderGuid(content, folderName)
                             ?? Guid.NewGuid().ToString("B").ToUpperInvariant();
                folderGuids[folderName] = folderGuid;

                if (TryFindSolutionFolderGuid(content, folderName) is null)
                {
                    projectEntries.AppendLine(
                        "Project(\"{2150E333-8FDC-42A3-9474-1A3956D46DE8}\") = \"" +
                        folderName + "\", \"" + folderName + "\", \"" + folderGuid + "\"");
                    projectEntries.AppendLine("EndProject");
                }
            }

            projectEntries.AppendLine(
                "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = \"" +
                project.ProjectName + "\", \"" + path + "\", \"" + projectGuid + "\"");
            projectEntries.AppendLine("EndProject");

            configEntries.AppendLine($"\t\t{projectGuid}.Debug|Any CPU.ActiveCfg = Debug|Any CPU");
            configEntries.AppendLine($"\t\t{projectGuid}.Debug|Any CPU.Build.0 = Debug|Any CPU");
            configEntries.AppendLine($"\t\t{projectGuid}.Release|Any CPU.ActiveCfg = Release|Any CPU");
            configEntries.AppendLine($"\t\t{projectGuid}.Release|Any CPU.Build.0 = Release|Any CPU");
            nestedEntries.AppendLine($"\t\t{projectGuid} = {folderGuid}");
        }

        var globalIndex = content.IndexOf("\r\nGlobal\r\n", StringComparison.Ordinal);
        if (globalIndex < 0)
            globalIndex = content.IndexOf("\nGlobal\n", StringComparison.Ordinal);

        if (globalIndex >= 0)
            content = content.Insert(globalIndex, "\r\n" + projectEntries.ToString().TrimEnd() + "\r\n");

        const string sectionEnd = "\tEndGlobalSection";
        var projectConfigHeader = "GlobalSection(ProjectConfigurationPlatforms)";
        var configHeaderIndex = content.IndexOf(projectConfigHeader, StringComparison.Ordinal);
        if (configHeaderIndex >= 0)
        {
            var endIndex = content.IndexOf(sectionEnd, configHeaderIndex, StringComparison.Ordinal);
            if (endIndex >= 0)
                content = content.Insert(endIndex, configEntries.ToString());
        }

        const string nestedHeader = "GlobalSection(NestedProjects) = preSolution";
        var nestedIndex = content.IndexOf(nestedHeader, StringComparison.Ordinal);
        if (nestedIndex >= 0)
        {
            var nestedEnd = content.IndexOf(sectionEnd, nestedIndex, StringComparison.Ordinal);
            if (nestedEnd >= 0)
                content = content.Insert(nestedEnd, nestedEntries.ToString());
        }
        else
        {
            content = content.Replace(
                "EndGlobal",
                "\tGlobalSection(NestedProjects) = preSolution\r\n" +
                nestedEntries +
                "\tEndGlobalSection\r\nEndGlobal");
        }

        files[index] = files[index] with { Content = content };
    }

    private static string? TryFindSolutionFolderGuid(string solutionContent, string folderName)
    {
        var marker = $"] = \"{folderName}\", \"{folderName}\", \"";
        var idx = solutionContent.IndexOf(marker, StringComparison.Ordinal);
        if (idx < 0) return null;

        var guidStart = idx + marker.Length;
        var guidEnd = solutionContent.IndexOf('"', guidStart);
        return guidEnd < 0 ? null : solutionContent[guidStart..guidEnd];
    }
}

public sealed record ScaffoldResult(
    bool Success,
    string? SolutionRoot,
    IReadOnlyList<string> WrittenFiles,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings)
{
    public static ScaffoldResult Succeeded(string root, IReadOnlyList<string> files, IReadOnlyList<string> warnings) =>
        new(true, root, files, [], warnings);

    public static ScaffoldResult Failed(IReadOnlyList<string> errors, IReadOnlyList<string> warnings) =>
        new(false, null, [], errors, warnings);
}

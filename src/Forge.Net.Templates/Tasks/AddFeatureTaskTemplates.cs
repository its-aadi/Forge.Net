namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Features;
using Forge.Net.Core.Generation;
using Forge.Net.Core.Packaging;
using Forge.Net.Core.Models;
using Forge.Net.Core.Tasks;

public static class AddFeatureTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(
        ForgeProjectContext context,
        AddFeatureTaskOptions options,
        IFeaturePack pack)
    {
        if (context.HasFeature(options.FeatureId))
            return [];

        var scaffold = context.ToScaffoldOptions([options.FeatureId]);
        var files = new List<GeneratedFile>();
        var packages = new List<PackageReferenceSpec>();
        var fragments = new HostFragments();

        pack.Contribute(scaffold, files, packages, fragments);

        var ops = files
            .Select(f => new TaskFileOperation(f.RelativePath, f.Content, IsPatch: false))
            .ToList();

        foreach (var line in fragments.ApplicationDiLines)
        {
            ops.Add(new TaskFileOperation(
                $"src/{context.ProjectName}.Application/DependencyInjection.cs",
                "// FORGE:INJECT\n" + line,
                IsPatch: true));
        }

        foreach (var line in fragments.InfrastructureDiLines)
        {
            ops.Add(new TaskFileOperation(
                $"src/{context.ProjectName}.Infrastructure/DependencyInjection.cs",
                "// FORGE:INJECT\n" + line,
                IsPatch: true));
        }

        foreach (var package in packages)
        {
            var csproj = package.Target switch
            {
                PackageTarget.Host => $"src/{context.HostProjectName}/{context.HostProjectName}.csproj",
                PackageTarget.Application => $"src/{context.ProjectName}.Application/{context.ProjectName}.Application.csproj",
                PackageTarget.Infrastructure => $"src/{context.ProjectName}.Infrastructure/{context.ProjectName}.Infrastructure.csproj",
                _ => null
            };

            if (csproj is null)
                continue;

            var version = string.IsNullOrWhiteSpace(package.Version)
                ? PackageVersionMap.Resolve(package.PackageId, scaffold.Framework)
                : package.Version;
            ops.Add(new TaskFileOperation(
                csproj,
                $"""<PackageReference Include="{package.PackageId}" Version="{version}" />""",
                IsPatch: true));
        }

        return ops;
    }
}

public static class ForgeProjectContextExtensions
{
    public static ScaffoldOptions ToScaffoldOptions(
        this ForgeProjectContext context,
        IReadOnlyList<string>? selectedFeatures = null) =>
        new()
        {
            ProjectName = context.ProjectName,
            OutputFolder = Path.GetDirectoryName(context.SolutionRoot)!,
            ProjectType = context.ProjectType,
            TargetFramework = context.TargetFramework,
            SelectedFeatures = selectedFeatures ?? context.EnabledFeatures.ToList()
        };
}

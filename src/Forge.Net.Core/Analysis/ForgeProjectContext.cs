namespace Forge.Net.Core.Analysis;

using Forge.Net.Core.Models;

public sealed class ForgeProjectContext
{
    public required string ProjectName { get; init; }
    public required string SolutionRoot { get; init; }
    public required string SolutionPath { get; init; }
    public required ProjectType ProjectType { get; init; }
    public required TargetFrameworkId TargetFramework { get; init; }
    public required TargetFrameworkInfo Framework { get; init; }
    public required IReadOnlyList<string> EnabledFeatures { get; init; }

    public string HostProjectName =>
        ProjectType == ProjectType.WebApi ? $"{ProjectName}.Api" : $"{ProjectName}.Web";

    public string DomainProjectPath =>
        Path.Combine(SolutionRoot, "src", $"{ProjectName}.Domain");

    public string ApplicationProjectPath =>
        Path.Combine(SolutionRoot, "src", $"{ProjectName}.Application");

    public string InfrastructureProjectPath =>
        Path.Combine(SolutionRoot, "src", $"{ProjectName}.Infrastructure");

    public string HostProjectPath =>
        Path.Combine(SolutionRoot, "src", HostProjectName);

    public bool IsLegacyHost => Framework.IsLegacyHost;

    public bool HasMediatR => HasFeature(FeatureIds.MediatR);
    public bool HasEfCore => HasFeature(FeatureIds.EfCore);
    public bool HasFluentValidation => HasFeature(FeatureIds.FluentValidation);

    public bool HasFeature(string featureId) =>
        EnabledFeatures.Contains(featureId, StringComparer.OrdinalIgnoreCase);
}

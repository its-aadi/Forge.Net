namespace Forge.Net.Core.Models;

public enum PackageTarget
{
    Host,
    Application,
    Infrastructure
}

public sealed record GeneratedFile(string RelativePath, string Content);

public sealed record PackageReferenceSpec(
    string PackageId,
    string? Version = null,
    PackageTarget Target = PackageTarget.Host);

public sealed record SolutionProjectContribution(
    string ProjectName,
    string RelativeCsprojPath,
    string SolutionFolderName);

public sealed class HostFragments
{
    public List<string> Usings { get; } = [];
    public List<string> ConfigureServices { get; } = [];
    public List<string> ConfigurePipelineEarly { get; } = [];
    public List<string> ConfigurePipeline { get; } = [];
    public List<string> ConfigurePipelineLate { get; } = [];
    public List<string> EndpointMaps { get; } = [];
    public List<string> AppsettingsSections { get; } = [];
    public List<string> HostBuilderExtensions { get; } = [];
    public List<string> ApplicationDiLines { get; } = [];
    public List<string> ApplicationDiUsings { get; } = [];
    public List<string> InfrastructureDiLines { get; } = [];
    public List<string> InfrastructureDiUsings { get; } = [];
    public List<SolutionProjectContribution> SolutionProjects { get; } = [];
}

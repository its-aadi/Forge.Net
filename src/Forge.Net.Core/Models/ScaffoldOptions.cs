namespace Forge.Net.Core.Models;

public sealed class ScaffoldOptions
{
    public required string ProjectName { get; init; }
    public required string OutputFolder { get; init; }
    public required ProjectType ProjectType { get; init; }
    public required TargetFrameworkId TargetFramework { get; init; }
    public IReadOnlyList<string> SelectedFeatures { get; init; } = [];

    public string SolutionRoot => Path.Combine(OutputFolder, ProjectName);
    public string HostProjectName => ProjectType == ProjectType.WebApi ? $"{ProjectName}.Api" : $"{ProjectName}.Web";
    public string HostFolderName => ProjectType == ProjectType.WebApi ? "Api" : "Web";
    public TargetFrameworkInfo Framework => TargetFrameworks.Get(TargetFramework);
    public bool IsLegacyHost => Framework.IsLegacyHost;
}

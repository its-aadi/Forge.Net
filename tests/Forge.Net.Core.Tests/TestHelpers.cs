using Forge.Net.Core.Features;
using Forge.Net.Core.Generation;
using Forge.Net.Core.Models;

namespace Forge.Net.Core.Tests;

internal static class TestHelpers
{
    public static string CreateTempDir(string prefix = "Forge.NetTests_")
    {
        var path = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    public static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // ignore cleanup failures
        }
    }

    public static ScaffoldOptions Options(
        string? projectName = "Demo",
        string? outputFolder = null,
        ProjectType projectType = ProjectType.WebApi,
        TargetFrameworkId tfm = TargetFrameworkId.Net8,
        params string[] features) =>
        new()
        {
            ProjectName = projectName ?? "Demo",
            OutputFolder = outputFolder ?? CreateTempDir(),
            ProjectType = projectType,
            TargetFramework = tfm,
            SelectedFeatures = features
        };

    public static void ContributePack(
        IFeaturePack pack,
        ScaffoldOptions options,
        out List<GeneratedFile> files,
        out List<PackageReferenceSpec> packages,
        out HostFragments fragments)
    {
        files = [];
        packages = [];
        fragments = new HostFragments();
        pack.Contribute(options, files, packages, fragments);
    }
}

internal sealed class FakeBaseline : IBaselineContributor
{
    private readonly Action<ScaffoldOptions, List<GeneratedFile>, List<PackageReferenceSpec>, HostFragments> _contribute;

    public FakeBaseline(Action<ScaffoldOptions, List<GeneratedFile>, List<PackageReferenceSpec>, HostFragments> contribute) =>
        _contribute = contribute;

    public void ContributeBaseline(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments) =>
        _contribute(options, files, hostPackages, hostFragments);
}

internal sealed class StubFeaturePack : IFeaturePack
{
    private readonly Action<ScaffoldOptions, List<GeneratedFile>, List<PackageReferenceSpec>, HostFragments>? _contribute;

    public StubFeaturePack(
        FeatureDescriptor descriptor,
        Action<ScaffoldOptions, List<GeneratedFile>, List<PackageReferenceSpec>, HostFragments>? contribute = null)
    {
        Descriptor = descriptor;
        _contribute = contribute;
    }

    public FeatureDescriptor Descriptor { get; }

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments) =>
        _contribute?.Invoke(options, files, hostPackages, hostFragments);
}

namespace Forge.Net.Core.Features;

using Forge.Net.Core.Models;

public interface IFeaturePack
{
    FeatureDescriptor Descriptor { get; }

    bool Supports(ProjectType projectType) =>
        Descriptor.SupportedProjectTypes.Contains(projectType);

    bool Supports(ScaffoldOptions options) =>
        Supports(options.ProjectType) &&
        (Descriptor.MinimumFrameworkId is null ||
         options.TargetFramework >= Descriptor.MinimumFrameworkId.Value);

    void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments);
}

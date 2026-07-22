namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;

public sealed class HealthChecksPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.HealthChecks,
        "Health checks",
        "Exposes a /health endpoint for readiness monitoring.",
        [ProjectType.WebApi, ProjectType.Mvc]);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        if (options.IsLegacyHost)
            hostFragments.ConfigureServices.Add("services.AddHealthChecks();");
        else
            hostFragments.ConfigureServices.Add("builder.Services.AddHealthChecks();");

        hostFragments.EndpointMaps.Add("app.MapHealthChecks(\"/health\");");
    }
}

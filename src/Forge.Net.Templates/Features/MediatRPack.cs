namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;

public sealed class MediatRPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.MediatR,
        "MediatR",
        "CQRS-style request/handler pipeline in Application.",
        [ProjectType.WebApi, ProjectType.Mvc],
        FeatureCategory.CrossCutting);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        hostPackages.Add(new PackageReferenceSpec(
            "MediatR",
            PackageVersionMap.Resolve("MediatR", options.Framework),
            PackageTarget.Application));

        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Application/Features/Ping/PingQuery.cs",
            $$"""
            using MediatR;

            namespace {{options.ProjectName}}.Application.Features.Ping;

            public sealed record PingQuery(string Message) : IRequest<string>;

            public sealed class PingQueryHandler : IRequestHandler<PingQuery, string>
            {
                public System.Threading.Tasks.Task<string> Handle(PingQuery request, System.Threading.CancellationToken cancellationToken) =>
                    System.Threading.Tasks.Task.FromResult($"Pong: {request.Message}");
            }
            """));

        // MediatR 12+ uses AddMediatR(cfg => cfg.RegisterServicesFromAssembly(...))
        // MediatR 9-11 uses AddMediatR(Assembly...)
        var isLegacyMediatr = options.TargetFramework is TargetFrameworkId.NetCore31 or TargetFrameworkId.Net5 or TargetFrameworkId.Net6;

        hostFragments.ApplicationDiUsings.Add("MediatR");
        hostFragments.ApplicationDiUsings.Add("System.Reflection");
        if (isLegacyMediatr)
        {
            hostFragments.ApplicationDiLines.Add(
                "services.AddMediatR(Assembly.GetExecutingAssembly());");
        }
        else
        {
            hostFragments.ApplicationDiLines.Add(
                "services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));");
        }
    }
}

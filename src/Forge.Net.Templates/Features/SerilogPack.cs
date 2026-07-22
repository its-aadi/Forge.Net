namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;

public sealed class SerilogPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.Serilog,
        "Serilog",
        "Structured logging with console and rolling file sinks.",
        [ProjectType.WebApi, ProjectType.Mvc]);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        hostPackages.Add(new PackageReferenceSpec(
            "Serilog.AspNetCore",
            PackageVersionMap.Resolve("Serilog.AspNetCore", options.Framework)));
        hostPackages.Add(new PackageReferenceSpec(
            "Serilog.Sinks.File",
            PackageVersionMap.Resolve("Serilog.Sinks.File", options.Framework)));

        hostFragments.Usings.Add("Serilog");

        if (options.IsLegacyHost)
        {
            hostFragments.HostBuilderExtensions.Add(
                ".UseSerilog((context, services, configuration) => configuration.ReadFrom.Configuration(context.Configuration).Enrich.FromLogContext().WriteTo.Console().WriteTo.File(\"logs/log-.txt\", rollingInterval: RollingInterval.Day))");
            hostFragments.ConfigurePipeline.Add("app.UseSerilogRequestLogging();");
        }
        else
        {
            hostFragments.ConfigureServices.Insert(0,
                """
                builder.Host.UseSerilog((context, services, configuration) =>
                {
                    configuration
                        .ReadFrom.Configuration(context.Configuration)
                        .ReadFrom.Services(services)
                        .Enrich.FromLogContext()
                        .WriteTo.Console()
                        .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day);
                });
                """);
            hostFragments.ConfigurePipeline.Add("app.UseSerilogRequestLogging();");
        }

        hostFragments.AppsettingsSections.Add(
            """
            "Serilog": {
                "MinimumLevel": {
                  "Default": "Information",
                  "Override": {
                    "Microsoft": "Warning",
                    "System": "Warning"
                  }
                }
              }
            """);
    }
}

namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;

public sealed class ApiVersioningPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.ApiVersioning,
        "API versioning",
        "ASP.NET API versioning with versioned explorers for Swagger.",
        [ProjectType.WebApi],
        FeatureCategory.ApiOnly);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        var isLegacyVersioning = options.Framework.Id is TargetFrameworkId.NetCore31 or TargetFrameworkId.Net5;

        if (isLegacyVersioning)
        {
            hostPackages.Add(new PackageReferenceSpec(
                "Microsoft.AspNetCore.Mvc.Versioning",
                PackageVersionMap.Resolve("Microsoft.AspNetCore.Mvc.Versioning", options.Framework)));
            hostPackages.Add(new PackageReferenceSpec(
                "Microsoft.AspNetCore.Mvc.Versioning.ApiExplorer",
                PackageVersionMap.Resolve("Microsoft.AspNetCore.Mvc.Versioning.ApiExplorer", options.Framework)));

            hostFragments.Usings.Add("Microsoft.AspNetCore.Mvc");
            hostFragments.Usings.Add("Microsoft.AspNetCore.Mvc.Versioning");

            var services = options.IsLegacyHost
                ? """
                  services.AddApiVersioning(options =>
                              {
                                  options.DefaultApiVersion = new ApiVersion(1, 0);
                                  options.AssumeDefaultVersionWhenUnspecified = true;
                                  options.ReportApiVersions = true;
                              });
                          services.AddVersionedApiExplorer(options =>
                              {
                                  options.GroupNameFormat = "'v'VVV";
                                  options.SubstituteApiVersionInUrl = true;
                              });
                  """
                : """
                  builder.Services.AddApiVersioning(options =>
                  {
                      options.DefaultApiVersion = new ApiVersion(1, 0);
                      options.AssumeDefaultVersionWhenUnspecified = true;
                      options.ReportApiVersions = true;
                  });
                  builder.Services.AddVersionedApiExplorer(options =>
                  {
                      options.GroupNameFormat = "'v'VVV";
                      options.SubstituteApiVersionInUrl = true;
                  });
                  """;

            foreach (var line in services.Replace("\r\n", "\n").Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(line))
                    hostFragments.ConfigureServices.Add(line.TrimEnd());
            }
        }
        else
        {
            hostPackages.Add(new PackageReferenceSpec(
                "Asp.Versioning.Mvc",
                PackageVersionMap.Resolve("Asp.Versioning.Mvc", options.Framework)));
            hostPackages.Add(new PackageReferenceSpec(
                "Asp.Versioning.Mvc.ApiExplorer",
                PackageVersionMap.Resolve("Asp.Versioning.Mvc.ApiExplorer", options.Framework)));

            hostFragments.Usings.Add("Asp.Versioning");

            var services = """
                builder.Services.AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                }).AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });
                """;

            // Legacy host with net6+ shouldn't happen; if IsLegacyHost false:
            if (options.IsLegacyHost)
            {
                services = """
                    services.AddApiVersioning(options =>
                                {
                                    options.DefaultApiVersion = new ApiVersion(1, 0);
                                    options.AssumeDefaultVersionWhenUnspecified = true;
                                    options.ReportApiVersions = true;
                                }).AddApiExplorer(options =>
                                {
                                    options.GroupNameFormat = "'v'VVV";
                                    options.SubstituteApiVersionInUrl = true;
                                });
                    """;
            }

            foreach (var line in services.Replace("\r\n", "\n").Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(line))
                    hostFragments.ConfigureServices.Add(line.TrimEnd());
            }
        }

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Controllers/VersionedController.cs",
            isLegacyVersioning
                ? $$"""
                    using Microsoft.AspNetCore.Mvc;

                    namespace {{options.HostProjectName}}.Controllers;

                    [ApiController]
                    [ApiVersion("1.0")]
                    [Route("api/v{version:apiVersion}/[controller]")]
                    public class VersionedController : ControllerBase
                    {
                        [HttpGet]
                        public IActionResult Get() => Ok(new { version = "1.0" });
                    }
                    """
                : $$"""
                    using Asp.Versioning;
                    using Microsoft.AspNetCore.Mvc;

                    namespace {{options.HostProjectName}}.Controllers;

                    [ApiController]
                    [ApiVersion("1.0")]
                    [Route("api/v{version:apiVersion}/[controller]")]
                    public class VersionedController : ControllerBase
                    {
                        [HttpGet]
                        public IActionResult Get() => Ok(new { version = "1.0" });
                    }
                    """));
    }
}

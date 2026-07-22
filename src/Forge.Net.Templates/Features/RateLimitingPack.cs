namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;

public sealed class RateLimitingPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.RateLimiting,
        "Rate limiting",
        "Fixed-window rate limiter (requires .NET 7+).",
        [ProjectType.WebApi],
        FeatureCategory.ApiOnly,
        TargetFrameworkId.Net7);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        hostFragments.Usings.Add("System.Threading.RateLimiting");
        hostFragments.Usings.Add("Microsoft.AspNetCore.RateLimiting");
        hostFragments.Usings.Add("Microsoft.AspNetCore.Http");

        foreach (var line in """
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddFixedWindowLimiter("fixed", limiter =>
                {
                    limiter.PermitLimit = 100;
                    limiter.Window = TimeSpan.FromMinutes(1);
                    limiter.QueueLimit = 0;
                });
            });
            """.Replace("\r\n", "\n").Split('\n'))
        {
            if (!string.IsNullOrWhiteSpace(line))
                hostFragments.ConfigureServices.Add(line.TrimEnd());
        }

        hostFragments.ConfigurePipeline.Add("app.UseRateLimiter();");
    }
}

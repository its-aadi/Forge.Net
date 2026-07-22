namespace Forge.Net.Templates;

using Forge.Net.Core.Features;
using Forge.Net.Core.Generation;
using Forge.Net.Templates.Baseline;
using Forge.Net.Templates.Features;

public static class ScaffoldingServices
{
    public static FeatureRegistry CreateFeatureRegistry() =>
        new(CreateFeaturePacks());

    public static IReadOnlyList<IFeaturePack> CreateFeaturePacks() =>
    [
        new ExceptionMiddlewarePack(),
        new ResponseMiddlewarePack(),
        new SerilogPack(),
        new JwtPack(),
        new ApiVersioningPack(),
        new CorsPack(),
        new HealthChecksPack(),
        new FluentValidationPack(),
        new MediatRPack(),
        new EfCorePack(),
        new RateLimitingPack(),
        new DockerPack(),
        new UnitTestsPack()
    ];

    public static ProjectGenerator CreateGenerator() =>
        new(CreateFeatureRegistry(), new BaselineContributor());
}

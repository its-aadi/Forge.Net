namespace Forge.Net.Core.Presets;

using Forge.Net.Core.Models;

public enum PresetId
{
    Minimal,
    ApiProduction,
    InternalService
}

public sealed record ScaffoldPreset(
    PresetId Id,
    string Name,
    string Description,
    IReadOnlyList<ProjectType> SupportedProjectTypes,
    IReadOnlyList<string> FeatureIds);

public static class PresetCatalog
{
    public static IReadOnlyList<ScaffoldPreset> All { get; } =
    [
        new(
            PresetId.Minimal,
            "Minimal",
            "Baseline Clean Architecture only.",
            [ProjectType.WebApi, ProjectType.Mvc],
            []),
        new(
            PresetId.ApiProduction,
            "API Production",
            "Exception, response wrapper, Serilog, JWT, versioning, CORS, health, rate limiting, FluentValidation.",
            [ProjectType.WebApi],
            [
                FeatureIds.ExceptionMiddleware,
                FeatureIds.ResponseMiddleware,
                FeatureIds.Serilog,
                FeatureIds.Jwt,
                FeatureIds.ApiVersioning,
                FeatureIds.Cors,
                FeatureIds.HealthChecks,
                FeatureIds.RateLimiting,
                FeatureIds.FluentValidation
            ]),
        new(
            PresetId.InternalService,
            "Internal Service",
            "Exception, Serilog, health, FluentValidation, MediatR, EF Core.",
            [ProjectType.WebApi, ProjectType.Mvc],
            [
                FeatureIds.ExceptionMiddleware,
                FeatureIds.Serilog,
                FeatureIds.HealthChecks,
                FeatureIds.FluentValidation,
                FeatureIds.MediatR,
                FeatureIds.EfCore
            ])
    ];

    public static IReadOnlyList<ScaffoldPreset> For(ProjectType projectType) =>
        All.Where(p => p.SupportedProjectTypes.Contains(projectType)).ToList();

    public static ScaffoldPreset Get(PresetId id) =>
        All.First(p => p.Id == id);

    public static ScaffoldPreset? TryParse(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        return All.FirstOrDefault(p =>
            p.Id.ToString().Equals(name, StringComparison.OrdinalIgnoreCase) ||
            p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<string> ResolveFeatureIds(
        ScaffoldPreset preset,
        ProjectType projectType,
        TargetFrameworkId frameworkId)
    {
        return preset.FeatureIds
            .Where(id =>
            {
                if (id == FeatureIds.RateLimiting && frameworkId < TargetFrameworkId.Net7)
                    return false;
                if (id is FeatureIds.ResponseMiddleware or FeatureIds.ApiVersioning or FeatureIds.RateLimiting
                    && projectType != ProjectType.WebApi)
                    return false;
                return true;
            })
            .ToList();
    }
}

namespace Forge.Net.Core.Models;

public static class FeatureIds
{
    public const string ExceptionMiddleware = "exception";
    public const string ResponseMiddleware = "response";
    public const string Serilog = "serilog";
    public const string Jwt = "jwt";
    public const string ApiVersioning = "api-versioning";
    public const string Cors = "cors";
    public const string HealthChecks = "health";
    public const string FluentValidation = "fluentvalidation";
    public const string MediatR = "mediatr";
    public const string EfCore = "efcore";
    public const string RateLimiting = "rate-limiting";
    public const string Docker = "docker";
    public const string UnitTests = "unit-tests";
}

public static class FeatureCategories
{
    public const string CrossCutting = "Cross-cutting";
    public const string ApiOnly = "API-only";
    public const string Data = "Data";
    public const string DevOps = "DevOps";
}

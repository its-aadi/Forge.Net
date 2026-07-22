namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;

public sealed class ExceptionMiddlewarePack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.ExceptionMiddleware,
        "Exception middleware",
        "Global exception handling with a consistent error response.",
        [ProjectType.WebApi, ProjectType.Mvc]);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Middleware/ExceptionHandlingMiddleware.cs",
            $$"""
            using System;
            using System.Collections.Generic;
            using System.Net;
            using System.Text.Json;
            using System.Threading.Tasks;
            using Microsoft.AspNetCore.Http;
            using Microsoft.Extensions.Hosting;
            using Microsoft.Extensions.Logging;

            namespace {{options.HostProjectName}}.Middleware;

            public sealed class ExceptionHandlingMiddleware
            {
                private readonly RequestDelegate _next;
                private readonly ILogger<ExceptionHandlingMiddleware> _logger;
                private readonly IHostEnvironment _env;

                public ExceptionHandlingMiddleware(
                    RequestDelegate next,
                    ILogger<ExceptionHandlingMiddleware> logger,
                    IHostEnvironment env)
                {
                    _next = next;
                    _logger = logger;
                    _env = env;
                }

                public async Task InvokeAsync(HttpContext context)
                {
                    try
                    {
                        await _next(context);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unhandled exception");
                        await WriteErrorAsync(context, ex);
                    }
                }

                private async Task WriteErrorAsync(HttpContext context, Exception ex)
                {
                    context.Response.ContentType = "application/json";
                    context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

                    var payload = new Dictionary<string, object?>
                    {
                        ["status"] = context.Response.StatusCode,
                        ["title"] = "An unexpected error occurred.",
                        ["detail"] = _env.IsDevelopment() ? ex.Message : null,
                        ["traceId"] = context.TraceIdentifier
                    };

                    await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
                }
            }
            """));

        hostFragments.Usings.Add($"{options.HostProjectName}.Middleware");
        hostFragments.ConfigurePipelineEarly.Add("app.UseMiddleware<ExceptionHandlingMiddleware>();");
    }
}

namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;

public sealed class ResponseMiddlewarePack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.ResponseMiddleware,
        "Response middleware",
        "Wraps successful API payloads in a uniform ApiResponse envelope.",
        [ProjectType.WebApi],
        FeatureCategory.ApiOnly);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Models/ApiResponse.cs",
            $$"""
            namespace {{options.HostProjectName}}.Models;

            public sealed class ApiResponse<T>
            {
                public bool Success { get; init; }
                public string? Message { get; init; }
                public T? Data { get; init; }

                public static ApiResponse<T> Ok(T data, string? message = null) =>
                    new() { Success = true, Data = data, Message = message };

                public static ApiResponse<T> Fail(string message) =>
                    new() { Success = false, Message = message };
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Middleware/ResponseWrappingMiddleware.cs",
            $$"""
            using System;
            using System.IO;
            using System.Text;
            using System.Text.Json;
            using System.Threading.Tasks;
            using Microsoft.AspNetCore.Http;
            using {{options.HostProjectName}}.Models;

            namespace {{options.HostProjectName}}.Middleware;

            public sealed class ResponseWrappingMiddleware
            {
                private readonly RequestDelegate _next;

                public ResponseWrappingMiddleware(RequestDelegate next)
                {
                    _next = next;
                }

                public async Task InvokeAsync(HttpContext context)
                {
                    var originalBody = context.Response.Body;
                    await using var memStream = new MemoryStream();
                    context.Response.Body = memStream;

                    await _next(context);

                    memStream.Seek(0, SeekOrigin.Begin);
                    var bodyText = await new StreamReader(memStream).ReadToEndAsync();
                    context.Response.Body = originalBody;

                    if (context.Response.StatusCode >= 200 &&
                        context.Response.StatusCode < 300 &&
                        !string.IsNullOrWhiteSpace(bodyText) &&
                        IsJson(context.Response.ContentType))
                    {
                        object? data;
                        try
                        {
                            data = JsonSerializer.Deserialize<JsonElement>(bodyText);
                        }
                        catch
                        {
                            data = bodyText;
                        }

                        var wrapped = ApiResponse<object?>.Ok(data);
                        var json = JsonSerializer.Serialize(wrapped);
                        context.Response.ContentType = "application/json";
                        context.Response.ContentLength = Encoding.UTF8.GetByteCount(json);
                        await context.Response.WriteAsync(json);
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(bodyText))
                            await context.Response.WriteAsync(bodyText);
                    }
                }

                private static bool IsJson(string? contentType) =>
                    contentType != null &&
                    contentType.Contains("json", StringComparison.OrdinalIgnoreCase);
            }
            """));

        hostFragments.Usings.Add($"{options.HostProjectName}.Middleware");
        hostFragments.ConfigurePipeline.Add("app.UseMiddleware<ResponseWrappingMiddleware>();");
    }
}

namespace Forge.Net.Core.Packaging;

using Forge.Net.Core.Models;

public static class PackageVersionMap
{
    private static readonly Dictionary<string, Dictionary<string, string>> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Swashbuckle.AspNetCore"] = Tfm(
            ("netcoreapp3.1", "6.5.0"), ("net5.0", "6.5.0"), ("net6.0", "6.5.0"),
            ("net7.0", "6.5.0"), ("net8.0", "6.9.0"), ("net9.0", "7.2.0"), ("net10.0", "7.2.0")),
        ["Serilog.AspNetCore"] = Tfm(
            ("netcoreapp3.1", "3.4.0"), ("net5.0", "4.1.0"), ("net6.0", "6.1.0"),
            ("net7.0", "7.0.0"), ("net8.0", "8.0.3"), ("net9.0", "9.0.0"), ("net10.0", "9.0.0")),
        ["Serilog.Sinks.File"] = Tfm(
            ("netcoreapp3.1", "5.0.0"), ("net5.0", "5.0.0"), ("net6.0", "5.0.0"),
            ("net7.0", "5.0.0"), ("net8.0", "6.0.0"), ("net9.0", "6.0.0"), ("net10.0", "6.0.0")),
        ["Microsoft.AspNetCore.Authentication.JwtBearer"] = Tfm(
            ("netcoreapp3.1", "3.1.32"), ("net5.0", "5.0.17"), ("net6.0", "6.0.36"),
            ("net7.0", "7.0.20"), ("net8.0", "8.0.11"), ("net9.0", "9.0.0"), ("net10.0", "10.0.0")),
        ["Asp.Versioning.Mvc"] = Tfm(
            ("net6.0", "6.4.1"), ("net7.0", "7.1.1"), ("net8.0", "8.1.0"),
            ("net9.0", "8.1.0"), ("net10.0", "8.1.0")),
        ["Asp.Versioning.Mvc.ApiExplorer"] = Tfm(
            ("net6.0", "6.4.0"), ("net7.0", "7.1.0"), ("net8.0", "8.1.0"),
            ("net9.0", "8.1.0"), ("net10.0", "8.1.0")),
        ["Microsoft.AspNetCore.Mvc.Versioning"] = Tfm(
            ("netcoreapp3.1", "5.0.0"), ("net5.0", "5.0.0")),
        ["Microsoft.AspNetCore.Mvc.Versioning.ApiExplorer"] = Tfm(
            ("netcoreapp3.1", "5.0.0"), ("net5.0", "5.0.0")),
        ["Microsoft.AspNetCore.Mvc.NewtonsoftJson"] = Tfm(
            ("netcoreapp3.1", "3.1.32"), ("net5.0", "5.0.17")),
        ["FluentValidation.DependencyInjectionExtensions"] = Tfm(
            ("netcoreapp3.1", "9.5.4"), ("net5.0", "10.4.0"), ("net6.0", "11.9.0"),
            ("net7.0", "11.9.0"), ("net8.0", "11.11.0"), ("net9.0", "11.11.0"), ("net10.0", "11.11.0")),
        ["MediatR"] = Tfm(
            ("netcoreapp3.1", "9.0.0"), ("net5.0", "10.0.1"), ("net6.0", "11.1.0"),
            ("net7.0", "12.4.1"), ("net8.0", "12.4.1"), ("net9.0", "12.4.1"), ("net10.0", "12.4.1")),
        ["Microsoft.EntityFrameworkCore"] = Tfm(
            ("netcoreapp3.1", "3.1.32"), ("net5.0", "5.0.17"), ("net6.0", "6.0.36"),
            ("net7.0", "7.0.20"), ("net8.0", "8.0.11"), ("net9.0", "9.0.0"), ("net10.0", "10.0.0")),
        ["Microsoft.EntityFrameworkCore.InMemory"] = Tfm(
            ("netcoreapp3.1", "3.1.32"), ("net5.0", "5.0.17"), ("net6.0", "6.0.36"),
            ("net7.0", "7.0.20"), ("net8.0", "8.0.11"), ("net9.0", "9.0.0"), ("net10.0", "10.0.0")),
        ["xunit"] = Tfm(
            ("netcoreapp3.1", "2.4.2"), ("net5.0", "2.4.2"), ("net6.0", "2.9.2"),
            ("net7.0", "2.9.2"), ("net8.0", "2.9.2"), ("net9.0", "2.9.2"), ("net10.0", "2.9.2")),
        ["xunit.runner.visualstudio"] = Tfm(
            ("netcoreapp3.1", "2.4.5"), ("net5.0", "2.4.5"), ("net6.0", "2.8.2"),
            ("net7.0", "2.8.2"), ("net8.0", "2.8.2"), ("net9.0", "2.8.2"), ("net10.0", "2.8.2")),
        ["Microsoft.NET.Test.Sdk"] = Tfm(
            ("netcoreapp3.1", "17.3.2"), ("net5.0", "17.3.2"), ("net6.0", "17.11.1"),
            ("net7.0", "17.11.1"), ("net8.0", "17.11.1"), ("net9.0", "17.12.0"), ("net10.0", "17.12.0"))
    };

    private static Dictionary<string, string> Tfm(params (string tfm, string version)[] entries) =>
        entries.ToDictionary(e => e.tfm, e => e.version, StringComparer.OrdinalIgnoreCase);

    public static string Resolve(string packageId, string targetFrameworkMoniker)
    {
        if (!Map.TryGetValue(packageId, out var byTfm))
            throw new InvalidOperationException($"No version map for package '{packageId}'.");

        if (byTfm.TryGetValue(targetFrameworkMoniker, out var version))
            return version;

        throw new InvalidOperationException(
            $"Package '{packageId}' is not mapped for TFM '{targetFrameworkMoniker}'.");
    }

    public static string Resolve(string packageId, TargetFrameworkInfo framework) =>
        Resolve(packageId, framework.Moniker);
}

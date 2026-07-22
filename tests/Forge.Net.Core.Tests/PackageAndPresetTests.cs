using FluentAssertions;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;
using Forge.Net.Core.Presets;

namespace Forge.Net.Core.Tests;

public class PackageVersionMapTests
{
    public static IEnumerable<object[]> KnownMappings()
    {
        string[] packages =
        [
            "Swashbuckle.AspNetCore",
            "Serilog.AspNetCore",
            "Serilog.Sinks.File",
            "Microsoft.AspNetCore.Authentication.JwtBearer",
            "FluentValidation.DependencyInjectionExtensions",
            "MediatR",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.EntityFrameworkCore.InMemory",
            "xunit",
            "xunit.runner.visualstudio",
            "Microsoft.NET.Test.Sdk"
        ];

        string[] tfms =
        [
            "netcoreapp3.1", "net5.0", "net6.0", "net7.0", "net8.0", "net9.0", "net10.0"
        ];

        foreach (var p in packages)
        foreach (var t in tfms)
            yield return [p, t];

        foreach (var t in new[] { "net6.0", "net7.0", "net8.0", "net9.0", "net10.0" })
        {
            yield return ["Asp.Versioning.Mvc", t];
            yield return ["Asp.Versioning.Mvc.ApiExplorer", t];
        }

        foreach (var t in new[] { "netcoreapp3.1", "net5.0" })
        {
            yield return ["Microsoft.AspNetCore.Mvc.Versioning", t];
            yield return ["Microsoft.AspNetCore.Mvc.Versioning.ApiExplorer", t];
            yield return ["Microsoft.AspNetCore.Mvc.NewtonsoftJson", t];
        }
    }

    [Theory]
    [MemberData(nameof(KnownMappings))]
    public void Resolve_Known_Package_And_Tfm(string packageId, string tfm)
    {
        var version = PackageVersionMap.Resolve(packageId, tfm);
        version.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Resolve_Via_FrameworkInfo()
    {
        var fw = TargetFrameworks.Get(TargetFrameworkId.Net8);
        PackageVersionMap.Resolve("MediatR", fw).Should().Be("12.4.1");
    }

    [Fact]
    public void Unknown_Package_Throws()
    {
        var act = () => PackageVersionMap.Resolve("Does.Not.Exist", "net8.0");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("No version map for package 'Does.Not.Exist'.");
    }

    [Fact]
    public void Unmapped_Tfm_Throws()
    {
        var act = () => PackageVersionMap.Resolve("Asp.Versioning.Mvc", "net5.0");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*not mapped for TFM*");
    }
}

public class PresetCatalogExtendedTests
{
    [Fact]
    public void For_Mvc_Excludes_ApiProduction()
    {
        var presets = PresetCatalog.For(ProjectType.Mvc);
        presets.Select(p => p.Id).Should().NotContain(PresetId.ApiProduction);
        presets.Select(p => p.Id).Should().Contain(PresetId.Minimal);
        presets.Select(p => p.Id).Should().Contain(PresetId.InternalService);
    }

    [Fact]
    public void For_WebApi_Includes_All()
    {
        PresetCatalog.For(ProjectType.WebApi).Should().HaveCount(3);
    }

    [Fact]
    public void Get_All_Presets()
    {
        foreach (PresetId id in Enum.GetValues<PresetId>())
        {
            var preset = PresetCatalog.Get(id);
            preset.Id.Should().Be(id);
            preset.Name.Should().NotBeNullOrWhiteSpace();
            preset.Description.Should().NotBeNullOrWhiteSpace();
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParse_NullOrWhitespace_Returns_Null(string? name) =>
        PresetCatalog.TryParse(name).Should().BeNull();

    [Theory]
    [InlineData("minimal")]
    [InlineData("Minimal")]
    [InlineData("API Production")]
    [InlineData("apiproduction")]
    [InlineData("InternalService")]
    [InlineData("Internal Service")]
    public void TryParse_Matches_Id_Or_Name(string name) =>
        PresetCatalog.TryParse(name).Should().NotBeNull();

    [Fact]
    public void TryParse_Unknown_Returns_Null() =>
        PresetCatalog.TryParse("bogus").Should().BeNull();

    [Fact]
    public void ResolveFeatureIds_Filters_ApiOnly_When_Mvc()
    {
        // ApiProduction only supports WebApi, but exercise the filter with its feature list via a synthetic path:
        // InternalService has no API-only features; use ApiProduction features by calling with WebApi then assert Mvc path on rate-limiting filter via Net6.
        var preset = PresetCatalog.Get(PresetId.ApiProduction);
        var onMvc = PresetCatalog.ResolveFeatureIds(preset, ProjectType.Mvc, TargetFrameworkId.Net8);
        onMvc.Should().NotContain(FeatureIds.ResponseMiddleware);
        onMvc.Should().NotContain(FeatureIds.ApiVersioning);
        onMvc.Should().NotContain(FeatureIds.RateLimiting);
    }

    [Fact]
    public void Minimal_Resolves_Empty()
    {
        var preset = PresetCatalog.Get(PresetId.Minimal);
        PresetCatalog.ResolveFeatureIds(preset, ProjectType.WebApi, TargetFrameworkId.Net8)
            .Should().BeEmpty();
    }
}

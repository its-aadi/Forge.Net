using FluentAssertions;
using Forge.Net.Core.Cli;
using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Templates;
using Forge.Net.Templates.Baseline;
using Forge.Net.Templates.Features;

namespace Forge.Net.Core.Tests;

public class DotNetCliRunnerTests
{
    [Fact]
    public async Task Restore_Fails_For_Missing_Path()
    {
        var missing = Path.Combine(Path.GetTempPath(), "Forge.NetNoSln_" + Guid.NewGuid().ToString("N"), "missing.sln");
        var lines = new List<string>();
        var result = await DotNetCliRunner.RestoreAsync(missing, lines.Add);
        result.Succeeded.Should().BeFalse();
        result.ExitCode.Should().NotBe(0);
        result.Output.Should().NotBeNull();
        lines.Should().NotBeEmpty();
    }

    [Fact]
    public async Task RestoreAndBuild_ShortCircuits_On_Restore_Failure()
    {
        var missing = Path.Combine(Path.GetTempPath(), "Forge.NetNoSln_" + Guid.NewGuid().ToString("N"), "missing.sln");
        var result = await DotNetCliRunner.RestoreAndBuildAsync(missing);
        result.Succeeded.Should().BeFalse();
        // restore-only output (no concatenated build section required)
        result.Output.Should().NotBeNull();
    }

    [Fact]
    public async Task RestoreAndBuild_Succeeds_For_Tiny_ClassLib()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var proj = Path.Combine(root, "Tiny.csproj");
            await File.WriteAllTextAsync(proj,
                """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net8.0</TargetFramework>
                    <ImplicitUsings>enable</ImplicitUsings>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(Path.Combine(root, "Class1.cs"), "namespace Tiny; public class Class1 {}");

            var result = await DotNetCliRunner.RestoreAndBuildAsync(proj, _ => { });
            result.Succeeded.Should().BeTrue(result.Output);
            result.ExitCode.Should().Be(0);
            result.Output.Should().Contain("Restore");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public async Task BuildAsync_Can_Run_Without_OnOutput()
    {
        var missing = Path.Combine(Path.GetTempPath(), "Forge.NetNoProj_" + Guid.NewGuid().ToString("N"), "x.csproj");
        var result = await DotNetCliRunner.BuildAsync(missing);
        result.Succeeded.Should().BeFalse();
    }
}

public class ScaffoldingServicesTests
{
    [Fact]
    public void CreateFeaturePacks_Has_Thirteen_Unique_Ids()
    {
        var packs = ScaffoldingServices.CreateFeaturePacks();
        packs.Should().HaveCount(13);
        packs.Select(p => p.Descriptor.Id).Should().OnlyHaveUniqueItems();
        ScaffoldingServices.CreateGenerator().Should().NotBeNull();
        ScaffoldingServices.CreateFeatureRegistry().Should().NotBeNull();
    }
}

public class BaselineContributorTests
{
    [Theory]
    [InlineData(TargetFrameworkId.NetCore31)]
    [InlineData(TargetFrameworkId.Net5)]
    [InlineData(TargetFrameworkId.Net6)]
    [InlineData(TargetFrameworkId.Net7)]
    [InlineData(TargetFrameworkId.Net8)]
    [InlineData(TargetFrameworkId.Net9)]
    [InlineData(TargetFrameworkId.Net10)]
    public void Contribute_All_Frameworks_WebApi(TargetFrameworkId tfm)
    {
        var options = TestHelpers.Options(tfm: tfm, outputFolder: TestHelpers.CreateTempDir());
        var files = new List<GeneratedFile>();
        var packages = new List<PackageReferenceSpec>();
        var fragments = new HostFragments();
        new BaselineContributor().ContributeBaseline(options, files, packages, fragments);

        files.Should().Contain(f => f.RelativePath.EndsWith(".sln"));
        files.Should().Contain(f => f.RelativePath == "README.md");
        files.Should().Contain(f => f.RelativePath.Contains("WeatherForecast"));
        packages.Should().Contain(p => p.PackageId.Contains("Swashbuckle"));

        var appCsproj = files.Single(f => f.RelativePath.EndsWith(".Application.csproj")).Content;
        appCsproj.Should().Contain("<TargetFramework>");
        appCsproj.Should().Contain("DependencyInjection.Abstractions");
    }

    [Fact]
    public void Contribute_Mvc_Omits_Swagger_Adds_Views()
    {
        var options = TestHelpers.Options(projectType: ProjectType.Mvc, outputFolder: TestHelpers.CreateTempDir());
        var files = new List<GeneratedFile>();
        var packages = new List<PackageReferenceSpec>();
        new BaselineContributor().ContributeBaseline(options, files, packages, new HostFragments());

        packages.Should().NotContain(p => p.PackageId.Contains("Swashbuckle"));
        files.Should().Contain(f => f.RelativePath.Contains("Views") && f.RelativePath.EndsWith("Index.cshtml"));
        files.Should().Contain(f => f.RelativePath.Contains("wwwroot"));
    }
}

public class FeaturePackContributionTests
{
    public static IEnumerable<object[]> AllFrameworks() =>
        Enum.GetValues<TargetFrameworkId>().Select(t => new object[] { t });

    [Theory]
    [MemberData(nameof(AllFrameworks))]
    public void DockerPack_All_Sdk_Tags(TargetFrameworkId tfm)
    {
        var pack = new DockerPack();
        TestHelpers.ContributePack(pack, TestHelpers.Options(tfm: tfm), out var files, out _, out _);
        files.Should().Contain(f => f.RelativePath == "Dockerfile");
        files.Single(f => f.RelativePath == "Dockerfile").Content.Should().Contain("mcr.microsoft.com/dotnet/sdk:");
    }

    [Fact]
    public void RateLimitingPack_Contributes_Services()
    {
        var pack = new RateLimitingPack();
        TestHelpers.ContributePack(pack, TestHelpers.Options(tfm: TargetFrameworkId.Net7), out _, out _, out var fragments);
        fragments.ConfigureServices.Should().Contain(l => l.Contains("AddRateLimiter"));
        fragments.ConfigurePipeline.Should().Contain("app.UseRateLimiter();");
    }

    [Theory]
    [InlineData(TargetFrameworkId.NetCore31)]
    [InlineData(TargetFrameworkId.Net5)]
    [InlineData(TargetFrameworkId.Net6)]
    [InlineData(TargetFrameworkId.Net8)]
    public void MediatRPack_Legacy_Vs_Modern_Di(TargetFrameworkId tfm)
    {
        var pack = new MediatRPack();
        TestHelpers.ContributePack(pack, TestHelpers.Options(tfm: tfm), out var files, out var packages, out var fragments);
        packages.Should().Contain(p => p.PackageId == "MediatR");
        files.Should().Contain(f => f.RelativePath.Contains("PingQuery"));
        if (tfm is TargetFrameworkId.NetCore31 or TargetFrameworkId.Net5 or TargetFrameworkId.Net6)
            fragments.ApplicationDiLines.Should().Contain(l => l.Contains("AddMediatR(Assembly"));
        else
            fragments.ApplicationDiLines.Should().Contain(l => l.Contains("RegisterServicesFromAssembly"));
    }

    [Theory]
    [InlineData(TargetFrameworkId.NetCore31, true)]
    [InlineData(TargetFrameworkId.Net8, false)]
    public void Serilog_Cors_Health_Legacy_Branches(TargetFrameworkId tfm, bool legacy)
    {
        foreach (IFeaturePack pack in new IFeaturePack[] { new SerilogPack(), new CorsPack(), new HealthChecksPack() })
        {
            TestHelpers.ContributePack(pack, TestHelpers.Options(tfm: tfm), out _, out _, out var fragments);
            if (pack is SerilogPack)
            {
                if (legacy)
                    fragments.HostBuilderExtensions.Should().NotBeEmpty();
                else
                    fragments.ConfigureServices.Should().Contain(l => l.Contains("UseSerilog"));
            }

            if (pack is CorsPack)
                fragments.ConfigureServices.Should().Contain(l => l.Contains("AddCors"));

            if (pack is HealthChecksPack)
            {
                fragments.ConfigureServices.Should().Contain(l => l.Contains("AddHealthChecks"));
                fragments.EndpointMaps.Should().Contain(l => l.Contains("MapHealthChecks"));
            }
        }
    }

    [Theory]
    [InlineData(TargetFrameworkId.NetCore31)]
    [InlineData(TargetFrameworkId.Net5)]
    [InlineData(TargetFrameworkId.Net8)]
    public void ApiVersioning_Legacy_And_Modern_Packages(TargetFrameworkId tfm)
    {
        var pack = new ApiVersioningPack();
        TestHelpers.ContributePack(pack, TestHelpers.Options(tfm: tfm), out var files, out var packages, out var fragments);
        files.Should().Contain(f => f.RelativePath.Contains("VersionedController"));
        fragments.ConfigureServices.Should().Contain(l => l.Contains("AddApiVersioning"));

        if (tfm is TargetFrameworkId.NetCore31 or TargetFrameworkId.Net5)
        {
            packages.Should().Contain(p => p.PackageId == "Microsoft.AspNetCore.Mvc.Versioning");
            files.Single(f => f.RelativePath.Contains("VersionedController")).Content
                .Should().Contain("using Microsoft.AspNetCore.Mvc;");
        }
        else
        {
            packages.Should().Contain(p => p.PackageId == "Asp.Versioning.Mvc");
            files.Single(f => f.RelativePath.Contains("VersionedController")).Content
                .Should().Contain("using Asp.Versioning;");
        }
    }

    [Fact]
    public void Jwt_Mvc_SecureController_Is_Mvc_Controller()
    {
        var pack = new JwtPack();
        TestHelpers.ContributePack(
            pack,
            TestHelpers.Options(projectType: ProjectType.Mvc, tfm: TargetFrameworkId.NetCore31),
            out var files, out _, out var fragments);
        var secure = files.Single(f => f.RelativePath.Contains("SecureController")).Content;
        secure.Should().Contain(": Controller");
        secure.Should().NotContain("ApiController");
        fragments.ConfigureServices.Should().Contain(l => l.Contains("AddAuthentication"));
    }

    [Fact]
    public void Jwt_WebApi_Adds_Token_And_Swagger()
    {
        var pack = new JwtPack();
        TestHelpers.ContributePack(pack, TestHelpers.Options(), out var files, out _, out _);
        files.Should().Contain(f => f.RelativePath.Contains("TokenController"));
        files.Should().Contain(f => f.RelativePath.Contains("SwaggerAuthExtensions"));
    }

    [Fact]
    public void Exception_Response_FluentValidation_EfCore_UnitTests()
    {
        var rootOptions = TestHelpers.Options();
        foreach (IFeaturePack pack in new IFeaturePack[]
                 {
                     new ExceptionMiddlewarePack(),
                     new ResponseMiddlewarePack(),
                     new FluentValidationPack(),
                     new EfCorePack(),
                     new UnitTestsPack()
                 })
        {
            TestHelpers.ContributePack(pack, rootOptions, out var files, out var packages, out var fragments);
            files.Should().NotBeEmpty();
            _ = packages;
            _ = fragments;
        }

        TestHelpers.ContributePack(
            new UnitTestsPack(),
            TestHelpers.Options(tfm: TargetFrameworkId.NetCore31),
            out var legacyTestFiles, out _, out var legacyFragments);
        legacyTestFiles.Single(f => f.RelativePath.EndsWith(".csproj")).Content.Should().Contain("disable");
        legacyFragments.SolutionProjects.Should().ContainSingle(p => p.SolutionFolderName == "tests");
    }
}

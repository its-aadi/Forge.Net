using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Presets;
using Forge.Net.Templates;
using FluentAssertions;

namespace Forge.Net.Core.Tests;

public class FeatureRegistryTests
{
    [Fact]
    public void GetAvailable_Hides_ApiOnly_Features_For_Mvc()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var ids = registry.GetAvailable(ProjectType.Mvc).Select(f => f.Id).ToList();

        ids.Should().NotContain(FeatureIds.ResponseMiddleware);
        ids.Should().NotContain(FeatureIds.ApiVersioning);
        ids.Should().NotContain(FeatureIds.RateLimiting);
        ids.Should().Contain(FeatureIds.Serilog);
        ids.Should().Contain(FeatureIds.Jwt);
        ids.Should().Contain(FeatureIds.FluentValidation);
    }

    [Fact]
    public void GetAvailable_Includes_ApiOnly_Features_For_WebApi()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var ids = registry.GetAvailable(ProjectType.WebApi, TargetFrameworkId.Net8).Select(f => f.Id).ToList();

        ids.Should().Contain(FeatureIds.ResponseMiddleware);
        ids.Should().Contain(FeatureIds.ApiVersioning);
        ids.Should().Contain(FeatureIds.RateLimiting);
    }

    [Fact]
    public void GetAvailable_Hides_RateLimiting_For_Net6()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var ids = registry.GetAvailable(ProjectType.WebApi, TargetFrameworkId.Net6).Select(f => f.Id).ToList();
        ids.Should().NotContain(FeatureIds.RateLimiting);
    }
}

public class PresetCatalogTests
{
    [Fact]
    public void ApiProduction_Includes_Expected_Features()
    {
        var preset = PresetCatalog.Get(PresetId.ApiProduction);
        var ids = PresetCatalog.ResolveFeatureIds(preset, ProjectType.WebApi, TargetFrameworkId.Net8);

        ids.Should().Contain(FeatureIds.ExceptionMiddleware);
        ids.Should().Contain(FeatureIds.Jwt);
        ids.Should().Contain(FeatureIds.RateLimiting);
        ids.Should().Contain(FeatureIds.FluentValidation);
    }

    [Fact]
    public void ApiProduction_Omits_RateLimiting_On_Net6()
    {
        var preset = PresetCatalog.Get(PresetId.ApiProduction);
        var ids = PresetCatalog.ResolveFeatureIds(preset, ProjectType.WebApi, TargetFrameworkId.Net6);
        ids.Should().NotContain(FeatureIds.RateLimiting);
    }

    [Fact]
    public void InternalService_Supports_Mvc()
    {
        var preset = PresetCatalog.Get(PresetId.InternalService);
        preset.SupportedProjectTypes.Should().Contain(ProjectType.Mvc);
        var ids = PresetCatalog.ResolveFeatureIds(preset, ProjectType.Mvc, TargetFrameworkId.Net8);
        ids.Should().Contain(FeatureIds.MediatR);
        ids.Should().Contain(FeatureIds.EfCore);
        ids.Should().NotContain(FeatureIds.ResponseMiddleware);
    }
}

public class ProjectGeneratorTests
{
    [Fact]
    public void Generate_WebApi_Modern_Creates_Program_And_Layers()
    {
        var root = CreateTempDir();
        try
        {
            var options = new ScaffoldOptions
            {
                ProjectName = "DemoApi",
                OutputFolder = root,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8,
                SelectedFeatures =
                [
                    FeatureIds.ExceptionMiddleware,
                    FeatureIds.ResponseMiddleware,
                    FeatureIds.Serilog,
                    FeatureIds.Jwt,
                    FeatureIds.ApiVersioning,
                    FeatureIds.Cors,
                    FeatureIds.HealthChecks
                ]
            };

            var result = ScaffoldingServices.CreateGenerator().Generate(options);
            result.Success.Should().BeTrue(string.Join("; ", result.Errors));
            result.SolutionRoot.Should().NotBeNull();

            File.Exists(Path.Combine(result.SolutionRoot!, "DemoApi.sln")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoApi.Api", "Program.cs")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoApi.Api", "Middleware", "ExceptionHandlingMiddleware.cs")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoApi.Api", "Controllers", "TokenController.cs")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoApi.Application", "DependencyInjection.cs")).Should().BeTrue();

            var program = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "DemoApi.Api", "Program.cs"));
            program.Should().Contain("UseSerilog");
            program.Should().Contain("AddAuthentication");
            program.Should().Contain("AddJwtBearerSecurity");
            program.Should().Contain("MapHealthChecks");
            program.Should().Contain("UseMiddleware<ExceptionHandlingMiddleware>");
            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoApi.Api", "Configuration", "SwaggerAuthExtensions.cs")).Should().BeTrue();
        }
        finally
        {
            TryDelete(root);
        }
    }

    [Fact]
    public void Generate_Mvc_Legacy_Creates_Startup()
    {
        var root = CreateTempDir();
        try
        {
            var options = new ScaffoldOptions
            {
                ProjectName = "DemoMvc",
                OutputFolder = root,
                ProjectType = ProjectType.Mvc,
                TargetFramework = TargetFrameworkId.NetCore31,
                SelectedFeatures = [FeatureIds.ExceptionMiddleware, FeatureIds.HealthChecks]
            };

            var result = ScaffoldingServices.CreateGenerator().Generate(options);
            result.Success.Should().BeTrue(string.Join("; ", result.Errors));

            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoMvc.Web", "Startup.cs")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoMvc.Web", "Program.cs")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, "src", "DemoMvc.Web", "Views", "Home", "Index.cshtml")).Should().BeTrue();

            var startup = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "DemoMvc.Web", "Startup.cs"));
            startup.Should().Contain("UseMiddleware<ExceptionHandlingMiddleware>");
            startup.Should().Contain("MapHealthChecks");
        }
        finally
        {
            TryDelete(root);
        }
    }

    [Fact]
    public void Generate_Includes_Docker_And_UnitTests_When_Selected()
    {
        var root = CreateTempDir();
        try
        {
            var options = new ScaffoldOptions
            {
                ProjectName = "DemoPacks",
                OutputFolder = root,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8,
                SelectedFeatures = [FeatureIds.Docker, FeatureIds.UnitTests, FeatureIds.FluentValidation, FeatureIds.MediatR, FeatureIds.EfCore]
            };

            var result = ScaffoldingServices.CreateGenerator().Generate(options);
            result.Success.Should().BeTrue(string.Join("; ", result.Errors));

            File.Exists(Path.Combine(result.SolutionRoot!, "Dockerfile")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, ".dockerignore")).Should().BeTrue();
            File.Exists(Path.Combine(result.SolutionRoot!, "tests", "DemoPacks.UnitTests", "DemoPacks.UnitTests.csproj")).Should().BeTrue();

            var sln = File.ReadAllText(Path.Combine(result.SolutionRoot!, "DemoPacks.sln"));
            sln.Should().Contain("DemoPacks.UnitTests");
            sln.Should().Contain("GlobalSection(NestedProjects)");
            sln.Should().Contain("= \"src\", \"src\"");
            sln.Should().Contain("= \"tests\", \"tests\"");

            var appDi = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "DemoPacks.Application", "DependencyInjection.cs"));
            appDi.Should().Contain("AddValidatorsFromAssembly");
            appDi.Should().Contain("AddMediatR");

            var infraDi = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "DemoPacks.Infrastructure", "DependencyInjection.cs"));
            infraDi.Should().Contain("AddDbContext");
        }
        finally
        {
            TryDelete(root);
        }
    }

    private static string CreateTempDir()
    {
        var path = Path.Combine(Path.GetTempPath(), "Forge.NetTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // ignore cleanup failures
        }
    }
}

public class ScaffoldValidatorTests
{
    [Theory]
    [InlineData("Contoso.Catalog")]
    [InlineData("MyApp")]
    [InlineData("Acme.Orders.Api")]
    public void Accepts_NamespaceStyle_Names(string name)
    {
        var folder = Path.Combine(Path.GetTempPath(), "Forge.NetVal_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var result = Forge.Net.Core.Validation.ScaffoldValidator.Validate(new ScaffoldOptions
            {
                ProjectName = name,
                OutputFolder = folder,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8
            });
            result.IsValid.Should().BeTrue(string.Join("; ", result.Errors));
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch { /* ignore */ }
        }
    }

    [Theory]
    [InlineData("my company")]
    [InlineData("1Contoso")]
    [InlineData("Contoso..Catalog")]
    [InlineData(".Contoso")]
    public void Rejects_Invalid_Names(string name)
    {
        var folder = Path.Combine(Path.GetTempPath(), "Forge.NetVal_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var result = Forge.Net.Core.Validation.ScaffoldValidator.Validate(new ScaffoldOptions
            {
                ProjectName = name,
                OutputFolder = folder,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8
            });
            result.IsValid.Should().BeFalse();
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch { /* ignore */ }
        }
    }
}

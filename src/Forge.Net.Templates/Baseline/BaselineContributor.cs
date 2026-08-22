namespace Forge.Net.Templates.Baseline;

using System.Text;
using Forge.Net.Core.Generation;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;
using Forge.Net.Core.Templating;

public sealed class BaselineContributor : IBaselineContributor
{
    public void ContributeBaseline(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        var model = new BaselineModel(options);

        files.Add(new GeneratedFile($"{options.ProjectName}.sln", RenderSolution(model)));
        files.Add(new GeneratedFile(".gitignore", GitIgnore));
        files.Add(new GeneratedFile("README.md", RenderReadme(model)));

        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Domain/{options.ProjectName}.Domain.csproj",
            RenderClassLibCsproj(model, "Domain")));
        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Domain/Class1.cs",
            $$"""
            namespace {{options.ProjectName}}.Domain;

            // Domain entities and value objects live here.
            public static class DomainMarker
            {
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Application/{options.ProjectName}.Application.csproj",
            RenderApplicationCsproj(model)));
        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Application/DependencyInjection.cs",
            $$"""
            using Microsoft.Extensions.DependencyInjection;

            namespace {{options.ProjectName}}.Application;

            public static class DependencyInjection
            {
            public static IServiceCollection AddApplication(this IServiceCollection services)
            {
                // FORGE:INJECT
                return services;
            }
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Infrastructure/{options.ProjectName}.Infrastructure.csproj",
            RenderInfrastructureCsproj(model)));
        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Infrastructure/DependencyInjection.cs",
            $$"""
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;

            namespace {{options.ProjectName}}.Infrastructure;

            public static class DependencyInjection
            {
            public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
            {
                // FORGE:INJECT
                return services;
            }
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/{options.HostProjectName}.csproj",
            RenderHostCsproj(model)));
        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/appsettings.json",
            """
            {
              "Logging": {
                "LogLevel": {
                  "Default": "Information",
                  "Microsoft.AspNetCore": "Warning"
                }
              },
              "AllowedHosts": "*"
            }
            """));
        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/appsettings.Development.json",
            """
            {
              "Logging": {
                "LogLevel": {
                  "Default": "Debug",
                  "Microsoft.AspNetCore": "Information"
                }
              }
            }
            """));
        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Properties/launchSettings.json",
            RenderLaunchSettings(model)));

        if (options.ProjectType == ProjectType.WebApi)
            ContributeApi(options, files, hostPackages);
        else
            ContributeMvc(options, files);
    }

    private static void ContributeApi(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages)
    {
        hostPackages.Add(new PackageReferenceSpec(
            "Swashbuckle.AspNetCore",
            PackageVersionMap.Resolve("Swashbuckle.AspNetCore", options.Framework)));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/WeatherForecast.cs",
            $$"""
            using System;

            namespace {{options.HostProjectName}};

            public class WeatherForecast
            {
                public DateTime Date { get; set; }
                public int TemperatureC { get; set; }
                public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
                public string? Summary { get; set; }
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Controllers/WeatherForecastController.cs",
            $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using Microsoft.AspNetCore.Mvc;
            using Microsoft.Extensions.Logging;

            namespace {{options.HostProjectName}}.Controllers;

            [ApiController]
            [Route("[controller]")]
            public class WeatherForecastController : ControllerBase
            {
                private static readonly string[] Summaries = new[]
                {
                    "Freezing", "Bracing", "Chilly", "Cool", "Mild",
                    "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
                };

                private readonly ILogger<WeatherForecastController> _logger;

                public WeatherForecastController(ILogger<WeatherForecastController> logger)
                {
                    _logger = logger;
                }

                [HttpGet]
                public IEnumerable<WeatherForecast> Get()
                {
                    var rng = new Random();
                    return Enumerable.Range(1, 5).Select(index => new WeatherForecast
                    {
                        Date = DateTime.Now.AddDays(index),
                        TemperatureC = rng.Next(-20, 55),
                        Summary = Summaries[rng.Next(Summaries.Length)]
                    });
                }
            }
            """));
    }

    private static void ContributeMvc(ScaffoldOptions options, List<GeneratedFile> files)
    {
        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Controllers/HomeController.cs",
            $$"""
            using System.Diagnostics;
            using Microsoft.AspNetCore.Mvc;
            using {{options.HostProjectName}}.Models;

            namespace {{options.HostProjectName}}.Controllers;

            public class HomeController : Controller
            {
                public IActionResult Index() => View();

                public IActionResult Privacy() => View();

                [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
                public IActionResult Error() =>
                    View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Models/ErrorViewModel.cs",
            $$"""
            namespace {{options.HostProjectName}}.Models;

            public class ErrorViewModel
            {
                public string? RequestId { get; set; }
                public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Views/_ViewImports.cshtml",
            $$"""
            @using {{options.HostProjectName}}
            @using {{options.HostProjectName}}.Models
            @addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Views/_ViewStart.cshtml",
            """
            @{
                Layout = "_Layout";
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Views/Shared/_Layout.cshtml",
            $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                <title>@ViewData["Title"] - {{options.ProjectName}}</title>
                <link rel="stylesheet" href="~/css/site.css" />
            </head>
            <body>
                <header>
                    <nav>
                        <a href="/">{{options.ProjectName}}</a>
                        <a asp-controller="Home" asp-action="Index">Home</a>
                        <a asp-controller="Home" asp-action="Privacy">Privacy</a>
                    </nav>
                </header>
                <main role="main">
                    @RenderBody()
                </main>
                @await RenderSectionAsync("Scripts", required: false)
            </body>
            </html>
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Views/Home/Index.cshtml",
            $$"""
            @{
                ViewData["Title"] = "Home";
            }
            <h1>Welcome to {{options.ProjectName}}</h1>
            <p>Clean Architecture MVC scaffold.</p>
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Views/Home/Privacy.cshtml",
            """
            @{
                ViewData["Title"] = "Privacy";
            }
            <h1>Privacy</h1>
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Views/Shared/Error.cshtml",
            """
            @model ErrorViewModel
            @{
                ViewData["Title"] = "Error";
            }
            <h1>Error</h1>
            @if (Model.ShowRequestId)
            {
                <p>Request ID: <code>@Model.RequestId</code></p>
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/wwwroot/css/site.css",
            """
            body { font-family: Segoe UI, sans-serif; margin: 2rem; }
            nav a { margin-right: 1rem; }
            """));
    }

    private static string RenderSolution(BaselineModel model)
    {
        var hostGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
        var appGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
        var domainGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
        var infraGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
        var srcFolderGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();

        return $$"""
            Microsoft Visual Studio Solution File, Format Version 12.00
            # Visual Studio Version 17
            VisualStudioVersion = 17.0.31903.59
            MinimumVisualStudioVersion = 10.0.40219.1
            Project("{2150E333-8FDC-42A3-9474-1A3956D46DE8}") = "src", "src", "{{srcFolderGuid}}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "{{model.HostProjectName}}", "src\{{model.HostProjectName}}\{{model.HostProjectName}}.csproj", "{{hostGuid}}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "{{model.ProjectName}}.Application", "src\{{model.ProjectName}}.Application\{{model.ProjectName}}.Application.csproj", "{{appGuid}}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "{{model.ProjectName}}.Domain", "src\{{model.ProjectName}}.Domain\{{model.ProjectName}}.Domain.csproj", "{{domainGuid}}"
            EndProject
            Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "{{model.ProjectName}}.Infrastructure", "src\{{model.ProjectName}}.Infrastructure\{{model.ProjectName}}.Infrastructure.csproj", "{{infraGuid}}"
            EndProject
            Global
            	GlobalSection(SolutionConfigurationPlatforms) = preSolution
            		Debug|Any CPU = Debug|Any CPU
            		Release|Any CPU = Release|Any CPU
            	EndGlobalSection
            	GlobalSection(ProjectConfigurationPlatforms) = postSolution
            		{{hostGuid}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
            		{{hostGuid}}.Debug|Any CPU.Build.0 = Debug|Any CPU
            		{{hostGuid}}.Release|Any CPU.ActiveCfg = Release|Any CPU
            		{{hostGuid}}.Release|Any CPU.Build.0 = Release|Any CPU
            		{{appGuid}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
            		{{appGuid}}.Debug|Any CPU.Build.0 = Debug|Any CPU
            		{{appGuid}}.Release|Any CPU.ActiveCfg = Release|Any CPU
            		{{appGuid}}.Release|Any CPU.Build.0 = Release|Any CPU
            		{{domainGuid}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
            		{{domainGuid}}.Debug|Any CPU.Build.0 = Debug|Any CPU
            		{{domainGuid}}.Release|Any CPU.ActiveCfg = Release|Any CPU
            		{{domainGuid}}.Release|Any CPU.Build.0 = Release|Any CPU
            		{{infraGuid}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
            		{{infraGuid}}.Debug|Any CPU.Build.0 = Debug|Any CPU
            		{{infraGuid}}.Release|Any CPU.ActiveCfg = Release|Any CPU
            		{{infraGuid}}.Release|Any CPU.Build.0 = Release|Any CPU
            	EndGlobalSection
            	GlobalSection(NestedProjects) = preSolution
            		{{hostGuid}} = {{srcFolderGuid}}
            		{{appGuid}} = {{srcFolderGuid}}
            		{{domainGuid}} = {{srcFolderGuid}}
            		{{infraGuid}} = {{srcFolderGuid}}
            	EndGlobalSection
            EndGlobal
            """;
    }

    private static string RenderReadme(BaselineModel model) =>
        TemplateRenderer.Render(
            """
            # {{ ProjectName }}

            Clean Architecture {{ ProjectTypeName }} scaffold targeting **{{ FrameworkDisplay }}** (`{{ TargetFramework }}`).

            ## Projects

            - `{{ HostProjectName }}` — host application
            - `{{ ProjectName }}.Application` — application services
            - `{{ ProjectName }}.Domain` — domain model
            - `{{ ProjectName }}.Infrastructure` — infrastructure concerns

            ## Getting started

            ```bash
            dotnet restore
            dotnet build
            dotnet run --project src/{{ HostProjectName }}
            ```
            """,
            model);

    private static string LangProps(BaselineModel model)
    {
        var implicitUsings = model.IsLegacy ? "disable" : "enable";
        return $"""
            <Nullable>enable</Nullable>
                <ImplicitUsings>{implicitUsings}</ImplicitUsings>
                <LangVersion>latest</LangVersion>
            """;
    }

    private static string RenderClassLibCsproj(BaselineModel model, string _) =>
        $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{model.TargetFramework}</TargetFramework>
            {LangProps(model)}
          </PropertyGroup>
        </Project>
        """;

    private static string RenderApplicationCsproj(BaselineModel model) =>
        $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{model.TargetFramework}</TargetFramework>
            {LangProps(model)}
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="..\\{model.ProjectName}.Domain\\{model.ProjectName}.Domain.csproj" />
          </ItemGroup>
          <ItemGroup>
            <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="{GetDiAbstractionsctionsVersion(model.TargetFramework)}" />
          </ItemGroup>
        </Project>
        """;

    private static string RenderInfrastructureCsproj(BaselineModel model) =>
        $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{model.TargetFramework}</TargetFramework>
            {LangProps(model)}
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="..\\{model.ProjectName}.Application\\{model.ProjectName}.Application.csproj" />
          </ItemGroup>
          <ItemGroup>
            <PackageReference Include="Microsoft.Extensions.Configuration.Abstractions" Version="{GetConfigurationAbstractionsctionsVersion(model.TargetFramework)}" />
            <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="{GetDiAbstractionsctionsVersion(model.TargetFramework)}" />
          </ItemGroup>
        </Project>
        """;

    private static string RenderHostCsproj(BaselineModel model)
    {
        var sdk = "Microsoft.NET.Sdk.Web";
        var sb = new StringBuilder();
        sb.AppendLine($"<Project Sdk=\"{sdk}\">");
        sb.AppendLine("  <PropertyGroup>");
        sb.AppendLine($"    <TargetFramework>{model.TargetFramework}</TargetFramework>");
        sb.AppendLine($"    {LangProps(model)}");
        sb.AppendLine("  </PropertyGroup>");
        sb.AppendLine("  <ItemGroup>");
        sb.AppendLine($"    <ProjectReference Include=\"..\\{model.ProjectName}.Application\\{model.ProjectName}.Application.csproj\" />");
        sb.AppendLine($"    <ProjectReference Include=\"..\\{model.ProjectName}.Infrastructure\\{model.ProjectName}.Infrastructure.csproj\" />");
        sb.AppendLine("  </ItemGroup>");
        sb.AppendLine("</Project>");
        return sb.ToString();
    }

    private static string RenderLaunchSettings(BaselineModel model)
    {
        var port = model.IsWebApi ? 5080 : 5081;
        var ssl = model.IsWebApi ? 7080 : 7081;
        return $$"""
            {
              "profiles": {
                "{{model.HostProjectName}}": {
                  "commandName": "Project",
                  "dotnetRunMessages": true,
                  "launchBrowser": true,
                  "applicationUrl": "https://localhost:{{ssl}};http://localhost:{{port}}",
                  "environmentVariables": {
                    "ASPNETCORE_ENVIRONMENT": "Development"
                  }
                }
              }
            }
            """;
    }

    private static string GetDiAbstractionsctionsVersion(string tfm) => tfm switch
    {
        "netcoreapp3.1" => "3.1.32",
        "net5.0" => "5.0.0",
        "net6.0" => "6.0.0",
        "net7.0" => "7.0.0",
        // EF Core 8.x requires >= 8.0.2
        "net8.0" => "8.0.2",
        "net9.0" => "9.0.0",
        "net10.0" => "10.0.0",
        _ => "8.0.2"
    };

    private static string GetConfigurationAbstractionsctionsVersion(string tfm) => tfm switch
    {
        "netcoreapp3.1" => "3.1.32",
        "net5.0" => "5.0.0",
        "net6.0" => "6.0.0",
        "net7.0" => "7.0.0",
        "net8.0" => "8.0.0",
        "net9.0" => "9.0.0",
        "net10.0" => "10.0.0",
        _ => "8.0.0"
    };

    private const string GitIgnore =
        """
        ## .NET
        bin/
        obj/
        *.user
        *.suo
        .vs/
        *.log
        logs/
        """;

    private sealed class BaselineModel
    {
        public BaselineModel(ScaffoldOptions options)
        {
            ProjectName = options.ProjectName;
            HostProjectName = options.HostProjectName;
            TargetFramework = options.Framework.Moniker;
            FrameworkDisplay = options.Framework.DisplayName;
            ProjectTypeName = options.ProjectType == ProjectType.WebApi ? "Web API" : "MVC";
            IsWebApi = options.ProjectType == ProjectType.WebApi;
            IsLegacy = options.IsLegacyHost;
        }

        public string ProjectName { get; }
        public string HostProjectName { get; }
        public string TargetFramework { get; }
        public string FrameworkDisplay { get; }
        public string ProjectTypeName { get; }
        public bool IsWebApi { get; }
        public bool IsLegacy { get; }
    }
}

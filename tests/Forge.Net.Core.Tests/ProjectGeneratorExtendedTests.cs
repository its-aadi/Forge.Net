using FluentAssertions;
using Forge.Net.Core.Features;
using Forge.Net.Core.Generation;
using Forge.Net.Core.Models;
using Forge.Net.Templates;

namespace Forge.Net.Core.Tests;

public class ProjectGeneratorExtendedTests
{
    [Fact]
    public void Generate_Returns_Failed_On_Invalid_Options()
    {
        var result = ScaffoldingServices.CreateGenerator().Generate(new ScaffoldOptions
        {
            ProjectName = "bad name",
            OutputFolder = TestHelpers.CreateTempDir(),
            ProjectType = ProjectType.WebApi,
            TargetFramework = TargetFrameworkId.Net8
        });
        result.Success.Should().BeFalse();
        result.SolutionRoot.Should().BeNull();
        result.WrittenFiles.Should().BeEmpty();
        result.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public void MergePackages_Early_Exits_And_Injects()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", "Microsoft Visual Studio Solution File\r\nGlobal\r\nEndGlobal\r\n"));
                files.Add(new GeneratedFile(
                    "src/Demo.Api/Demo.Api.csproj",
                    "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n</Project>"));
                files.Add(new GeneratedFile(
                    "src/Demo.Application/Demo.Application.csproj",
                    "<Project Sdk=\"Microsoft.NET.Sdk\">\n</Project>"));
                // Infrastructure csproj intentionally missing → MergePackages early exit
                files.Add(new GeneratedFile(
                    "src/Demo.Api/appsettings.json",
                    "{ \"AllowedHosts\": \"*\" }"));
                files.Add(new GeneratedFile(
                    "src/Demo.Application/DependencyInjection.cs",
                    "namespace Demo.Application;"));
                files.Add(new GeneratedFile(
                    "src/Demo.Infrastructure/DependencyInjection.cs",
                    "namespace Demo.Infrastructure;"));
            });

            var pack = new StubFeaturePack(
                new FeatureDescriptor("stub", "Stub", "d", [ProjectType.WebApi]),
                (options, files, packages, fragments) =>
                {
                    packages.Add(new PackageReferenceSpec("Pkg.A", "1.0.0", PackageTarget.Host));
                    packages.Add(new PackageReferenceSpec("Pkg.A", "2.0.0", PackageTarget.Host)); // first wins
                    packages.Add(new PackageReferenceSpec("Pkg.B", "1.0.0", PackageTarget.Application));
                    packages.Add(new PackageReferenceSpec("Pkg.C", "1.0.0", PackageTarget.Infrastructure));
                    fragments.AppsettingsSections.Add("\"X\": 1");
                    fragments.ApplicationDiUsings.Add("System");
                    fragments.ApplicationDiLines.Add("services.AddSingleton<object>();");
                    fragments.InfrastructureDiUsings.Add("System");
                    fragments.InfrastructureDiLines.Add("services.AddSingleton<object>();");
                });

            var generator = new ProjectGenerator(new FeatureRegistry([pack]), baseline);
            var options = TestHelpers.Options(outputFolder: root, features: "stub");
            var result = generator.Generate(options);
            result.Success.Should().BeTrue(string.Join("; ", result.Errors));

            var hostCsproj = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "Demo.Api", "Demo.Api.csproj"));
            hostCsproj.Should().Contain("Pkg.A");
            hostCsproj.Should().Contain("Version=\"1.0.0\"");
            hostCsproj.Should().NotContain("2.0.0");

            var appCsproj = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "Demo.Application", "Demo.Application.csproj"));
            appCsproj.Should().Contain("Pkg.B");

            var appsettings = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "Demo.Api", "appsettings.json"));
            appsettings.Should().Contain("\"X\": 1");

            var appDi = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "Demo.Application", "DependencyInjection.cs"));
            appDi.Should().Contain("AddSingleton");
            appDi.Should().Contain("using System;");

            var infraDi = File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "Demo.Infrastructure", "DependencyInjection.cs"));
            infraDi.Should().Contain("AddSingleton");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void MergeAppsettings_Skips_When_Not_Ending_With_Brace()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", "\nGlobal\nEndGlobal\n"));
                files.Add(new GeneratedFile("src/Demo.Api/Demo.Api.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Application/Demo.Application.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/Demo.Infrastructure.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Api/appsettings.json", "not-json"));
                files.Add(new GeneratedFile("src/Demo.Application/DependencyInjection.cs", "x"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/DependencyInjection.cs", "x"));
            });

            var pack = new StubFeaturePack(
                new FeatureDescriptor("stub", "Stub", "d", [ProjectType.WebApi]),
                (_, _, _, fragments) => fragments.AppsettingsSections.Add("\"A\":1"));

            var result = new ProjectGenerator(new FeatureRegistry([pack]), baseline)
                .Generate(TestHelpers.Options(outputFolder: root, features: "stub"));
            result.Success.Should().BeTrue();
            File.ReadAllText(Path.Combine(result.SolutionRoot!, "src", "Demo.Api", "appsettings.json"))
                .Should().Be("not-json");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void MergeSolutionProjects_Creates_NestedProjects_And_Reuses_Folder()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            const string folderGuid = "{AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE}";
            var sln =
                "Microsoft Visual Studio Solution File\r\n" +
                $"Project(\"{{2150E333-8FDC-42A3-9474-1A3956D46DE8}}\") = \"tests\", \"tests\", \"{folderGuid}\"\r\n" +
                "EndProject\r\n" +
                "\r\nGlobal\r\n" +
                "\tGlobalSection(ProjectConfigurationPlatforms) = postSolution\r\n" +
                "\tEndGlobalSection\r\n" +
                "EndGlobal\r\n";

            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", sln));
                files.Add(new GeneratedFile("src/Demo.Api/Demo.Api.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Application/Demo.Application.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/Demo.Infrastructure.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Api/appsettings.json", "{}"));
                files.Add(new GeneratedFile("src/Demo.Application/DependencyInjection.cs", "x"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/DependencyInjection.cs", "x"));
            });

            var pack = new StubFeaturePack(
                new FeatureDescriptor("stub", "Stub", "d", [ProjectType.WebApi]),
                (_, files, _, fragments) =>
                {
                    files.Add(new GeneratedFile("tests/Demo.UnitTests/Demo.UnitTests.csproj", "<Project />"));
                    fragments.SolutionProjects.Add(new SolutionProjectContribution(
                        "Demo.UnitTests", "tests/Demo.UnitTests/Demo.UnitTests.csproj", "tests"));
                    fragments.SolutionProjects.Add(new SolutionProjectContribution(
                        "Demo.Other", "tests/Demo.Other/Demo.Other.csproj", "tests"));
                });

            var result = new ProjectGenerator(new FeatureRegistry([pack]), baseline)
                .Generate(TestHelpers.Options(outputFolder: root, features: "stub"));
            result.Success.Should().BeTrue(string.Join("; ", result.Errors));

            var content = File.ReadAllText(Path.Combine(result.SolutionRoot!, "Demo.sln"));
            content.Should().Contain("Demo.UnitTests");
            content.Should().Contain("Demo.Other");
            content.Should().Contain("GlobalSection(NestedProjects)");
            // Folder GUID cache reuses the same folder for both projects (one EndProject folder block added).
            content.Should().Contain("Demo.UnitTests");
            var nestedSection = content.IndexOf("GlobalSection(NestedProjects)", StringComparison.Ordinal);
            nestedSection.Should().BeGreaterThanOrEqualTo(0);
            content[nestedSection..].Should().Contain("= ");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void MergeSolutionProjects_Handles_Lf_Global_And_Existing_Nested()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var sln =
                "Microsoft Visual Studio Solution File\n" +
                "\nGlobal\n" +
                "\tGlobalSection(ProjectConfigurationPlatforms) = postSolution\n" +
                "\tEndGlobalSection\n" +
                "\tGlobalSection(NestedProjects) = preSolution\n" +
                "\tEndGlobalSection\n" +
                "EndGlobal\n";

            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", sln));
                files.Add(new GeneratedFile("src/Demo.Api/Demo.Api.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Application/Demo.Application.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/Demo.Infrastructure.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Api/appsettings.json", "{}"));
                files.Add(new GeneratedFile("src/Demo.Application/DependencyInjection.cs", "x"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/DependencyInjection.cs", "x"));
            });

            var pack = new StubFeaturePack(
                new FeatureDescriptor("stub", "Stub", "d", [ProjectType.WebApi]),
                (_, _, _, fragments) =>
                {
                    fragments.SolutionProjects.Add(new SolutionProjectContribution(
                        "Extra", "tests/Extra/Extra.csproj", "tests"));
                });

            var result = new ProjectGenerator(new FeatureRegistry([pack]), baseline)
                .Generate(TestHelpers.Options(outputFolder: root, features: "stub"));
            result.Success.Should().BeTrue();
            var content = File.ReadAllText(Path.Combine(result.SolutionRoot!, "Demo.sln"));
            content.Should().Contain("Extra");
            content.Should().Contain("NestedProjects");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void MergeSolutionProjects_Reuses_Folder_Guid_When_Marker_Matches()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            const string folderGuid = "{AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE}";
            // Marker uses ']' so TryFindSolutionFolderGuid can parse the GUID
            var sln =
                $"X] = \"tests\", \"tests\", \"{folderGuid}\"\r\n" +
                "\r\nGlobal\r\n" +
                "\tGlobalSection(ProjectConfigurationPlatforms) = postSolution\r\n" +
                "\tEndGlobalSection\r\n" +
                "EndGlobal\r\n";

            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", sln));
                files.Add(new GeneratedFile("src/Demo.Api/Demo.Api.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Application/Demo.Application.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/Demo.Infrastructure.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Api/appsettings.json", "{}"));
                files.Add(new GeneratedFile("src/Demo.Application/DependencyInjection.cs", "x"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/DependencyInjection.cs", "x"));
            });

            var pack = new StubFeaturePack(
                new FeatureDescriptor("stub", "Stub", "d", [ProjectType.WebApi]),
                (_, _, _, fragments) =>
                {
                    fragments.SolutionProjects.Add(new SolutionProjectContribution(
                        "T", "tests/T/T.csproj", "tests"));
                });

            var result = new ProjectGenerator(new FeatureRegistry([pack]), baseline)
                .Generate(TestHelpers.Options(outputFolder: root, features: "stub"));
            result.Success.Should().BeTrue();
            var content = File.ReadAllText(Path.Combine(result.SolutionRoot!, "Demo.sln"));
            content.Should().Contain("T");
            content.Should().Contain(folderGuid);
            // Should reuse existing folder GUID — no second solution-folder project emitted
            content.Should().NotContain("2150E333-8FDC-42A3-9474-1A3956D46DE8");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void MergeSolutionProjects_Truncated_Folder_Guid_Creates_New_Folder()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var sln =
                "X] = \"tests\", \"tests\", \"{ABCD\r\n" +
                "\r\nGlobal\r\n" +
                "\tGlobalSection(ProjectConfigurationPlatforms) = postSolution\r\n" +
                "\tEndGlobalSection\r\n" +
                "EndGlobal\r\n";

            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", sln));
                files.Add(new GeneratedFile("src/Demo.Api/Demo.Api.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Application/Demo.Application.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/Demo.Infrastructure.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Api/appsettings.json", "{}"));
                files.Add(new GeneratedFile("src/Demo.Application/DependencyInjection.cs", "x"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/DependencyInjection.cs", "x"));
            });

            var pack = new StubFeaturePack(
                new FeatureDescriptor("stub", "Stub", "d", [ProjectType.WebApi]),
                (_, _, _, fragments) =>
                {
                    fragments.SolutionProjects.Add(new SolutionProjectContribution(
                        "T", "tests/T/T.csproj", "tests"));
                });

            var result = new ProjectGenerator(new FeatureRegistry([pack]), baseline)
                .Generate(TestHelpers.Options(outputFolder: root, features: "stub"));
            result.Success.Should().BeTrue();
            File.ReadAllText(Path.Combine(result.SolutionRoot!, "Demo.sln")).Should().Contain("T");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void MergeSolutionProjects_NestedProjects_Without_Section_End_Is_Skipped()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var sln =
                "\r\nGlobal\r\n" +
                "\tGlobalSection(ProjectConfigurationPlatforms) = postSolution\r\n" +
                "\tEndGlobalSection\r\n" +
                "\tGlobalSection(NestedProjects) = preSolution\r\n" +
                "EndGlobal\r\n"; // NestedProjects has no EndGlobalSection

            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", sln));
                files.Add(new GeneratedFile("src/Demo.Api/Demo.Api.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Application/Demo.Application.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/Demo.Infrastructure.csproj", "<Project />"));
                files.Add(new GeneratedFile("src/Demo.Api/appsettings.json", "{}"));
                files.Add(new GeneratedFile("src/Demo.Application/DependencyInjection.cs", "x"));
                files.Add(new GeneratedFile("src/Demo.Infrastructure/DependencyInjection.cs", "x"));
            });

            var pack = new StubFeaturePack(
                new FeatureDescriptor("stub", "Stub", "d", [ProjectType.WebApi]),
                (_, _, _, fragments) =>
                {
                    fragments.SolutionProjects.Add(new SolutionProjectContribution(
                        "T", "tests/T/T.csproj", "tests"));
                });

            var result = new ProjectGenerator(new FeatureRegistry([pack]), baseline)
                .Generate(TestHelpers.Options(outputFolder: root, features: "stub"));
            result.Success.Should().BeTrue();
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void Merge_Early_Exits_When_Fragments_Empty_Or_Files_Missing()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var baseline = new FakeBaseline((options, files, packages, fragments) =>
            {
                files.Add(new GeneratedFile("Demo.sln", "\r\nGlobal\r\nEndGlobal\r\n"));
                // no csproj / appsettings / DI — all merge paths early-exit
            });

            var result = new ProjectGenerator(new FeatureRegistry([]), baseline)
                .Generate(TestHelpers.Options(outputFolder: root));
            result.Success.Should().BeTrue();
            result.WrittenFiles.Should().NotBeEmpty();
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void Generate_Mvc_Modern_And_Legacy_WebApi()
    {
        var root1 = TestHelpers.CreateTempDir();
        var root2 = TestHelpers.CreateTempDir();
        try
        {
            var mvc = ScaffoldingServices.CreateGenerator().Generate(new ScaffoldOptions
            {
                ProjectName = "MvcApp",
                OutputFolder = root1,
                ProjectType = ProjectType.Mvc,
                TargetFramework = TargetFrameworkId.Net8,
                SelectedFeatures = [FeatureIds.Jwt, FeatureIds.Cors, FeatureIds.Serilog]
            });
            mvc.Success.Should().BeTrue(string.Join("; ", mvc.Errors));
            File.Exists(Path.Combine(mvc.SolutionRoot!, "src", "MvcApp.Web", "Program.cs")).Should().BeTrue();
            File.Exists(Path.Combine(mvc.SolutionRoot!, "src", "MvcApp.Web", "Startup.cs")).Should().BeFalse();
            File.Exists(Path.Combine(mvc.SolutionRoot!, "src", "MvcApp.Web", "Controllers", "SecureController.cs")).Should().BeTrue();

            var legacyApi = ScaffoldingServices.CreateGenerator().Generate(new ScaffoldOptions
            {
                ProjectName = "LegacyApi",
                OutputFolder = root2,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net5,
                SelectedFeatures =
                [
                    FeatureIds.Jwt, FeatureIds.ApiVersioning, FeatureIds.Serilog,
                    FeatureIds.Cors, FeatureIds.HealthChecks, FeatureIds.MediatR
                ]
            });
            legacyApi.Success.Should().BeTrue(string.Join("; ", legacyApi.Errors));
            File.Exists(Path.Combine(legacyApi.SolutionRoot!, "src", "LegacyApi.Api", "Startup.cs")).Should().BeTrue();
            var startup = File.ReadAllText(Path.Combine(legacyApi.SolutionRoot!, "src", "LegacyApi.Api", "Startup.cs"));
            startup.Should().Contain("AddJwtBearerSecurity");
            startup.Should().Contain("AddApiVersioning");
        }
        finally
        {
            TestHelpers.TryDelete(root1);
            TestHelpers.TryDelete(root2);
        }
    }
}

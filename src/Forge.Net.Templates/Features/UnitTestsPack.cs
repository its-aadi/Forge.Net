namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;

public sealed class UnitTestsPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.UnitTests,
        "Unit test project",
        "xUnit test project referencing Application.",
        [ProjectType.WebApi, ProjectType.Mvc],
        FeatureCategory.DevOps);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        var testName = $"{options.ProjectName}.UnitTests";
        var tfm = options.Framework.Moniker;
        var implicitUsings = options.IsLegacyHost ? "disable" : "enable";

        files.Add(new GeneratedFile(
            $"tests/{testName}/{testName}.csproj",
            $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>{tfm}</TargetFramework>
                <Nullable>enable</Nullable>
                <ImplicitUsings>{implicitUsings}</ImplicitUsings>
                <IsPackable>false</IsPackable>
                <LangVersion>latest</LangVersion>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.NET.Test.Sdk" Version="{PackageVersionMap.Resolve("Microsoft.NET.Test.Sdk", options.Framework)}" />
                <PackageReference Include="xunit" Version="{PackageVersionMap.Resolve("xunit", options.Framework)}" />
                <PackageReference Include="xunit.runner.visualstudio" Version="{PackageVersionMap.Resolve("xunit.runner.visualstudio", options.Framework)}" />
              </ItemGroup>
              <ItemGroup>
                <ProjectReference Include="..\..\src\{options.ProjectName}.Application\{options.ProjectName}.Application.csproj" />
              </ItemGroup>
            </Project>
            """));

        files.Add(new GeneratedFile(
            $"tests/{testName}/SmokeTests.cs",
            $$"""
            using Xunit;

            namespace {{testName}};

            public class SmokeTests
            {
                [Fact]
                public void Placeholder_Succeeds()
                {
                    Assert.True(true);
                }
            }
            """));

        hostFragments.SolutionProjects.Add(new SolutionProjectContribution(
            testName,
            $"tests/{testName}/{testName}.csproj",
            "tests"));
    }
}

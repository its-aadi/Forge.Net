using FluentAssertions;
using Forge.Net.Core.Models;
using Forge.Net.Core.Validation;

namespace Forge.Net.Core.Tests;

public class ScaffoldOptionsTests
{
    [Fact]
    public void WebApi_Host_Names()
    {
        var o = TestHelpers.Options(projectType: ProjectType.WebApi, outputFolder: @"C:\out");
        o.HostProjectName.Should().Be("Demo.Api");
        o.HostFolderName.Should().Be("Api");
        o.SolutionRoot.Should().Be(Path.Combine(@"C:\out", "Demo"));
        o.IsLegacyHost.Should().BeFalse();
        o.Framework.Moniker.Should().Be("net8.0");
    }

    [Fact]
    public void Mvc_Host_Names_And_Legacy()
    {
        var o = TestHelpers.Options(projectType: ProjectType.Mvc, tfm: TargetFrameworkId.NetCore31, outputFolder: @"C:\out");
        o.HostProjectName.Should().Be("Demo.Web");
        o.HostFolderName.Should().Be("Web");
        o.IsLegacyHost.Should().BeTrue();
    }
}

public class TargetFrameworksTests
{
    [Theory]
    [InlineData(TargetFrameworkId.NetCore31, "netcoreapp3.1", true)]
    [InlineData(TargetFrameworkId.Net5, "net5.0", true)]
    [InlineData(TargetFrameworkId.Net6, "net6.0", false)]
    [InlineData(TargetFrameworkId.Net7, "net7.0", false)]
    [InlineData(TargetFrameworkId.Net8, "net8.0", false)]
    [InlineData(TargetFrameworkId.Net9, "net9.0", false)]
    [InlineData(TargetFrameworkId.Net10, "net10.0", false)]
    public void Get_Returns_Expected(TargetFrameworkId id, string moniker, bool legacy)
    {
        var info = TargetFrameworks.Get(id);
        info.Moniker.Should().Be(moniker);
        info.IsLegacyHost.Should().Be(legacy);
    }

    [Theory]
    [InlineData("net8.0")]
    [InlineData("NET8.0")]
    [InlineData("NetCoreApp3.1")]
    public void GetByMoniker_Is_CaseInsensitive(string moniker)
    {
        var info = TargetFrameworks.GetByMoniker(moniker);
        info.Should().NotBeNull();
    }

    [Fact]
    public void Get_Unknown_Throws()
    {
        // Avoid ids used by UnreachableBranchCoverageTests (e.g. 998/999) while All is mutated.
        var act = () => TargetFrameworks.Get((TargetFrameworkId)12345);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void GetByMoniker_Unknown_Throws()
    {
        // Avoid monikers temporarily injected by UnreachableBranchCoverageTests (e.g. net99.0).
        var act = () => TargetFrameworks.GetByMoniker("not-a-real-tfm");
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void All_Contains_Seven_Frameworks() =>
        TargetFrameworks.All.Should().HaveCount(7);
}

public class FeatureDescriptorTests
{
    [Theory]
    [InlineData(FeatureCategory.ApiOnly, FeatureCategories.ApiOnly)]
    [InlineData(FeatureCategory.Data, FeatureCategories.Data)]
    [InlineData(FeatureCategory.DevOps, FeatureCategories.DevOps)]
    [InlineData(FeatureCategory.CrossCutting, FeatureCategories.CrossCutting)]
    public void CategoryDisplay_Maps(FeatureCategory category, string expected)
    {
        var d = new FeatureDescriptor("id", "Name", "Desc", [ProjectType.WebApi], category);
        d.CategoryDisplay.Should().Be(expected);
        d.Id.Should().Be("id");
        d.Name.Should().Be("Name");
        d.Description.Should().Be("Desc");
    }
}

public class ValidationResultTests
{
    [Fact]
    public void Success_And_Failure_Factories()
    {
        var ok = ValidationResult.Success("warn");
        ok.IsValid.Should().BeTrue();
        ok.Errors.Should().BeEmpty();
        ok.Warnings.Should().ContainSingle().Which.Should().Be("warn");

        var fail = ValidationResult.Failure("err");
        fail.IsValid.Should().BeFalse();
        fail.Errors.Should().ContainSingle().Which.Should().Be("err");
        fail.Warnings.Should().BeEmpty();
    }
}

public class ScaffoldValidatorExtendedTests
{
    [Fact]
    public void Requires_Project_Name()
    {
        var folder = TestHelpers.CreateTempDir();
        try
        {
            var result = ScaffoldValidator.Validate(new ScaffoldOptions
            {
                ProjectName = "   ",
                OutputFolder = folder,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8
            });
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain("Project name is required.");
        }
        finally
        {
            TestHelpers.TryDelete(folder);
        }
    }

    [Fact]
    public void Requires_Output_Folder()
    {
        var result = ScaffoldValidator.Validate(new ScaffoldOptions
        {
            ProjectName = "MyApp",
            OutputFolder = "  ",
            ProjectType = ProjectType.WebApi,
            TargetFramework = TargetFrameworkId.Net8
        });
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain("Output folder is required.");
    }

    [Fact]
    public void Rejects_Missing_Output_Folder()
    {
        var missing = Path.Combine(Path.GetTempPath(), "Forge.NetMissing_" + Guid.NewGuid().ToString("N"));
        var result = ScaffoldValidator.Validate(new ScaffoldOptions
        {
            ProjectName = "MyApp",
            OutputFolder = missing,
            ProjectType = ProjectType.WebApi,
            TargetFramework = TargetFrameworkId.Net8
        });
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Output folder does not exist"));
    }

    [Fact]
    public void Rejects_NonEmpty_Destination()
    {
        var folder = TestHelpers.CreateTempDir();
        var dest = Path.Combine(folder, "MyApp");
        Directory.CreateDirectory(dest);
        File.WriteAllText(Path.Combine(dest, "x.txt"), "x");
        try
        {
            var result = ScaffoldValidator.Validate(new ScaffoldOptions
            {
                ProjectName = "MyApp",
                OutputFolder = folder,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8
            });
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.StartsWith("Destination is not empty:"));
        }
        finally
        {
            TestHelpers.TryDelete(folder);
        }
    }

    [Fact]
    public void Allows_Empty_Existing_Destination()
    {
        var folder = TestHelpers.CreateTempDir();
        Directory.CreateDirectory(Path.Combine(folder, "MyApp"));
        try
        {
            var result = ScaffoldValidator.Validate(new ScaffoldOptions
            {
                ProjectName = "MyApp",
                OutputFolder = folder,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8
            });
            result.IsValid.Should().BeTrue();
        }
        finally
        {
            TestHelpers.TryDelete(folder);
        }
    }

    [Fact]
    public void Accepts_Underscore_Names()
    {
        var folder = TestHelpers.CreateTempDir();
        try
        {
            var result = ScaffoldValidator.Validate(new ScaffoldOptions
            {
                ProjectName = "_X.Y2",
                OutputFolder = folder,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8
            });
            result.IsValid.Should().BeTrue();
        }
        finally
        {
            TestHelpers.TryDelete(folder);
        }
    }

    [Fact]
    public void Warns_When_DotNet_Unavailable()
    {
        var folder = TestHelpers.CreateTempDir();
        var oldPath = Environment.GetEnvironmentVariable("PATH");
        try
        {
            Environment.SetEnvironmentVariable("PATH", "");
            var result = ScaffoldValidator.Validate(new ScaffoldOptions
            {
                ProjectName = "MyApp",
                OutputFolder = folder,
                ProjectType = ProjectType.WebApi,
                TargetFramework = TargetFrameworkId.Net8
            });
            result.Warnings.Should().Contain(w => w.Contains("dotnet SDK was not found"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", oldPath);
            TestHelpers.TryDelete(folder);
        }
    }
}

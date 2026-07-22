using System.Reflection;
using System.Reflection.Emit;
using FluentAssertions;
using Forge.Net.Core.Models;
using Forge.Net.Templates.Baseline;
using Forge.Net.Templates.Features;

namespace Forge.Net.Core.Tests;

/// <summary>
/// Covers defensive default / contradictory-TFM branches without changing production code.
/// </summary>
public class UnreachableBranchCoverageTests
{
    private static void SetInitOnlyStaticField(FieldInfo field, object? value)
    {
        var setter = new DynamicMethod(
            "Set_" + field.Name,
            typeof(void),
            [typeof(object)],
            field.DeclaringType!.Module,
            skipVisibility: true);
        var il = setter.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        if (field.FieldType.IsValueType)
            il.Emit(OpCodes.Unbox_Any, field.FieldType);
        else
            il.Emit(OpCodes.Castclass, field.FieldType);
        il.Emit(OpCodes.Stsfld, field);
        il.Emit(OpCodes.Ret);
        ((Action<object?>)setter.CreateDelegate(typeof(Action<object?>)))(value);
    }

    private static FieldInfo GetAllBackingField() =>
        typeof(TargetFrameworks).GetField("<All>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TargetFrameworks.All backing field not found.");

    private static FieldInfo GetProjectNameRegexField() =>
        typeof(Forge.Net.Core.Validation.ScaffoldValidator).GetField(
            "ProjectNameRegex", BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("ProjectNameRegex not found.");

    [Fact]
    public void DockerPack_Default_Sdk_Tag()
    {
        var unknown = (TargetFrameworkId)999;
        var field = GetAllBackingField();
        var original = field.GetValue(null);
        try
        {
            SetInitOnlyStaticField(field,
                TargetFrameworks.All.Append(
                    new TargetFrameworkInfo(unknown, "Unknown", "net99.0", false)).ToList());

            TestHelpers.ContributePack(
                new DockerPack(),
                TestHelpers.Options(tfm: unknown, outputFolder: TestHelpers.CreateTempDir()),
                out var files, out _, out _);

            files.Single(f => f.RelativePath == "Dockerfile").Content
                .Should().Contain("mcr.microsoft.com/dotnet/sdk:8.0");
        }
        finally
        {
            SetInitOnlyStaticField(field, original!);
        }
    }

    [Fact]
    public void BaselineContributor_Default_Package_Versions_Via_Private_Helpers()
    {
        var di = typeof(BaselineContributor).GetMethod(
            "GetDiAbstractionsctionsVersion",
            BindingFlags.NonPublic | BindingFlags.Static);
        var cfg = typeof(BaselineContributor).GetMethod(
            "GetConfigurationAbstractionsctionsVersion",
            BindingFlags.NonPublic | BindingFlags.Static);

        di.Should().NotBeNull();
        cfg.Should().NotBeNull();
        di!.Invoke(null, ["net-unknown"]).Should().Be("8.0.2");
        cfg!.Invoke(null, ["net-unknown"]).Should().Be("8.0.0");
    }

    [Fact]
    public void ApiVersioning_LegacyPackages_On_NonLegacy_Host()
    {
        var field = GetAllBackingField();
        var original = (IReadOnlyList<TargetFrameworkInfo>)field.GetValue(null)!;
        try
        {
            SetInitOnlyStaticField(field,
                (IReadOnlyList<TargetFrameworkInfo>)
                [
                    new TargetFrameworkInfo(TargetFrameworkId.Net5, ".NET 5 modern-host", "net5.0", false),
                    .. original.Where(x => x.Id != TargetFrameworkId.Net5)
                ]);

            TestHelpers.ContributePack(
                new ApiVersioningPack(),
                TestHelpers.Options(tfm: TargetFrameworkId.Net5, outputFolder: TestHelpers.CreateTempDir()),
                out _, out var packages, out var fragments);

            packages.Should().Contain(p => p.PackageId == "Microsoft.AspNetCore.Mvc.Versioning");
            fragments.ConfigureServices.Should().Contain(l => l.Contains("builder.Services.AddApiVersioning"));
        }
        finally
        {
            SetInitOnlyStaticField(field, original);
        }
    }

    [Fact]
    public void ApiVersioning_ModernPackages_On_Legacy_Host()
    {
        var field = GetAllBackingField();
        var original = (IReadOnlyList<TargetFrameworkInfo>)field.GetValue(null)!;
        try
        {
            SetInitOnlyStaticField(field,
                (IReadOnlyList<TargetFrameworkInfo>)
                [
                    new TargetFrameworkInfo(TargetFrameworkId.Net6, ".NET 6 legacy-host", "net6.0", true),
                    .. original.Where(x => x.Id != TargetFrameworkId.Net6)
                ]);

            TestHelpers.ContributePack(
                new ApiVersioningPack(),
                TestHelpers.Options(tfm: TargetFrameworkId.Net6, outputFolder: TestHelpers.CreateTempDir()),
                out _, out var packages, out var fragments);

            packages.Should().Contain(p => p.PackageId == "Asp.Versioning.Mvc");
            fragments.ConfigureServices.Should().Contain(l => l.Contains("services.AddApiVersioning"));
        }
        finally
        {
            SetInitOnlyStaticField(field, original);
        }
    }

    [Fact]
    public void Consecutive_Dots_Branch_Via_Regex_Bypass()
    {
        var field = GetProjectNameRegexField();
        var original = field.GetValue(null)!;
        try
        {
            SetInitOnlyStaticField(field,
                new System.Text.RegularExpressions.Regex(".*", System.Text.RegularExpressions.RegexOptions.Compiled));

            var folder = TestHelpers.CreateTempDir();
            try
            {
                var result = Forge.Net.Core.Validation.ScaffoldValidator.Validate(new ScaffoldOptions
                {
                    ProjectName = "Contoso..Catalog",
                    OutputFolder = folder,
                    ProjectType = ProjectType.WebApi,
                    TargetFramework = TargetFrameworkId.Net8
                });
                result.IsValid.Should().BeFalse();
                result.Errors.Should().Contain("Project name cannot contain consecutive dots.");
            }
            finally
            {
                TestHelpers.TryDelete(folder);
            }
        }
        finally
        {
            SetInitOnlyStaticField(field, original);
        }
    }
}

using FluentAssertions;
using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Templates;

namespace Forge.Net.Core.Tests;

public class FeatureRegistryExtendedTests
{
    [Fact]
    public void GetAvailable_Without_Framework_Includes_RateLimiting()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var ids = registry.GetAvailable(ProjectType.WebApi).Select(f => f.Id).ToList();
        ids.Should().Contain(FeatureIds.RateLimiting);
    }

    [Fact]
    public void GetAvailable_Ordered_By_Category_Then_Name()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var list = registry.GetAvailable(ProjectType.WebApi, TargetFrameworkId.Net8);
        var expected = list.OrderBy(d => d.Category).ThenBy(d => d.Name).ToList();
        list.Should().Equal(expected);
    }

    [Fact]
    public void ResolveSelected_Throws_On_Unknown()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var options = TestHelpers.Options(features: "not-a-feature");
        var act = () => registry.ResolveSelected(options);
        act.Should().Throw<InvalidOperationException>().WithMessage("Unknown feature 'not-a-feature'.");
    }

    [Fact]
    public void ResolveSelected_Skips_Unsupported()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var options = TestHelpers.Options(
            projectType: ProjectType.Mvc,
            tfm: TargetFrameworkId.Net8,
            features: [FeatureIds.RateLimiting, FeatureIds.Serilog]);
        var packs = registry.ResolveSelected(options);
        packs.Select(p => p.Descriptor.Id).Should().Equal(FeatureIds.Serilog);
    }

    [Fact]
    public void ResolveSelected_Skips_Below_Minimum_Framework()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var options = TestHelpers.Options(
            tfm: TargetFrameworkId.Net6,
            features: [FeatureIds.RateLimiting, FeatureIds.Cors]);
        var packs = registry.ResolveSelected(options);
        packs.Select(p => p.Descriptor.Id).Should().Equal(FeatureIds.Cors);
    }

    [Fact]
    public void ResolveSelected_Is_CaseInsensitive_And_Distinct()
    {
        var registry = ScaffoldingServices.CreateFeatureRegistry();
        var options = TestHelpers.Options(features: ["SERILOG", "serilog", "Serilog"]);
        var packs = registry.ResolveSelected(options);
        packs.Should().ContainSingle().Which.Descriptor.Id.Should().Be(FeatureIds.Serilog);
    }

    [Fact]
    public void Duplicate_Pack_Ids_In_Ctor_Throw()
    {
        var pack = new StubFeaturePack(new FeatureDescriptor("x", "X", "d", [ProjectType.WebApi]));
        var act = () => new FeatureRegistry([pack, pack]);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Supports_Extension_Methods_Via_Interface()
    {
        var pack = ScaffoldingServices.CreateFeaturePacks().First(p => p.Descriptor.Id == FeatureIds.RateLimiting);
        pack.Supports(ProjectType.WebApi).Should().BeTrue();
        pack.Supports(ProjectType.Mvc).Should().BeFalse();
        pack.Supports(TestHelpers.Options(tfm: TargetFrameworkId.Net6)).Should().BeFalse();
        pack.Supports(TestHelpers.Options(tfm: TargetFrameworkId.Net7)).Should().BeTrue();
    }
}

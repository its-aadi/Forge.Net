namespace Forge.Net.Core.Models;

public enum FeatureCategory
{
    CrossCutting,
    ApiOnly,
    Data,
    DevOps
}

public sealed record FeatureDescriptor(
    string Id,
    string Name,
    string Description,
    IReadOnlyList<ProjectType> SupportedProjectTypes,
    FeatureCategory Category = FeatureCategory.CrossCutting,
    TargetFrameworkId? MinimumFrameworkId = null)
{
    public string CategoryDisplay => Category switch
    {
        FeatureCategory.ApiOnly => FeatureCategories.ApiOnly,
        FeatureCategory.Data => FeatureCategories.Data,
        FeatureCategory.DevOps => FeatureCategories.DevOps,
        _ => FeatureCategories.CrossCutting
    };
}

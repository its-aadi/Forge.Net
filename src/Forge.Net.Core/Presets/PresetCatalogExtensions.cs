namespace Forge.Net.Core.Presets;

using Forge.Net.Core.Models;

public sealed record PresetOption(
    string Name,
    string Description,
    IReadOnlyList<string> FeatureIds,
    bool IsCustom);

public static class PresetCatalogExtensions
{
    public static IReadOnlyList<PresetOption> GetPresetOptions(ProjectType projectType, TargetFrameworkId frameworkId)
    {
        var builtIn = PresetCatalog.For(projectType).Select(p => new PresetOption(
            p.Name,
            p.Description,
            PresetCatalog.ResolveFeatureIds(p, projectType, frameworkId),
            IsCustom: false));

        var custom = CustomPresetStore.Load()
            .Where(p => p.ProjectType.Equals(projectType.ToString(), StringComparison.OrdinalIgnoreCase))
            .Select(p => new PresetOption(p.Name, p.Description, p.FeatureIds, IsCustom: true));

        return builtIn.Concat(custom).ToList();
    }

    public static void SaveCustomPreset(
        string name,
        string description,
        ProjectType projectType,
        TargetFrameworkId frameworkId,
        IEnumerable<string> featureIds) =>
        CustomPresetStore.Upsert(new CustomPresetDefinition(
            name,
            description,
            projectType.ToString(),
            frameworkId.ToString(),
            featureIds.Distinct(StringComparer.OrdinalIgnoreCase).ToList()));
}

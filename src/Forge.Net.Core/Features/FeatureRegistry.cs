namespace Forge.Net.Core.Features;

using Forge.Net.Core.Models;

public sealed class FeatureRegistry
{
    private readonly Dictionary<string, IFeaturePack> _packs;

    public FeatureRegistry(IEnumerable<IFeaturePack> packs)
    {
        _packs = packs.ToDictionary(p => p.Descriptor.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<FeatureDescriptor> GetAvailable(ProjectType projectType) =>
        GetAvailable(projectType, null);

    public IReadOnlyList<FeatureDescriptor> GetAvailable(
        ProjectType projectType,
        TargetFrameworkId? frameworkId) =>
        _packs.Values
            .Where(p => p.Supports(projectType))
            .Where(p => frameworkId is null ||
                        p.Descriptor.MinimumFrameworkId is null ||
                        frameworkId.Value >= p.Descriptor.MinimumFrameworkId.Value)
            .Select(p => p.Descriptor)
            .OrderBy(d => d.Category)
            .ThenBy(d => d.Name)
            .ToList();

    public IReadOnlyList<IFeaturePack> ResolveSelected(ScaffoldOptions options)
    {
        var selected = new List<IFeaturePack>();
        foreach (var id in options.SelectedFeatures.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!_packs.TryGetValue(id, out var pack))
                throw new InvalidOperationException($"Unknown feature '{id}'.");

            if (!pack.Supports(options))
                continue;

            selected.Add(pack);
        }

        return selected;
    }
}

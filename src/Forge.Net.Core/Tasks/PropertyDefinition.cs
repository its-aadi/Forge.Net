namespace Forge.Net.Core.Tasks;

public sealed class PropertyDefinition
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public bool IsRequired { get; init; }

    public static IReadOnlyList<PropertyDefinition> DefaultEntityProperties { get; } =
    [
        new() { Name = "Id", Type = "int", IsRequired = true },
        new() { Name = "Name", Type = "string", IsRequired = true }
    ];
}

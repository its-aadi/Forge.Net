namespace Forge.Net.Core.Tasks;

public abstract class TaskOptions
{
    public bool ForceOverwrite { get; init; }
}

public sealed class EntityTaskOptions : TaskOptions
{
    public required string EntityName { get; init; }
    public IReadOnlyList<PropertyDefinition> Properties { get; init; } = PropertyDefinition.DefaultEntityProperties;
    public bool IncludeEfPersistence { get; init; } = true;
}

public sealed class DtoValidatorTaskOptions : TaskOptions
{
    public required string DtoName { get; init; }
    public IReadOnlyList<PropertyDefinition> Properties { get; init; } = PropertyDefinition.DefaultEntityProperties;
}

public sealed class MediatRFeatureTaskOptions : TaskOptions
{
    public required string FeatureName { get; init; }
    public MediatRFeatureKind Kind { get; init; } = MediatRFeatureKind.Command;
    public string? ReturnType { get; init; }
    public string? EntityName { get; init; }
}

public sealed class ControllerTaskOptions : TaskOptions
{
    public required string ControllerName { get; init; }
    public required string EntityName { get; init; }
    public string? RoutePrefix { get; init; }
    public bool WireCrudEndpoints { get; init; }
}

public sealed class CrudTaskOptions : TaskOptions
{
    public required string EntityName { get; init; }
    public IReadOnlyList<PropertyDefinition> Properties { get; init; } = PropertyDefinition.DefaultEntityProperties;
    public bool IncludeEfPersistence { get; init; } = true;
    public bool IncludeValidators { get; init; } = true;
}

public sealed class RepositoryTaskOptions : TaskOptions
{
    public required string EntityName { get; init; }
}

public sealed class EfConfigurationTaskOptions : TaskOptions
{
    public required string EntityName { get; init; }
    public IReadOnlyList<PropertyDefinition> Properties { get; init; } = PropertyDefinition.DefaultEntityProperties;
}

public sealed class AddFeatureTaskOptions : TaskOptions
{
    public required string FeatureId { get; init; }
}

namespace Forge.Net.Templates;

using Forge.Net.Core.Features;
using Forge.Net.Core.Generation;
using Forge.Net.Core.Tasks;
using Forge.Net.Templates.Tasks;

public static class TaskServices
{
    public static TaskRegistry CreateTaskRegistry() =>
        new(CreateTaskPacks());

    public static IReadOnlyList<IRepetitiveTask> CreateTaskPacks() =>
    [
        new EntityTaskPack(),
        new DtoValidatorTaskPack(),
        new MediatRFeatureTaskPack(),
        new ControllerTaskPack(),
        new CrudTaskPack(),
        new RepositoryTaskPack(),
        new EfConfigurationTaskPack(),
        new AddFeatureTaskPack(ScaffoldingServices.CreateFeatureRegistry())
    ];

    public static TaskGenerator CreateTaskGenerator() =>
        new(CreateTaskRegistry());
}

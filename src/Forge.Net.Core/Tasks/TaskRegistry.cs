namespace Forge.Net.Core.Tasks;

using Forge.Net.Core.Analysis;

public sealed class TaskRegistry
{
    private readonly Dictionary<string, IRepetitiveTask> _tasks;

    public TaskRegistry(IEnumerable<IRepetitiveTask> tasks)
    {
        _tasks = tasks.ToDictionary(t => t.Descriptor.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<RepetitiveTaskDescriptor> GetAll() =>
        _tasks.Values.Select(t => t.Descriptor).OrderBy(d => d.Category).ThenBy(d => d.Name).ToList();

    public IReadOnlyList<TaskAvailability> GetAvailability(ForgeProjectContext context) =>
        _tasks.Values
            .Select(t =>
            {
                var reason = t.GetUnavailableReason(context);
                return new TaskAvailability(t.Descriptor, reason is null, reason);
            })
            .OrderBy(a => a.Descriptor.Category)
            .ThenBy(a => a.Descriptor.Name)
            .ToList();

    public IRepetitiveTask Get(string taskId)
    {
        if (!_tasks.TryGetValue(taskId, out var task))
            throw new InvalidOperationException($"Unknown task '{taskId}'.");

        return task;
    }

    public bool TryGet(string taskId, out IRepetitiveTask? task) =>
        _tasks.TryGetValue(taskId, out task);
}

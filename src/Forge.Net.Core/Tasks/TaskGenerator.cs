namespace Forge.Net.Core.Tasks;

using Forge.Net.Core.Analysis;

public sealed class TaskGenerator
{
    private readonly TaskRegistry _registry;

    public TaskGenerator(TaskRegistry registry)
    {
        _registry = registry;
    }

    public TaskPreviewResult Preview(ForgeProjectContext context, string taskId, TaskOptions options)
    {
        var task = _registry.Get(taskId);
        if (!task.CanRun(context))
            return TaskPreviewResult.Fail(task.GetUnavailableReason(context) ?? "Task is not available.");

        return task.Preview(context, options);
    }

    public TaskDiffPreviewResult PreviewDiffs(ForgeProjectContext context, string taskId, TaskOptions options)
    {
        var preview = Preview(context, taskId, options);
        if (!preview.Success)
            return TaskDiffPreviewResult.Fail(preview.Errors.ToArray());

        return TaskDiffBuilder.Build(context, preview.Operations, options);
    }

    public TaskResult ExecuteOperations(
        ForgeProjectContext context,
        IReadOnlyList<TaskFileOperation> operations,
        TaskOptions options)
    {
        var diffPreview = TaskDiffBuilder.Build(context, operations, options);
        if (diffPreview.HasBlockingIssues)
            return TaskResult.Failed(
                diffPreview.Files.Where(f => f.BlockReason is not null).Select(f => f.BlockReason!).ToList(),
                []);

        var written = new List<string>();
        var patched = new List<string>();
        var errors = new List<string>();

        foreach (var op in operations)
        {
            var fullPath = Path.Combine(context.SolutionRoot, op.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            var dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            if (op.IsPatch)
            {
                if (!File.Exists(fullPath))
                {
                    errors.Add($"Cannot patch missing file: {op.RelativePath}");
                    continue;
                }

                var existing = File.ReadAllText(fullPath);
                var merged = FilePatchers.MergePatch(op.RelativePath, existing, op.Content, context);
                if (merged is null)
                {
                    errors.Add($"Could not patch existing file: {op.RelativePath}");
                    continue;
                }

                if (merged != existing)
                    File.WriteAllText(fullPath, merged);

                patched.Add(op.RelativePath);
                continue;
            }

            if (File.Exists(fullPath))
            {
                var existing = File.ReadAllText(fullPath);
                if (existing != op.Content)
                    File.WriteAllText(fullPath, op.Content);

                patched.Add(op.RelativePath);
                continue;
            }

            File.WriteAllText(fullPath, op.Content);
            written.Add(op.RelativePath);
        }

        return errors.Count > 0
            ? TaskResult.Failed(errors, [])
            : TaskResult.Succeeded(written, patched, []);
    }

    public TaskResult Execute(ForgeProjectContext context, string taskId, TaskOptions options)
    {
        var preview = Preview(context, taskId, options);
        if (!preview.Success)
            return TaskResult.Failed(preview.Errors, []);

        return ExecuteOperations(context, preview.Operations, options);
    }
}

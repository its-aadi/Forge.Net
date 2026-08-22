namespace Forge.Net.Core.Tasks;

using Forge.Net.Core.Analysis;

public interface IRepetitiveTask
{
    RepetitiveTaskDescriptor Descriptor { get; }

    bool CanRun(ForgeProjectContext context);

    string? GetUnavailableReason(ForgeProjectContext context);

    TaskValidationResult Validate(ForgeProjectContext context, TaskOptions options);

    TaskPreviewResult Preview(ForgeProjectContext context, TaskOptions options);
}

public abstract class RepetitiveTask<TOptions> : IRepetitiveTask where TOptions : TaskOptions
{
    public abstract RepetitiveTaskDescriptor Descriptor { get; }

    public bool CanRun(ForgeProjectContext context) =>
        GetUnavailableReason(context) is null;

    public virtual string? GetUnavailableReason(ForgeProjectContext context)
    {
        foreach (var feature in Descriptor.RequiredFeatures)
        {
            if (!context.HasFeature(feature))
                return $"Requires '{feature}' integration (not detected in this solution).";
        }

        return null;
    }

    public TaskValidationResult Validate(ForgeProjectContext context, TaskOptions options)
    {
        if (options is not TOptions typed)
            return TaskValidationResult.Failure($"Invalid options type for task '{Descriptor.Id}'.");

        return ValidateTyped(context, typed);
    }

    public TaskPreviewResult Preview(ForgeProjectContext context, TaskOptions options)
    {
        if (options is not TOptions typed)
            return TaskPreviewResult.Fail($"Invalid options type for task '{Descriptor.Id}'.");

        var validation = ValidateTyped(context, typed);
        if (!validation.IsValid)
            return TaskPreviewResult.Fail(validation.Errors.ToArray());

        return PreviewTyped(context, typed);
    }

    protected abstract TaskValidationResult ValidateTyped(ForgeProjectContext context, TOptions options);

    protected abstract TaskPreviewResult PreviewTyped(ForgeProjectContext context, TOptions options);
}

namespace Forge.Net.Core.Tasks;

using Forge.Net.Core.Models;

public sealed record TaskFileOperation(
    string RelativePath,
    string Content,
    bool IsPatch);

public sealed record TaskResult(
    bool Success,
    IReadOnlyList<string> WrittenFiles,
    IReadOnlyList<string> PatchedFiles,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings)
{
    public static TaskResult Succeeded(
        IReadOnlyList<string> written,
        IReadOnlyList<string> patched,
        IReadOnlyList<string> warnings) =>
        new(true, written, patched, [], warnings);

    public static TaskResult Failed(IReadOnlyList<string> errors, IReadOnlyList<string> warnings) =>
        new(false, [], [], errors, warnings);
}

public sealed record TaskPreviewResult(
    bool Success,
    IReadOnlyList<TaskFileOperation> Operations,
    IReadOnlyList<string> Errors)
{
    public static TaskPreviewResult Ok(IReadOnlyList<TaskFileOperation> operations) =>
        new(true, operations, []);

    public static TaskPreviewResult Fail(params string[] errors) =>
        new(false, [], errors);
}

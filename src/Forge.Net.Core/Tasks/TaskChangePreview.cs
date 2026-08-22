namespace Forge.Net.Core.Tasks;

public enum TaskChangeKind
{
    Create,
    Patch,
    Overwrite,
    Unchanged
}

public sealed record TaskFileChange(
    string RelativePath,
    TaskChangeKind Kind,
    string? BeforeContent,
    string AfterContent,
    string DiffText,
    bool WillApply,
    string? BlockReason);

public sealed record TaskChangePreviewResult(
    bool Success,
    IReadOnlyList<TaskFileChange> Changes,
    IReadOnlyList<string> Errors)
{
    public static TaskChangePreviewResult Ok(IReadOnlyList<TaskFileChange> changes) =>
        new(true, changes, []);

    public static TaskChangePreviewResult Fail(params string[] errors) =>
        new(false, [], errors);

    public bool CanApply => Success && Changes.All(c => c.WillApply);

    public string FormatAllDiffs()
    {
        if (Changes.Count == 0)
            return "(No file changes)";

        return string.Join(
            Environment.NewLine + Environment.NewLine,
            Changes.Select(c =>
            {
                var tag = c.Kind switch
                {
                    TaskChangeKind.Create => "new",
                    TaskChangeKind.Patch => "patch",
                    TaskChangeKind.Overwrite => "overwrite",
                    _ => "unchanged"
                };
                var header = $"=== [{tag}] {c.RelativePath} ===";
                if (!c.WillApply && c.BlockReason is not null)
                    header += $"{Environment.NewLine}!!! BLOCKED: {c.BlockReason}";
                return header + Environment.NewLine + c.DiffText;
            }));
    }
}

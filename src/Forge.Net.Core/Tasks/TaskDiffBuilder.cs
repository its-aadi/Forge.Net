namespace Forge.Net.Core.Tasks;

using Forge.Net.Core.Analysis;

public enum TaskFileChangeKind
{
    Add,
    Modify,
    Blocked
}

public sealed record TaskFileDiff(
    string RelativePath,
    TaskFileChangeKind Kind,
    string BeforeContent,
    string AfterContent,
    string DiffText,
    string? BlockReason);

public sealed record TaskDiffPreviewResult(
    bool Success,
    IReadOnlyList<TaskFileDiff> Files,
    IReadOnlyList<TaskFileOperation> Operations,
    IReadOnlyList<string> Errors)
{
    public static TaskDiffPreviewResult Ok(
        IReadOnlyList<TaskFileDiff> files,
        IReadOnlyList<TaskFileOperation> operations) =>
        new(true, files, operations, []);

    public static TaskDiffPreviewResult Fail(params string[] errors) =>
        new(false, [], [], errors);

    public bool HasBlockingIssues => Files.Any(f => f.Kind == TaskFileChangeKind.Blocked);
}

public static class TaskDiffBuilder
{
    public static TaskDiffPreviewResult Build(
        ForgeProjectContext context,
        IReadOnlyList<TaskFileOperation> operations,
        TaskOptions options)
    {
        var diffs = new List<TaskFileDiff>();

        foreach (var op in operations)
        {
            var fullPath = Path.Combine(
                context.SolutionRoot,
                op.RelativePath.Replace('/', Path.DirectorySeparatorChar));

            if (op.IsPatch)
            {
                if (!File.Exists(fullPath))
                {
                    diffs.Add(new TaskFileDiff(
                        op.RelativePath,
                        TaskFileChangeKind.Blocked,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        $"Cannot patch missing file: {op.RelativePath}"));
                    continue;
                }

                var before = File.ReadAllText(fullPath);
                var after = FilePatchers.MergePatch(op.RelativePath, before, op.Content, context);
                if (after is null)
                {
                    diffs.Add(new TaskFileDiff(
                        op.RelativePath,
                        TaskFileChangeKind.Blocked,
                        before,
                        string.Empty,
                        TextDiff.CreateUnified(op.RelativePath, before, before),
                        $"Could not compute patch for: {op.RelativePath}"));
                    continue;
                }

                if (before == after)
                {
                    diffs.Add(new TaskFileDiff(
                        op.RelativePath,
                        TaskFileChangeKind.Modify,
                        before,
                        after,
                        "(no changes — already applied)",
                        null));
                    continue;
                }

                diffs.Add(new TaskFileDiff(
                    op.RelativePath,
                    TaskFileChangeKind.Modify,
                    before,
                    after,
                    TextDiff.CreateUnified(op.RelativePath, before, after),
                    null));
                continue;
            }

            if (File.Exists(fullPath))
            {
                var existing = File.ReadAllText(fullPath);
                if (existing == op.Content)
                {
                    diffs.Add(new TaskFileDiff(
                        op.RelativePath,
                        TaskFileChangeKind.Modify,
                        existing,
                        op.Content,
                        "(no changes — already applied)",
                        null));
                    continue;
                }

                diffs.Add(new TaskFileDiff(
                    op.RelativePath,
                    TaskFileChangeKind.Modify,
                    existing,
                    op.Content,
                    TextDiff.CreateUnified(op.RelativePath, existing, op.Content),
                    null));
                continue;
            }

            diffs.Add(new TaskFileDiff(
                op.RelativePath,
                TaskFileChangeKind.Add,
                string.Empty,
                op.Content,
                TextDiff.CreateUnified(op.RelativePath, string.Empty, op.Content),
                null));
        }

        return TaskDiffPreviewResult.Ok(diffs, operations);
    }
}

public static class TextDiff
{
    public static string CreateUnified(string path, string before, string after)
    {
        var beforeLines = NormalizeLines(before);
        var afterLines = NormalizeLines(after);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"--- a/{path}");
        sb.AppendLine($"+++ b/{path}");

        if (beforeLines.Length == 0)
        {
            sb.AppendLine($"@@ -0,0 +1,{afterLines.Length} @@");
            foreach (var line in afterLines)
                sb.AppendLine("+" + line);
            return sb.ToString().TrimEnd();
        }

        var lcs = BuildLcsTable(beforeLines, afterLines);
        var diffLines = BacktrackDiff(beforeLines, afterLines, lcs);

        if (diffLines.Count == 0)
            return "(no changes)";

        sb.AppendLine("@@");
        foreach (var (prefix, line) in diffLines)
            sb.AppendLine(prefix + line);

        return sb.ToString().TrimEnd();
    }

    private static string[] NormalizeLines(string text)
    {
        if (string.IsNullOrEmpty(text))
            return [];

        return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }

    private static int[,] BuildLcsTable(string[] before, string[] after)
    {
        var m = before.Length;
        var n = after.Length;
        var dp = new int[m + 1, n + 1];

        for (var i = 1; i <= m; i++)
        {
            for (var j = 1; j <= n; j++)
            {
                dp[i, j] = before[i - 1] == after[j - 1]
                    ? dp[i - 1, j - 1] + 1
                    : Math.Max(dp[i - 1, j], dp[i, j - 1]);
            }
        }

        return dp;
    }

    private static List<(char Prefix, string Line)> BacktrackDiff(string[] before, string[] after, int[,] dp)
    {
        var result = new List<(char, string)>();
        var i = before.Length;
        var j = after.Length;

        while (i > 0 || j > 0)
        {
            if (i > 0 && j > 0 && before[i - 1] == after[j - 1])
            {
                result.Add((' ', before[i - 1]));
                i--;
                j--;
            }
            else if (j > 0 && (i == 0 || dp[i, j - 1] >= dp[i - 1, j]))
            {
                result.Add(('+', after[j - 1]));
                j--;
            }
            else
            {
                result.Add(('-', before[i - 1]));
                i--;
            }
        }

        result.Reverse();
        return result;
    }
}

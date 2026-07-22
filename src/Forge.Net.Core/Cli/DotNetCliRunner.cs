namespace Forge.Net.Core.Cli;

using System.Diagnostics;
using System.Text;

public sealed record DotNetCommandResult(int ExitCode, string Output)
{
    public bool Succeeded => ExitCode == 0;
}

public static class DotNetCliRunner
{
    public static async Task<DotNetCommandResult> RestoreAsync(
        string solutionOrProjectPath,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default) =>
        await RunAsync("restore", $"\"{solutionOrProjectPath}\"", onOutput, cancellationToken);

    public static async Task<DotNetCommandResult> BuildAsync(
        string solutionOrProjectPath,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default) =>
        await RunAsync("build", $"\"{solutionOrProjectPath}\" --no-restore", onOutput, cancellationToken);

    public static async Task<DotNetCommandResult> RestoreAndBuildAsync(
        string solutionPath,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default)
    {
        var restore = await RestoreAsync(solutionPath, onOutput, cancellationToken);
        if (!restore.Succeeded)
            return restore;

        var build = await BuildAsync(solutionPath, onOutput, cancellationToken);
        return new DotNetCommandResult(
            build.ExitCode,
            restore.Output + Environment.NewLine + build.Output);
    }

    private static async Task<DotNetCommandResult> RunAsync(
        string command,
        string arguments,
        Action<string>? onOutput,
        CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"{command} {arguments}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var output = new StringBuilder();
        using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };

        void Append(string? line)
        {
            if (line is null) return;
            output.AppendLine(line);
            onOutput?.Invoke(line);
        }

        process.OutputDataReceived += (_, e) => Append(e.Data);
        process.ErrorDataReceived += (_, e) => Append(e.Data);

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(cancellationToken);
        return new DotNetCommandResult(process.ExitCode, output.ToString());
    }
}

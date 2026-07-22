namespace Forge.Net.Core.Validation;

using System.Text.RegularExpressions;
using Forge.Net.Core.Models;

public sealed record ValidationResult(bool IsValid, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings)
{
    public static ValidationResult Success(params string[] warnings) => new(true, [], warnings);
    public static ValidationResult Failure(params string[] errors) => new(false, errors, []);
}

public static class ScaffoldValidator
{
    // Namespace-style name: Contoso.Catalog, MyApp, Acme.Orders.Api
    private static readonly Regex ProjectNameRegex = new(
        @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$",
        RegexOptions.Compiled);

    public static ValidationResult Validate(ScaffoldOptions options)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ProjectName))
            errors.Add("Project name is required.");
        else if (!ProjectNameRegex.IsMatch(options.ProjectName))
            errors.Add("Project name must be a .NET namespace-style name (e.g. Contoso.Catalog or MyApp). Use letters, digits, underscores; dots separate segments; no spaces.");
        else if (options.ProjectName.Contains("..", StringComparison.Ordinal))
            errors.Add("Project name cannot contain consecutive dots.");

        if (string.IsNullOrWhiteSpace(options.OutputFolder))
            errors.Add("Output folder is required.");
        else if (!Directory.Exists(options.OutputFolder))
            errors.Add($"Output folder does not exist: {options.OutputFolder}");

        var solutionRoot = options.SolutionRoot;
        if (Directory.Exists(solutionRoot) && Directory.EnumerateFileSystemEntries(solutionRoot).Any())
            errors.Add($"Destination is not empty: {solutionRoot}");

        if (!IsDotNetAvailable())
            warnings.Add("dotnet SDK was not found on PATH. Project files will still be generated.");

        return errors.Count > 0
            ? new ValidationResult(false, errors, warnings)
            : ValidationResult.Success(warnings.ToArray());
    }

    private static bool IsDotNetAvailable()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "--version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = System.Diagnostics.Process.Start(psi);
            if (process is null) return false;
            process.WaitForExit(3000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}

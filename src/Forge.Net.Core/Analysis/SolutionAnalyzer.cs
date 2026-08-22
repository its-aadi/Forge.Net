namespace Forge.Net.Core.Analysis;

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Forge.Net.Core.Models;

public sealed record AnalysisResult(bool Success, ForgeProjectContext? Context, IReadOnlyList<string> Errors)
{
    public static AnalysisResult Ok(ForgeProjectContext context) => new(true, context, []);
    public static AnalysisResult Fail(params string[] errors) => new(false, null, errors);
}

public static class SolutionAnalyzer
{
    private static readonly Regex PackageRefRegex = new(
        @"<PackageReference\s+Include\s*=\s*""([^""]+)""",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TargetFrameworkRegex = new(
        @"<TargetFramework>([^<]+)</TargetFramework>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static AnalysisResult Analyze(string path)
    {
        var solutionPath = ResolveSolutionPath(path);
        if (solutionPath is null)
            return AnalysisResult.Fail("Could not find a .sln file at the given path.");

        var solutionRoot = Path.GetDirectoryName(solutionPath)!;
        var projectName = Path.GetFileNameWithoutExtension(solutionPath);

        var srcDir = Path.Combine(solutionRoot, "src");
        if (!Directory.Exists(srcDir))
            return AnalysisResult.Fail($"Forge layout not found: missing 'src' folder under {solutionRoot}.");

        var domainDir = Path.Combine(srcDir, $"{projectName}.Domain");
        var appDir = Path.Combine(srcDir, $"{projectName}.Application");
        var infraDir = Path.Combine(srcDir, $"{projectName}.Infrastructure");
        var apiDir = Path.Combine(srcDir, $"{projectName}.Api");
        var webDir = Path.Combine(srcDir, $"{projectName}.Web");

        if (!Directory.Exists(domainDir) || !Directory.Exists(appDir) || !Directory.Exists(infraDir))
            return AnalysisResult.Fail(
                $"Forge layout not found: expected src/{projectName}.Domain, .Application, and .Infrastructure.");

        ProjectType projectType;
        string hostDir;
        if (Directory.Exists(apiDir))
        {
            projectType = ProjectType.WebApi;
            hostDir = apiDir;
        }
        else if (Directory.Exists(webDir))
        {
            projectType = ProjectType.Mvc;
            hostDir = webDir;
        }
        else
            return AnalysisResult.Fail($"Forge layout not found: expected src/{projectName}.Api or .Web host project.");

        var hostCsproj = Directory.GetFiles(hostDir, "*.csproj").FirstOrDefault();
        if (hostCsproj is null)
            return AnalysisResult.Fail($"Host project .csproj not found in {hostDir}.");

        var tfmMoniker = ReadTargetFramework(hostCsproj);
        if (tfmMoniker is null)
            return AnalysisResult.Fail($"Could not read TargetFramework from {hostCsproj}.");

        TargetFrameworkInfo framework;
        try
        {
            framework = TargetFrameworks.GetByMoniker(tfmMoniker);
        }
        catch
        {
            return AnalysisResult.Fail($"Unsupported target framework '{tfmMoniker}'.");
        }

        var enabledFeatures = DetectFeatures(solutionRoot, projectName, hostCsproj, appDir, infraDir);

        return AnalysisResult.Ok(new ForgeProjectContext
        {
            ProjectName = projectName,
            SolutionRoot = solutionRoot,
            SolutionPath = solutionPath,
            ProjectType = projectType,
            TargetFramework = framework.Id,
            Framework = framework,
            EnabledFeatures = enabledFeatures
        });
    }

    public static string? ResolveSolutionPath(string path)
    {
        if (File.Exists(path) && path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
            return Path.GetFullPath(path);

        if (Directory.Exists(path))
        {
            var slnFiles = Directory.GetFiles(path, "*.sln");
            if (slnFiles.Length == 1)
                return slnFiles[0];
            if (slnFiles.Length > 1)
                return slnFiles.OrderBy(f => f, StringComparer.OrdinalIgnoreCase).First();
        }

        return null;
    }

    private static string? ReadTargetFramework(string csprojPath)
    {
        try
        {
            var content = File.ReadAllText(csprojPath);
            var match = TargetFrameworkRegex.Match(content);
            return match.Success ? match.Groups[1].Value.Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    private static List<string> DetectFeatures(
        string solutionRoot,
        string projectName,
        string hostCsproj,
        string appDir,
        string infraDir)
    {
        var features = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var csprojFiles = Directory.GetFiles(Path.Combine(solutionRoot, "src"), "*.csproj", SearchOption.AllDirectories);

        foreach (var csproj in csprojFiles)
        {
            var packages = ReadPackageReferences(csproj);
            MapPackagesToFeatures(packages, features);
        }

        if (File.Exists(Path.Combine(infraDir, "Persistence", "AppDbContext.cs")))
            features.Add(FeatureIds.EfCore);

        if (Directory.Exists(Path.Combine(appDir, "Features")) &&
            Directory.EnumerateFiles(appDir, "*.cs", SearchOption.AllDirectories)
                .Any(f => File.ReadAllText(f).Contains("MediatR", StringComparison.Ordinal)))
            features.Add(FeatureIds.MediatR);

        if (Directory.Exists(Path.Combine(appDir, "Validators")))
            features.Add(FeatureIds.FluentValidation);

        if (File.Exists(Path.Combine(hostCsproj, "..", "Configuration", "JwtSettings.cs")))
            features.Add(FeatureIds.Jwt);

        return features.OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IEnumerable<string> ReadPackageReferences(string csprojPath)
    {
        try
        {
            var content = File.ReadAllText(csprojPath);
            return PackageRefRegex.Matches(content).Select(m => m.Groups[1].Value);
        }
        catch
        {
            return [];
        }
    }

    private static void MapPackagesToFeatures(IEnumerable<string> packages, HashSet<string> features)
    {
        foreach (var pkg in packages)
        {
            if (pkg.Equals("MediatR", StringComparison.OrdinalIgnoreCase))
                features.Add(FeatureIds.MediatR);
            else if (pkg.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase))
                features.Add(FeatureIds.EfCore);
            else if (pkg.StartsWith("FluentValidation", StringComparison.OrdinalIgnoreCase))
                features.Add(FeatureIds.FluentValidation);
            else if (pkg.Equals("Serilog.AspNetCore", StringComparison.OrdinalIgnoreCase))
                features.Add(FeatureIds.Serilog);
            else if (pkg.Equals("Microsoft.AspNetCore.Authentication.JwtBearer", StringComparison.OrdinalIgnoreCase))
                features.Add(FeatureIds.Jwt);
            else if (pkg.Equals("Asp.Versioning.Mvc", StringComparison.OrdinalIgnoreCase) ||
                     pkg.Equals("Microsoft.AspNetCore.Mvc.Versioning", StringComparison.OrdinalIgnoreCase))
                features.Add(FeatureIds.ApiVersioning);
            else if (pkg.Equals("Microsoft.AspNetCore.RateLimiting", StringComparison.OrdinalIgnoreCase))
                features.Add(FeatureIds.RateLimiting);
        }
    }
}

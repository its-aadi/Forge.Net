using System.CommandLine;
using Forge.Net.Core.Cli;
using Forge.Net.Core.Models;
using Forge.Net.Core.Presets;
using Forge.Net.Templates;

var nameOption = new Option<string>("--name")
{
    Description = "Project name (.NET namespace style, e.g. Contoso.Catalog or MyApp).",
    Required = true
};
var pathOption = new Option<string>("--path")
{
    Description = "Output folder (parent directory).",
    Required = true
};
var typeOption = new Option<string>("--type")
{
    Description = "Project type: WebApi or Mvc.",
    DefaultValueFactory = _ => "WebApi"
};
var tfmOption = new Option<string>("--tfm")
{
    Description = "Target framework moniker (e.g. net8.0, net10.0).",
    DefaultValueFactory = _ => "net8.0"
};
var presetOption = new Option<string?>("--preset")
{
    Description = "Preset: Minimal, ApiProduction, InternalService."
};
var featuresOption = new Option<string?>("--features")
{
    Description = "Comma-separated feature ids (overrides preset when set without preset merge)."
};
var buildOption = new Option<bool>("--build")
{
    Description = "Run dotnet restore and build after generate.",
    DefaultValueFactory = _ => false
};

var root = new RootCommand("Forge.NET CLI");
root.Options.Add(nameOption);
root.Options.Add(pathOption);
root.Options.Add(typeOption);
root.Options.Add(tfmOption);
root.Options.Add(presetOption);
root.Options.Add(featuresOption);
root.Options.Add(buildOption);

root.SetAction(async (parseResult, cancellationToken) =>
{
    var name = parseResult.GetValue(nameOption)!;
    var path = parseResult.GetValue(pathOption)!;
    var typeText = parseResult.GetValue(typeOption)!;
    var tfm = parseResult.GetValue(tfmOption)!;
    var presetName = parseResult.GetValue(presetOption);
    var featuresText = parseResult.GetValue(featuresOption);
    var build = parseResult.GetValue(buildOption);

    if (!Enum.TryParse<ProjectType>(typeText, ignoreCase: true, out var projectType))
    {
        Console.Error.WriteLine($"Unknown --type '{typeText}'. Use WebApi or Mvc.");
        return 1;
    }

    TargetFrameworkInfo framework;
    try
    {
        framework = TargetFrameworks.GetByMoniker(tfm);
    }
    catch
    {
        Console.Error.WriteLine($"Unknown --tfm '{tfm}'. Supported: {string.Join(", ", TargetFrameworks.All.Select(t => t.Moniker))}");
        return 1;
    }

    var featureIds = new List<string>();
    var preset = PresetCatalog.TryParse(presetName);
    if (preset is not null)
    {
        if (!preset.SupportedProjectTypes.Contains(projectType))
        {
            Console.Error.WriteLine($"Preset '{preset.Name}' is not valid for {projectType}.");
            return 1;
        }

        featureIds.AddRange(PresetCatalog.ResolveFeatureIds(preset, projectType, framework.Id));
    }

    if (!string.IsNullOrWhiteSpace(featuresText))
    {
        var extra = featuresText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (preset is null)
            featureIds = extra.ToList();
        else
            featureIds = featureIds.Union(extra, StringComparer.OrdinalIgnoreCase).ToList();
    }

    var options = new ScaffoldOptions
    {
        ProjectName = name,
        OutputFolder = path,
        ProjectType = projectType,
        TargetFramework = framework.Id,
        SelectedFeatures = featureIds
    };

    Console.WriteLine($"Generating {name} ({framework.DisplayName}, {projectType})...");
    var result = ScaffoldingServices.CreateGenerator().Generate(options);

    foreach (var warning in result.Warnings)
        Console.WriteLine($"Warning: {warning}");

    if (!result.Success)
    {
        foreach (var error in result.Errors)
            Console.Error.WriteLine($"Error: {error}");
        return 1;
    }

    Console.WriteLine(result.SolutionRoot);

    if (build)
    {
        var sln = Path.Combine(result.SolutionRoot!, $"{name}.sln");
        Console.WriteLine("Restoring...");
        var restore = await DotNetCliRunner.RestoreAsync(sln, Console.WriteLine, cancellationToken);
        if (!restore.Succeeded)
            return restore.ExitCode;

        Console.WriteLine("Building...");
        var buildResult = await DotNetCliRunner.BuildAsync(sln, Console.WriteLine, cancellationToken);
        if (!buildResult.Succeeded)
            return buildResult.ExitCode;
    }

    return 0;
});

return await root.Parse(args).InvokeAsync();

using System.CommandLine;
using Forge.Net.Core.Analysis;
using Forge.Net.Core.Cli;
using Forge.Net.Core.Models;
using Forge.Net.Core.Presets;
using Forge.Net.Core.Tasks;
using Forge.Net.Templates;

static async Task<int> RunScaffoldAsync(
    string name,
    string path,
    string typeText,
    string tfm,
    string? presetName,
    string? featuresText,
    bool build,
    CancellationToken cancellationToken)
{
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
}

static TaskOptions BuildTaskOptions(
    string taskId,
    string name,
    string? props,
    string? kind,
    string? controller,
    string? entity,
    bool noEf,
    bool noValidators)
{
    var properties = PropertyParser.Parse(props ?? string.Empty);
    return taskId switch
    {
        TaskIds.Entity => new EntityTaskOptions
        {
            EntityName = name,
            Properties = properties,
            IncludeEfPersistence = !noEf
        },
        TaskIds.DtoValidator => new DtoValidatorTaskOptions
        {
            DtoName = name,
            Properties = properties
        },
        TaskIds.MediatRFeature => new MediatRFeatureTaskOptions
        {
            FeatureName = name,
            Kind = string.Equals(kind, "Query", StringComparison.OrdinalIgnoreCase)
                ? MediatRFeatureKind.Query
                : MediatRFeatureKind.Command,
            EntityName = name
        },
        TaskIds.Controller => new ControllerTaskOptions
        {
            EntityName = entity ?? name,
            ControllerName = controller ?? name
        },
        TaskIds.Crud => new CrudTaskOptions
        {
            EntityName = name,
            Properties = properties,
            IncludeEfPersistence = !noEf,
            IncludeValidators = !noValidators
        },
        TaskIds.Repository => new RepositoryTaskOptions
        {
            EntityName = name
        },
        TaskIds.EfConfiguration => new EfConfigurationTaskOptions
        {
            EntityName = name,
            Properties = properties
        },
        TaskIds.AddFeature => new AddFeatureTaskOptions
        {
            FeatureId = name
        },
        _ => throw new InvalidOperationException($"Unknown task '{taskId}'.")
    };
}

static int RunTask(string taskId, string solution, TaskOptions options)
{
    var analysis = SolutionAnalyzer.Analyze(solution);
    if (!analysis.Success || analysis.Context is null)
    {
        foreach (var error in analysis.Errors)
            Console.Error.WriteLine(error);
        return 1;
    }

    var generator = TaskServices.CreateTaskGenerator();
    var result = generator.Execute(analysis.Context, taskId, options);
    foreach (var warning in result.Warnings)
        Console.WriteLine($"Warning: {warning}");

    if (!result.Success)
    {
        foreach (var error in result.Errors)
            Console.Error.WriteLine(error);
        return 1;
    }

    foreach (var file in result.WrittenFiles)
        Console.WriteLine($"Created: {file}");
    foreach (var file in result.PatchedFiles)
        Console.WriteLine($"Patched: {file}");

    return 0;
}

var nameOption = new Option<string>("--name") { Description = "Project or entity/DTO name.", Required = true };
var pathOption = new Option<string>("--path") { Description = "Output folder (parent directory).", Required = true };
var typeOption = new Option<string>("--type") { Description = "Project type: WebApi or Mvc.", DefaultValueFactory = _ => "WebApi" };
var tfmOption = new Option<string>("--tfm") { Description = "Target framework moniker.", DefaultValueFactory = _ => "net8.0" };
var presetOption = new Option<string?>("--preset") { Description = "Preset: Minimal, ApiProduction, InternalService." };
var featuresOption = new Option<string?>("--features") { Description = "Comma-separated feature ids." };
var buildOption = new Option<bool>("--build") { Description = "Run dotnet restore and build after generate.", DefaultValueFactory = _ => false };

var scaffoldCommand = new Command("scaffold", "Scaffold a new Clean Architecture solution.");
scaffoldCommand.Options.Add(nameOption);
scaffoldCommand.Options.Add(pathOption);
scaffoldCommand.Options.Add(typeOption);
scaffoldCommand.Options.Add(tfmOption);
scaffoldCommand.Options.Add(presetOption);
scaffoldCommand.Options.Add(featuresOption);
scaffoldCommand.Options.Add(buildOption);
scaffoldCommand.SetAction(async (parseResult, cancellationToken) =>
    await RunScaffoldAsync(
        parseResult.GetValue(nameOption)!,
        parseResult.GetValue(pathOption)!,
        parseResult.GetValue(typeOption)!,
        parseResult.GetValue(tfmOption)!,
        parseResult.GetValue(presetOption),
        parseResult.GetValue(featuresOption),
        parseResult.GetValue(buildOption),
        cancellationToken));

var solutionOption = new Option<string>("--solution") { Description = "Path to .sln file or folder.", Required = true };
var analyzeCommand = new Command("analyze", "Analyze a Forge-scaffolded solution.");
analyzeCommand.Options.Add(solutionOption);
analyzeCommand.SetAction((parseResult, _) =>
{
    var result = SolutionAnalyzer.Analyze(parseResult.GetValue(solutionOption)!);
    if (!result.Success || result.Context is null)
    {
        foreach (var error in result.Errors)
            Console.Error.WriteLine(error);
        return Task.FromResult(1);
    }

    var ctx = result.Context;
    Console.WriteLine($"Project: {ctx.ProjectName}");
    Console.WriteLine($"Type: {ctx.ProjectType}");
    Console.WriteLine($"TFM: {ctx.Framework.DisplayName} ({ctx.Framework.Moniker})");
    Console.WriteLine($"Root: {ctx.SolutionRoot}");
    Console.WriteLine($"Features: {(ctx.EnabledFeatures.Count == 0 ? "(none)" : string.Join(", ", ctx.EnabledFeatures))}");
    return Task.FromResult(0);
});

Command CreateTaskSubcommand(string taskId, string description)
{
    var cmd = new Command(taskId, description);
    var taskSolution = new Option<string>("--solution") { Description = "Path to .sln or folder.", Required = true };
    var taskName = new Option<string>("--name") { Description = "Entity/DTO/feature name.", Required = true };
    var taskProps = new Option<string?>("--props") { Description = "Properties as Name:Type,Name:Type" };
    var taskKind = new Option<string?>("--kind") { Description = "MediatR kind: Command or Query" };
    var taskController = new Option<string?>("--controller") { Description = "Controller name." };
    var taskEntity = new Option<string?>("--entity") { Description = "Entity name for controller task." };
    var taskNoEf = new Option<bool>("--no-ef") { Description = "Skip EF DbSet registration.", DefaultValueFactory = _ => false };
    var taskNoValidators = new Option<bool>("--no-validators") { Description = "Skip FluentValidation in CRUD.", DefaultValueFactory = _ => false };

    cmd.Options.Add(taskSolution);
    cmd.Options.Add(taskName);
    cmd.Options.Add(taskProps);
    cmd.Options.Add(taskKind);
    cmd.Options.Add(taskController);
    cmd.Options.Add(taskEntity);
    cmd.Options.Add(taskNoEf);
    cmd.Options.Add(taskNoValidators);

    cmd.SetAction((parseResult, _) =>
    {
        var options = BuildTaskOptions(
            taskId,
            parseResult.GetValue(taskName)!,
            parseResult.GetValue(taskProps),
            parseResult.GetValue(taskKind),
            parseResult.GetValue(taskController),
            parseResult.GetValue(taskEntity),
            parseResult.GetValue(taskNoEf),
            parseResult.GetValue(taskNoValidators));

        return Task.FromResult(RunTask(taskId, parseResult.GetValue(taskSolution)!, options));
    });

    return cmd;
}

var taskCommand = new Command("task", "Run repetitive code generation tasks.");
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.Entity, "Add a domain entity."));
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.DtoValidator, "Add DTO and validator."));
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.MediatRFeature, "Add MediatR command or query."));
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.Controller, "Add controller."));
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.Crud, "Add CRUD bundle."));
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.Repository, "Add EF repository."));
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.EfConfiguration, "Add EF entity configuration."));
taskCommand.Subcommands.Add(CreateTaskSubcommand(TaskIds.AddFeature, "Add integration feature pack."));

var root = new RootCommand("Forge.NET CLI");
root.Subcommands.Add(scaffoldCommand);
root.Subcommands.Add(analyzeCommand);
root.Subcommands.Add(taskCommand);

if (args.Length > 0 && !args[0].Equals("scaffold", StringComparison.OrdinalIgnoreCase) &&
    !args[0].Equals("analyze", StringComparison.OrdinalIgnoreCase) &&
    !args[0].Equals("task", StringComparison.OrdinalIgnoreCase))
{
    var legacyName = new Option<string>("--name") { Required = true };
    var legacyPath = new Option<string>("--path") { Required = true };
    var legacyType = new Option<string>("--type") { DefaultValueFactory = _ => "WebApi" };
    var legacyTfm = new Option<string>("--tfm") { DefaultValueFactory = _ => "net8.0" };
    var legacyPreset = new Option<string?>("--preset");
    var legacyFeatures = new Option<string?>("--features");
    var legacyBuild = new Option<bool>("--build") { DefaultValueFactory = _ => false };

    var legacyRoot = new RootCommand("Forge.NET CLI");
    legacyRoot.Options.Add(legacyName);
    legacyRoot.Options.Add(legacyPath);
    legacyRoot.Options.Add(legacyType);
    legacyRoot.Options.Add(legacyTfm);
    legacyRoot.Options.Add(legacyPreset);
    legacyRoot.Options.Add(legacyFeatures);
    legacyRoot.Options.Add(legacyBuild);
    legacyRoot.SetAction(async (parseResult, cancellationToken) =>
        await RunScaffoldAsync(
            parseResult.GetValue(legacyName)!,
            parseResult.GetValue(legacyPath)!,
            parseResult.GetValue(legacyType)!,
            parseResult.GetValue(legacyTfm)!,
            parseResult.GetValue(legacyPreset),
            parseResult.GetValue(legacyFeatures),
            parseResult.GetValue(legacyBuild),
            cancellationToken));

    return await legacyRoot.Parse(args).InvokeAsync();
}

return await root.Parse(args).InvokeAsync();

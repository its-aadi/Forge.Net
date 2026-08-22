namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Tasks;

public sealed class EntityTaskPack : RepetitiveTask<EntityTaskOptions>
{
    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.Entity,
        "Add Entity",
        "Domain entity with optional EF Core DbSet registration.",
        "Domain",
        []);

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, EntityTaskOptions options) =>
        TaskValidator.ValidateEntityTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, EntityTaskOptions options) =>
        TaskPreviewResult.Ok(EntityTaskTemplates.Generate(context, options));
}

public sealed class DtoValidatorTaskPack : RepetitiveTask<DtoValidatorTaskOptions>
{
    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.DtoValidator,
        "Add DTO + Validator",
        "Application DTO with FluentValidation validator.",
        "Application",
        [FeatureIds.FluentValidation]);

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, DtoValidatorTaskOptions options) =>
        TaskValidator.ValidateDtoTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, DtoValidatorTaskOptions options) =>
        TaskPreviewResult.Ok(DtoValidatorTaskTemplates.Generate(context, options));
}

public sealed class MediatRFeatureTaskPack : RepetitiveTask<MediatRFeatureTaskOptions>
{
    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.MediatRFeature,
        "Add MediatR Feature",
        "Single CQRS command or query with handler.",
        "Application",
        [FeatureIds.MediatR]);

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, MediatRFeatureTaskOptions options) =>
        TaskValidator.ValidateMediatRTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, MediatRFeatureTaskOptions options) =>
        TaskPreviewResult.Ok(MediatRFeatureTaskTemplates.Generate(context, options));
}

public sealed class ControllerTaskPack : RepetitiveTask<ControllerTaskOptions>
{
    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.Controller,
        "Add Controller",
        "Web API or MVC controller scaffold.",
        "Host",
        []);

    public override string? GetUnavailableReason(ForgeProjectContext context)
    {
        if (context.ProjectType == ProjectType.WebApi && !context.HasMediatR)
            return "Web API controllers require MediatR (not detected in this solution).";

        return null;
    }

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, ControllerTaskOptions options) =>
        TaskValidator.ValidateControllerTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, ControllerTaskOptions options) =>
        TaskPreviewResult.Ok(ControllerTaskTemplates.Generate(context, options));
}

public sealed class CrudTaskPack : RepetitiveTask<CrudTaskOptions>
{
    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.Crud,
        "Add CRUD Bundle",
        "Entity, MediatR features, DTOs, validators, and REST controller.",
        "Bundle",
        [FeatureIds.MediatR]);

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, CrudTaskOptions options) =>
        TaskValidator.ValidateCrudTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, CrudTaskOptions options) =>
        TaskPreviewResult.Ok(CrudTaskTemplates.Generate(context, options));
}

public sealed class RepositoryTaskPack : RepetitiveTask<RepositoryTaskOptions>
{
    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.Repository,
        "Add Repository",
        "Repository interface in Application and EF implementation in Infrastructure.",
        "Data",
        [FeatureIds.EfCore]);

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, RepositoryTaskOptions options) =>
        TaskValidator.ValidateRepositoryTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, RepositoryTaskOptions options) =>
        TaskPreviewResult.Ok(RepositoryTaskTemplates.Generate(context, options));
}

public sealed class EfConfigurationTaskPack : RepetitiveTask<EfConfigurationTaskOptions>
{
    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.EfConfiguration,
        "Add EF Configuration",
        "Fluent API entity configuration and OnModelCreating registration.",
        "Data",
        [FeatureIds.EfCore]);

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, EfConfigurationTaskOptions options) =>
        TaskValidator.ValidateEfConfigurationTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, EfConfigurationTaskOptions options) =>
        TaskPreviewResult.Ok(EfConfigurationTaskTemplates.Generate(context, options));
}

public sealed class AddFeatureTaskPack : RepetitiveTask<AddFeatureTaskOptions>
{
    private readonly FeatureRegistry _features;

    public AddFeatureTaskPack(FeatureRegistry features) => _features = features;

    public override RepetitiveTaskDescriptor Descriptor { get; } = new(
        TaskIds.AddFeature,
        "Add Feature to Project",
        "Add an integration pack (MediatR, JWT, Docker, etc.) to an existing solution.",
        "Setup",
        []);

    protected override TaskValidationResult ValidateTyped(ForgeProjectContext context, AddFeatureTaskOptions options) =>
        TaskValidator.ValidateAddFeatureTask(context, options);

    protected override TaskPreviewResult PreviewTyped(ForgeProjectContext context, AddFeatureTaskOptions options)
    {
        if (!_features.GetAvailable(context.ProjectType, context.TargetFramework)
                .Any(f => f.Id.Equals(options.FeatureId, StringComparison.OrdinalIgnoreCase)))
            return TaskPreviewResult.Fail($"Feature '{options.FeatureId}' is not available for this project.");

        var pack = _features.ResolveSelected(context.ToScaffoldOptions([options.FeatureId])).FirstOrDefault();
        if (pack is null)
            return TaskPreviewResult.Fail($"Could not resolve feature pack '{options.FeatureId}'.");

        return TaskPreviewResult.Ok(AddFeatureTaskTemplates.Generate(context, options, pack));
    }
}

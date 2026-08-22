namespace Forge.Net.Core.Tasks;

using System.Text.RegularExpressions;
using Forge.Net.Core.Analysis;
using Forge.Net.Core.Models;

public sealed record TaskValidationResult(bool IsValid, IReadOnlyList<string> Errors)
{
    public static TaskValidationResult Success() => new(true, []);
    public static TaskValidationResult Failure(params string[] errors) => new(false, errors);
}

public static class TaskValidator
{
    private static readonly Regex IdentifierRegex = new(
        @"^[A-Za-z_][A-Za-z0-9_]*$",
        RegexOptions.Compiled);

    private static readonly HashSet<string> ReservedWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "class", "namespace", "void", "int", "string", "bool", "return", "public", "private",
        "protected", "internal", "static", "async", "await", "new", "null", "true", "false"
    };

    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "string", "int", "long", "decimal", "double", "float", "bool", "DateTime", "DateOnly",
        "TimeOnly", "Guid", "byte", "short"
    };

    public static TaskValidationResult ValidateIdentifier(string name, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(name))
            return TaskValidationResult.Failure($"{fieldLabel} is required.");

        if (!IdentifierRegex.IsMatch(name))
            return TaskValidationResult.Failure($"{fieldLabel} must be a valid C# identifier.");

        if (ReservedWords.Contains(name))
            return TaskValidationResult.Failure($"{fieldLabel} '{name}' is a reserved word.");

        return TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateProperties(IReadOnlyList<PropertyDefinition> properties)
    {
        var errors = new List<string>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (properties.Count == 0)
            errors.Add("At least one property is required.");

        foreach (var prop in properties)
        {
            var nameResult = ValidateIdentifier(prop.Name, "Property name");
            if (!nameResult.IsValid)
                errors.AddRange(nameResult.Errors);

            if (!names.Add(prop.Name))
                errors.Add($"Duplicate property name '{prop.Name}'.");

            if (!AllowedTypes.Contains(prop.Type))
                errors.Add($"Property type '{prop.Type}' is not supported.");
        }

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateEntityTask(ForgeProjectContext context, EntityTaskOptions options)
    {
        var errors = new List<string>();
        var entityResult = ValidateIdentifier(options.EntityName, "Entity name");
        if (!entityResult.IsValid)
            errors.AddRange(entityResult.Errors);

        var propsResult = ValidateProperties(options.Properties);
        if (!propsResult.IsValid)
            errors.AddRange(propsResult.Errors);

        if (options.IncludeEfPersistence && !context.HasEfCore)
            errors.Add("EF Core is not detected in this solution. Disable EF persistence or add EF Core to the project.");

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateDtoTask(ForgeProjectContext context, DtoValidatorTaskOptions options)
    {
        var errors = new List<string>();
        var dtoResult = ValidateIdentifier(options.DtoName, "DTO name");
        if (!dtoResult.IsValid)
            errors.AddRange(dtoResult.Errors);

        var propsResult = ValidateProperties(options.Properties);
        if (!propsResult.IsValid)
            errors.AddRange(propsResult.Errors);

        if (!context.HasFluentValidation)
            errors.Add("FluentValidation is not detected in this solution.");

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateMediatRTask(ForgeProjectContext context, MediatRFeatureTaskOptions options)
    {
        var errors = new List<string>();
        var nameResult = ValidateIdentifier(options.FeatureName, "Feature name");
        if (!nameResult.IsValid)
            errors.AddRange(nameResult.Errors);

        if (!context.HasMediatR)
            errors.Add("MediatR is not detected in this solution.");

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateControllerTask(ForgeProjectContext context, ControllerTaskOptions options)
    {
        var errors = new List<string>();
        var controllerResult = ValidateIdentifier(options.ControllerName, "Controller name");
        if (!controllerResult.IsValid)
            errors.AddRange(controllerResult.Errors);

        var entityResult = ValidateIdentifier(options.EntityName, "Entity name");
        if (!entityResult.IsValid)
            errors.AddRange(entityResult.Errors);

        if (context.ProjectType == ProjectType.WebApi && !context.HasMediatR)
            errors.Add("MediatR is required for Web API controllers in Forge.NET tasks.");

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateCrudTask(ForgeProjectContext context, CrudTaskOptions options)
    {
        var errors = new List<string>();
        var entityResult = ValidateIdentifier(options.EntityName, "Entity name");
        if (!entityResult.IsValid)
            errors.AddRange(entityResult.Errors);

        var propsResult = ValidateProperties(options.Properties);
        if (!propsResult.IsValid)
            errors.AddRange(propsResult.Errors);

        if (!context.HasMediatR)
            errors.Add("MediatR is required for CRUD bundle generation.");

        if (options.IncludeEfPersistence && !context.HasEfCore)
            errors.Add("EF Core is not detected. Disable EF persistence or add EF Core to the project.");

        if (options.IncludeValidators && !context.HasFluentValidation)
            errors.Add("FluentValidation is not detected. Disable validators or add FluentValidation to the project.");

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateRepositoryTask(ForgeProjectContext context, RepositoryTaskOptions options)
    {
        var errors = new List<string>();
        var entityResult = ValidateIdentifier(options.EntityName, "Entity name");
        if (!entityResult.IsValid)
            errors.AddRange(entityResult.Errors);
        if (!context.HasEfCore)
            errors.Add("EF Core is required for repository generation.");

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateEfConfigurationTask(ForgeProjectContext context, EfConfigurationTaskOptions options)
    {
        var errors = new List<string>();
        var entityResult = ValidateIdentifier(options.EntityName, "Entity name");
        if (!entityResult.IsValid)
            errors.AddRange(entityResult.Errors);
        var propsResult = ValidateProperties(options.Properties);
        if (!propsResult.IsValid)
            errors.AddRange(propsResult.Errors);
        if (!context.HasEfCore)
            errors.Add("EF Core is required for EF configuration generation.");

        return errors.Count > 0
            ? TaskValidationResult.Failure(errors.ToArray())
            : TaskValidationResult.Success();
    }

    public static TaskValidationResult ValidateAddFeatureTask(ForgeProjectContext context, AddFeatureTaskOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.FeatureId))
            return TaskValidationResult.Failure("Feature id is required.");

        if (context.HasFeature(options.FeatureId))
            return TaskValidationResult.Failure($"Feature '{options.FeatureId}' is already present in this solution.");

        return TaskValidationResult.Success();
    }
}

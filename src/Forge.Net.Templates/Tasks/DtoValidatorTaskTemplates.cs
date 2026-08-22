namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Tasks;

public static class DtoValidatorTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(ForgeProjectContext context, DtoValidatorTaskOptions options)
    {
        var dto = options.DtoName;
        var dtoName = dto.EndsWith("Dto", StringComparison.Ordinal) ? dto : dto + "Dto";
        var props = TaskTemplateHelpers.RenderProperties(options.Properties);
        var rules = TaskTemplateHelpers.RenderValidationRules(options.Properties);

        return
        [
            new TaskFileOperation(
                $"src/{context.ProjectName}.Application/Dtos/{dtoName}.cs",
                $$"""
                namespace {{context.ProjectName}}.Application.Dtos;

                public sealed class {{dtoName}}
                {
                {{props}}
                }
                """,
                IsPatch: false),
            new TaskFileOperation(
                $"src/{context.ProjectName}.Application/Validators/{dtoName}Validator.cs",
                $$"""
                using FluentValidation;
                using {{context.ProjectName}}.Application.Dtos;

                namespace {{context.ProjectName}}.Application.Validators;

                public sealed class {{dtoName}}Validator : AbstractValidator<{{dtoName}}>
                {
                    public {{dtoName}}Validator()
                    {
                {{rules}}
                    }
                }
                """,
                IsPatch: false)
        ];
    }
}

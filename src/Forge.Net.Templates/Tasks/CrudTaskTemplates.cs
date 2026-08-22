namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Tasks;

public static class CrudTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(ForgeProjectContext context, CrudTaskOptions options)
    {
        var ops = new List<TaskFileOperation>();
        var entity = options.EntityName;
        var plural = TaskTemplateHelpers.Pluralize(entity);
        var useEf = options.IncludeEfPersistence && context.HasEfCore;

        ops.AddRange(EntityTaskTemplates.Generate(context, new EntityTaskOptions
        {
            EntityName = entity,
            Properties = options.Properties,
            IncludeEfPersistence = options.IncludeEfPersistence
        }));

        if (useEf)
            ops.AddRange(CrudWiringTemplates.GenerateApplicationDbContextInterface(context));

        var createDto = $"Create{entity}Dto";
        var updateDto = $"Update{entity}Dto";
        var createProps = options.Properties.Where(p => !p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase)).ToList();
        if (createProps.Count == 0)
            createProps = [new PropertyDefinition { Name = "Name", Type = "string", IsRequired = true }];

        if (options.IncludeValidators && context.HasFluentValidation)
        {
            ops.AddRange(DtoValidatorTaskTemplates.Generate(context, new DtoValidatorTaskOptions
            {
                DtoName = createDto,
                Properties = createProps
            }));
            ops.AddRange(DtoValidatorTaskTemplates.Generate(context, new DtoValidatorTaskOptions
            {
                DtoName = updateDto,
                Properties = createProps
            }));
        }
        else
        {
            ops.Add(new TaskFileOperation(
                $"src/{context.ProjectName}.Application/Dtos/{createDto}.cs",
                RenderDto(context, createDto, createProps),
                IsPatch: false));
            ops.Add(new TaskFileOperation(
                $"src/{context.ProjectName}.Application/Dtos/{updateDto}.cs",
                RenderDto(context, updateDto, createProps),
                IsPatch: false));
        }

        ops.Add(GenerateQueryHandler(context, entity, $"Get{entity}ByIdQuery", "int Id", $"{entity}?",
            CrudWiringTemplates.RenderGetByIdHandler(context, entity, useEf), useEf));
        ops.Add(GenerateQueryHandler(context, entity, $"Get{plural}Query", "", $"IReadOnlyList<{entity}>",
            CrudWiringTemplates.RenderListHandler(context, entity, useEf), useEf));
        ops.Add(GenerateCommandHandler(context, entity, $"Create{entity}Command", $"({createDto} Dto)",
            CrudWiringTemplates.RenderCreateHandler(context, entity, createProps, useEf), useEf));
        ops.Add(GenerateCommandHandler(context, entity, $"Update{entity}Command", $"(int Id, {updateDto} Dto)",
            CrudWiringTemplates.RenderUpdateHandler(context, entity, createProps, useEf), useEf));
        ops.Add(GenerateCommandHandler(context, entity, $"Delete{entity}Command", "(int Id)",
            CrudWiringTemplates.RenderDeleteHandler(context, entity, useEf), useEf));

        if (context.ProjectType == Core.Models.ProjectType.WebApi)
            ops.AddRange(CrudWiringTemplates.GenerateCrudApiController(context, entity, plural));
        else
            ops.AddRange(ControllerTaskTemplates.GenerateMvcCrud(context, entity, plural));

        return ops;
    }

    private static string RenderDto(ForgeProjectContext context, string dtoName, IReadOnlyList<PropertyDefinition> properties) =>
        $$"""
        namespace {{context.ProjectName}}.Application.Dtos;

        public sealed class {{dtoName}}
        {
        {{TaskTemplateHelpers.RenderProperties(properties)}}
        }
        """;

    private static TaskFileOperation GenerateQueryHandler(
        ForgeProjectContext context,
        string entity,
        string requestName,
        string paramDecl,
        string returnType,
        string handleBody,
        bool useEf)
    {
        var hasParam = !string.IsNullOrEmpty(paramDecl);
        var recordParams = hasParam ? $"({paramDecl})" : "";
        var ctor = useEf
            ? $$"""

                  private readonly {{context.ProjectName}}.Application.Common.Interfaces.IApplicationDbContext _context;

                  public {{requestName}}Handler({{context.ProjectName}}.Application.Common.Interfaces.IApplicationDbContext context) =>
                      _context = context;
                """
            : string.Empty;

        var usings = useEf
            ? "using MediatR;\nusing Microsoft.EntityFrameworkCore;\n"
            : "using MediatR;\n";

        return new TaskFileOperation(
            $"src/{context.ProjectName}.Application/Features/{entity}/{requestName}.cs",
            $$"""
            {{usings}}using {{context.ProjectName}}.Domain.Entities;

            namespace {{context.ProjectName}}.Application.Features.{{entity}};

            public sealed record {{requestName}}{{recordParams}} : IRequest<{{returnType}}>;

            public sealed class {{requestName}}Handler : IRequestHandler<{{requestName}}, {{returnType}}>
            {{{ctor}}

                {{handleBody}}
            }
            """,
            IsPatch: false);
    }

    private static TaskFileOperation GenerateCommandHandler(
        ForgeProjectContext context,
        string entity,
        string requestName,
        string recordParams,
        string handleBody,
        bool useEf)
    {
        var ctor = useEf
            ? $$"""

                  private readonly {{context.ProjectName}}.Application.Common.Interfaces.IApplicationDbContext _context;

                  public {{requestName}}Handler({{context.ProjectName}}.Application.Common.Interfaces.IApplicationDbContext context) =>
                      _context = context;
                """
            : string.Empty;

        var usings = useEf
            ? "using MediatR;\nusing Microsoft.EntityFrameworkCore;\n"
            : "using MediatR;\n";

        return new TaskFileOperation(
            $"src/{context.ProjectName}.Application/Features/{entity}/{requestName}.cs",
            $$"""
            {{usings}}using {{context.ProjectName}}.Application.Dtos;

            namespace {{context.ProjectName}}.Application.Features.{{entity}};

            public sealed record {{requestName}}{{recordParams}} : IRequest<Unit>;

            public sealed class {{requestName}}Handler : IRequestHandler<{{requestName}}, Unit>
            {{{ctor}}

                {{handleBody}}
            }
            """,
            IsPatch: false);
    }
}

namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Tasks;

internal static class CrudWiringTemplates
{
    public static IEnumerable<TaskFileOperation> GenerateApplicationDbContextInterface(ForgeProjectContext context)
    {
        yield return new TaskFileOperation(
            $"src/{context.ProjectName}.Application/Common/Interfaces/IApplicationDbContext.cs",
            $$"""
            using Microsoft.EntityFrameworkCore;

            namespace {{context.ProjectName}}.Application.Common.Interfaces;

            public interface IApplicationDbContext
            {
                DbSet<TEntity> Set<TEntity>() where TEntity : class;
                Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
            }
            """,
            IsPatch: false);

        yield return new TaskFileOperation(
            $"src/{context.ProjectName}.Application/{context.ProjectName}.Application.csproj",
            """
            <PackageReference Include="Microsoft.EntityFrameworkCore" Version="8.0.0" />
            """,
            IsPatch: true);

        yield return new TaskFileOperation(
            $"src/{context.ProjectName}.Infrastructure/Persistence/AppDbContext.cs",
            "// FORGE:IMPLEMENTS",
            IsPatch: true);

        yield return new TaskFileOperation(
            $"src/{context.ProjectName}.Infrastructure/DependencyInjection.cs",
            $$"""
            // FORGE:INJECT
                services.AddScoped<{{context.ProjectName}}.Application.Common.Interfaces.IApplicationDbContext>(sp => sp.GetRequiredService<Persistence.AppDbContext>());
            """,
            IsPatch: true);
    }

    public static string RenderGetByIdHandler(ForgeProjectContext context, string entity, bool useEf)
    {
        if (!useEf)
        {
            return $$"""
                public Task<{{entity}}?> Handle(Get{{entity}}ByIdQuery request, CancellationToken cancellationToken) =>
                    Task.FromResult<{{entity}}?>(null);
                """;
        }

        return $$"""
            public async Task<{{entity}}?> Handle(Get{{entity}}ByIdQuery request, CancellationToken cancellationToken) =>
                await _context.Set<{{entity}}>().FindAsync(new object[] { request.Id }, cancellationToken);
            """;
    }

    public static string RenderListHandler(ForgeProjectContext context, string entity, bool useEf)
    {
        var plural = TaskTemplateHelpers.Pluralize(entity);
        if (!useEf)
        {
            return $$"""
                public Task<IReadOnlyList<{{entity}}>> Handle(Get{{plural}}Query request, CancellationToken cancellationToken) =>
                    Task.FromResult<IReadOnlyList<{{entity}}>>(Array.Empty<{{entity}}>());
                """;
        }

        return $$"""
            public async Task<IReadOnlyList<{{entity}}>> Handle(Get{{plural}}Query request, CancellationToken cancellationToken) =>
                await _context.Set<{{entity}}>().AsNoTracking().ToListAsync(cancellationToken);
            """;
    }

    public static string RenderCreateHandler(
        ForgeProjectContext context,
        string entity,
        IReadOnlyList<PropertyDefinition> createProps,
        bool useEf)
    {
        if (!useEf)
        {
            return """
                public Task<Unit> Handle(CreateCommand request, CancellationToken cancellationToken) =>
                    Task.FromResult(Unit.Value);
                """.Replace("CreateCommand", $"Create{entity}Command");
        }

        var assignments = string.Join(Environment.NewLine + "        ",
            createProps.Select(p => $"entity.{p.Name} = request.Dto.{p.Name};"));

        return $$"""
            public async Task<Unit> Handle(Create{{entity}}Command request, CancellationToken cancellationToken)
            {
                var entity = new {{entity}};
                {{assignments}}
                _context.Set<{{entity}}>().Add(entity);
                await _context.SaveChangesAsync(cancellationToken);
                return Unit.Value;
            }
            """;
    }

    public static string RenderUpdateHandler(
        ForgeProjectContext context,
        string entity,
        IReadOnlyList<PropertyDefinition> createProps,
        bool useEf)
    {
        if (!useEf)
        {
            return $$"""
                public Task<Unit> Handle(Update{{entity}}Command request, CancellationToken cancellationToken) =>
                    Task.FromResult(Unit.Value);
                """;
        }

        var assignments = string.Join(Environment.NewLine + "        ",
            createProps.Select(p => $"entity.{p.Name} = request.Dto.{p.Name};"));

        return $$"""
            public async Task<Unit> Handle(Update{{entity}}Command request, CancellationToken cancellationToken)
            {
                var entity = await _context.Set<{{entity}}>().FindAsync(new object[] { request.Id }, cancellationToken);
                if (entity is null)
                    throw new KeyNotFoundException($"{{entity}} {request.Id} was not found.");
                {{assignments}}
                await _context.SaveChangesAsync(cancellationToken);
                return Unit.Value;
            }
            """;
    }

    public static string RenderDeleteHandler(ForgeProjectContext context, string entity, bool useEf)
    {
        if (!useEf)
        {
            return $$"""
                public Task<Unit> Handle(Delete{{entity}}Command request, CancellationToken cancellationToken) =>
                    Task.FromResult(Unit.Value);
                """;
        }

        return $$"""
            public async Task<Unit> Handle(Delete{{entity}}Command request, CancellationToken cancellationToken)
            {
                var entity = await _context.Set<{{entity}}>().FindAsync(new object[] { request.Id }, cancellationToken);
                if (entity is null)
                    throw new KeyNotFoundException($"{{entity}} {request.Id} was not found.");
                _context.Set<{{entity}}>().Remove(entity);
                await _context.SaveChangesAsync(cancellationToken);
                return Unit.Value;
            }
            """;
    }

    public static IReadOnlyList<TaskFileOperation> GenerateCrudApiController(
        ForgeProjectContext context,
        string entity,
        string controllerName)
    {
        var plural = TaskTemplateHelpers.Pluralize(entity);
        var controllerClass = controllerName.EndsWith("Controller", StringComparison.Ordinal)
            ? controllerName
            : controllerName + "Controller";
        var createDto = $"Create{entity}Dto";
        var updateDto = $"Update{entity}Dto";

        return
        [
            new TaskFileOperation(
                $"src/{context.HostProjectName}/Controllers/{controllerClass}.cs",
                $$"""
                using MediatR;
                using Microsoft.AspNetCore.Mvc;
                using {{context.ProjectName}}.Application.Dtos;
                using {{context.ProjectName}}.Application.Features.{{entity}};
                using {{context.ProjectName}}.Domain.Entities;

                namespace {{context.HostProjectName}}.Controllers;

                [ApiController]
                [Route("api/[controller]")]
                public class {{controllerClass}} : ControllerBase
                {
                    private readonly IMediator _mediator;

                    public {{controllerClass}}(IMediator mediator) => _mediator = mediator;

                    [HttpGet]
                    public async Task<ActionResult<IReadOnlyList<{{entity}}>>> GetAll(CancellationToken cancellationToken) =>
                        Ok(await _mediator.Send(new Get{{plural}}Query(), cancellationToken));

                    [HttpGet("{id}")]
                    public async Task<ActionResult<{{entity}}>> GetById(int id, CancellationToken cancellationToken)
                    {
                        var result = await _mediator.Send(new Get{{entity}}ByIdQuery(id), cancellationToken);
                        return result is null ? NotFound() : Ok(result);
                    }

                    [HttpPost]
                    public async Task<IActionResult> Create([FromBody] {{createDto}} dto, CancellationToken cancellationToken)
                    {
                        await _mediator.Send(new Create{{entity}}Command(dto), cancellationToken);
                        return NoContent();
                    }

                    [HttpPut("{id}")]
                    public async Task<IActionResult> Update(int id, [FromBody] {{updateDto}} dto, CancellationToken cancellationToken)
                    {
                        await _mediator.Send(new Update{{entity}}Command(id, dto), cancellationToken);
                        return NoContent();
                    }

                    [HttpDelete("{id}")]
                    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
                    {
                        await _mediator.Send(new Delete{{entity}}Command(id), cancellationToken);
                        return NoContent();
                    }
                }
                """,
                IsPatch: false)
        ];
    }
}

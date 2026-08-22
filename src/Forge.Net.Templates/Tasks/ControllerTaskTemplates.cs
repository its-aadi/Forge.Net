namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Models;
using Forge.Net.Core.Tasks;

public static class ControllerTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(ForgeProjectContext context, ControllerTaskOptions options)
    {
        if (options.WireCrudEndpoints)
            return CrudWiringTemplates.GenerateCrudApiController(context, options.EntityName, options.ControllerName);

        if (context.ProjectType == ProjectType.Mvc)
            return GenerateMvc(context, options);

        return GenerateApi(context, options);
    }

    public static IReadOnlyList<TaskFileOperation> GenerateMvcCrud(
        ForgeProjectContext context,
        string entity,
        string controllerName)
    {
        var controllerClass = controllerName.EndsWith("Controller", StringComparison.Ordinal)
            ? controllerName
            : controllerName + "Controller";
        var viewFolder = controllerClass.Replace("Controller", "", StringComparison.Ordinal);
        var plural = TaskTemplateHelpers.Pluralize(entity);

        return
        [
            new TaskFileOperation(
                $"src/{context.HostProjectName}/Controllers/{controllerClass}.cs",
                $$"""
                using MediatR;
                using Microsoft.AspNetCore.Mvc;
                using {{context.ProjectName}}.Application.Features.{{entity}};
                using {{context.ProjectName}}.Domain.Entities;

                namespace {{context.HostProjectName}}.Controllers;

                public class {{controllerClass}} : Controller
                {
                    private readonly IMediator _mediator;

                    public {{controllerClass}}(IMediator mediator) => _mediator = mediator;

                    public async Task<IActionResult> Index(CancellationToken cancellationToken)
                    {
                        var items = await _mediator.Send(new Get{{plural}}Query(), cancellationToken);
                        return View(items);
                    }

                    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
                    {
                        var item = await _mediator.Send(new Get{{entity}}ByIdQuery(id), cancellationToken);
                        return item is null ? NotFound() : View(item);
                    }
                }
                """,
                IsPatch: false),
            new TaskFileOperation(
                $"src/{context.HostProjectName}/Views/{viewFolder}/Index.cshtml",
                $$"""
                @model IReadOnlyList<{{context.ProjectName}}.Domain.Entities.{{entity}}>
                @{
                    ViewData["Title"] = "{{viewFolder}}";
                }
                <h1>{{viewFolder}}</h1>
                <table>
                    <thead><tr><th>Id</th></tr></thead>
                    <tbody>
                    @foreach (var item in Model)
                    {
                        <tr><td>@item.Id</td></tr>
                    }
                    </tbody>
                </table>
                """,
                IsPatch: false),
            new TaskFileOperation(
                $"src/{context.HostProjectName}/Views/{viewFolder}/Details.cshtml",
                $$"""
                @model {{context.ProjectName}}.Domain.Entities.{{entity}}
                @{
                    ViewData["Title"] = "Details";
                }
                <h1>Details</h1>
                <dl><dt>Id</dt><dd>@Model.Id</dd></dl>
                """,
                IsPatch: false)
        ];
    }

    private static IReadOnlyList<TaskFileOperation> GenerateApi(ForgeProjectContext context, ControllerTaskOptions options)
    {
        var entity = options.EntityName;
        var plural = TaskTemplateHelpers.Pluralize(entity);
        var controllerClass = options.ControllerName.EndsWith("Controller", StringComparison.Ordinal)
            ? options.ControllerName
            : options.ControllerName + "Controller";

        return
        [
            new TaskFileOperation(
                $"src/{context.HostProjectName}/Controllers/{controllerClass}.cs",
                $$"""
                using MediatR;
                using Microsoft.AspNetCore.Mvc;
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
                }
                """,
                IsPatch: false)
        ];
    }

    private static IReadOnlyList<TaskFileOperation> GenerateMvc(ForgeProjectContext context, ControllerTaskOptions options)
    {
        var controllerClass = options.ControllerName.EndsWith("Controller", StringComparison.Ordinal)
            ? options.ControllerName
            : options.ControllerName + "Controller";
        var viewFolder = controllerClass.Replace("Controller", "", StringComparison.Ordinal);

        return
        [
            new TaskFileOperation(
                $"src/{context.HostProjectName}/Controllers/{controllerClass}.cs",
                $$"""
                using Microsoft.AspNetCore.Mvc;

                namespace {{context.HostProjectName}}.Controllers;

                public class {{controllerClass}} : Controller
                {
                    public IActionResult Index() => View();
                }
                """,
                IsPatch: false),
            new TaskFileOperation(
                $"src/{context.HostProjectName}/Views/{viewFolder}/Index.cshtml",
                $$"""
                @{
                    ViewData["Title"] = "{{viewFolder}}";
                }
                <h1>{{viewFolder}}</h1>
                """,
                IsPatch: false)
        ];
    }
}

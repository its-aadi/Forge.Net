namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Models;
using Forge.Net.Core.Tasks;

public static class EntityTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(ForgeProjectContext context, EntityTaskOptions options)
    {
        var ops = new List<TaskFileOperation>();
        var entity = options.EntityName;
        var props = RenderDomainProperties(options.Properties);

        ops.Add(new TaskFileOperation(
            $"src/{context.ProjectName}.Domain/Entities/{entity}.cs",
            $$"""
            namespace {{context.ProjectName}}.Domain.Entities;

            public class {{entity}}
            {
            {{props}}
            }
            """,
            IsPatch: false));

        if (options.IncludeEfPersistence && context.HasEfCore)
        {
            var dbContextPath = $"src/{context.ProjectName}.Infrastructure/Persistence/AppDbContext.cs";
            var dbSetLine = $"    public DbSet<{entity}> {Pluralize(entity)} => Set<{entity}>();";
            ops.Add(new TaskFileOperation(
                dbContextPath,
                $"""
                // FORGE:INJECT
                {dbSetLine}
                """,
                IsPatch: true));
        }

        return ops;
    }

    private static string RenderDomainProperties(IReadOnlyList<PropertyDefinition> properties) =>
        TaskTemplateHelpers.RenderProperties(properties, "    ");

    private static string Pluralize(string name) => TaskTemplateHelpers.Pluralize(name);
}

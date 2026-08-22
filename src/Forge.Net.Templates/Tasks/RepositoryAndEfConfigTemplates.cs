namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Models;
using Forge.Net.Core.Tasks;

public static class RepositoryTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(ForgeProjectContext context, RepositoryTaskOptions options)
    {
        var entity = options.EntityName;
        var plural = TaskTemplateHelpers.Pluralize(entity);

        return
        [
            new TaskFileOperation(
                $"src/{context.ProjectName}.Application/Common/Interfaces/Repositories/I{entity}Repository.cs",
                $$"""
                using {{context.ProjectName}}.Domain.Entities;

                namespace {{context.ProjectName}}.Application.Common.Interfaces.Repositories;

                public interface I{{entity}}Repository
                {
                    Task<{{entity}}?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
                    Task<IReadOnlyList<{{entity}}>> ListAsync(CancellationToken cancellationToken = default);
                    Task AddAsync({{entity}} entity, CancellationToken cancellationToken = default);
                    Task UpdateAsync({{entity}} entity, CancellationToken cancellationToken = default);
                    Task DeleteAsync({{entity}} entity, CancellationToken cancellationToken = default);
                    Task SaveChangesAsync(CancellationToken cancellationToken = default);
                }
                """,
                IsPatch: false),
            new TaskFileOperation(
                $"src/{context.ProjectName}.Infrastructure/Persistence/Repositories/Ef{entity}Repository.cs",
                $$"""
                using Microsoft.EntityFrameworkCore;
                using {{context.ProjectName}}.Application.Common.Interfaces.Repositories;
                using {{context.ProjectName}}.Domain.Entities;
                using {{context.ProjectName}}.Infrastructure.Persistence;

                namespace {{context.ProjectName}}.Infrastructure.Persistence.Repositories;

                public sealed class Ef{{entity}}Repository : I{{entity}}Repository
                {
                    private readonly AppDbContext _context;

                    public Ef{{entity}}Repository(AppDbContext context) => _context = context;

                    public Task<{{entity}}?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
                        _context.Set<{{entity}}>().FindAsync(new object[] { id }, cancellationToken).AsTask();

                    public async Task<IReadOnlyList<{{entity}}>> ListAsync(CancellationToken cancellationToken = default) =>
                        await _context.Set<{{entity}}>().AsNoTracking().ToListAsync(cancellationToken);

                    public async Task AddAsync({{entity}} entity, CancellationToken cancellationToken = default) =>
                        await _context.Set<{{entity}}>().AddAsync(entity, cancellationToken);

                    public Task UpdateAsync({{entity}} entity, CancellationToken cancellationToken = default)
                    {
                        _context.Set<{{entity}}>().Update(entity);
                        return Task.CompletedTask;
                    }

                    public Task DeleteAsync({{entity}} entity, CancellationToken cancellationToken = default)
                    {
                        _context.Set<{{entity}}>().Remove(entity);
                        return Task.CompletedTask;
                    }

                    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
                        _context.SaveChangesAsync(cancellationToken);
                }
                """,
                IsPatch: false),
            new TaskFileOperation(
                $"src/{context.ProjectName}.Infrastructure/DependencyInjection.cs",
                $$"""
                // FORGE:INJECT
                services.AddScoped<{{context.ProjectName}}.Application.Common.Interfaces.Repositories.I{{entity}}Repository, Persistence.Repositories.Ef{{entity}}Repository>();
                """,
                IsPatch: true)
        ];
    }
}

public static class EfConfigurationTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(ForgeProjectContext context, EfConfigurationTaskOptions options)
    {
        var entity = options.EntityName;
        var tableName = TaskTemplateHelpers.Pluralize(entity);
        var configLines = options.Properties
            .Where(p => !p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
            .Select(p => p.Type.Equals("string", StringComparison.OrdinalIgnoreCase)
                ? $"        builder.Property(x => x.{p.Name}).HasMaxLength(200);"
                : $"        builder.Property(x => x.{p.Name});");

        var configBody = string.Join(Environment.NewLine, configLines);

        return
        [
            new TaskFileOperation(
                $"src/{context.ProjectName}.Infrastructure/Persistence/Configurations/{entity}Configuration.cs",
                $$"""
                using Microsoft.EntityFrameworkCore;
                using Microsoft.EntityFrameworkCore.Metadata.Builders;
                using {{context.ProjectName}}.Domain.Entities;

                namespace {{context.ProjectName}}.Infrastructure.Persistence.Configurations;

                public sealed class {{entity}}Configuration : IEntityTypeConfiguration<{{entity}}>
                {
                    public void Configure(EntityTypeBuilder<{{entity}}> builder)
                    {
                        builder.ToTable("{{tableName}}");
                        builder.HasKey(x => x.Id);
                {{configBody}}
                    }
                }
                """.Replace("{{tableName}}", tableName),
                IsPatch: false),
            new TaskFileOperation(
                $"src/{context.ProjectName}.Infrastructure/Persistence/AppDbContext.cs",
                """
                // FORGE:ONMODEL
                protected override void OnModelCreating(ModelBuilder modelBuilder)
                {
                    modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
                    base.OnModelCreating(modelBuilder);
                }
                """,
                IsPatch: true)
        ];
    }
}

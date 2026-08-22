namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;

public sealed class EfCorePack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.EfCore,
        "EF Core (InMemory)",
        "AppDbContext with InMemory provider wired in Infrastructure.",
        [ProjectType.WebApi, ProjectType.Mvc],
        FeatureCategory.Data);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        hostPackages.Add(new PackageReferenceSpec(
            "Microsoft.EntityFrameworkCore",
            PackageVersionMap.Resolve("Microsoft.EntityFrameworkCore", options.Framework),
            PackageTarget.Infrastructure));
        hostPackages.Add(new PackageReferenceSpec(
            "Microsoft.EntityFrameworkCore.InMemory",
            PackageVersionMap.Resolve("Microsoft.EntityFrameworkCore.InMemory", options.Framework),
            PackageTarget.Infrastructure));

        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Infrastructure/Persistence/AppDbContext.cs",
            $$"""
            using Microsoft.EntityFrameworkCore;

            namespace {{options.ProjectName}}.Infrastructure.Persistence;

            public sealed class AppDbContext : DbContext
            {
                public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
                {
                }

                // FORGE:INJECT
                public DbSet<SampleEntity> Samples => Set<SampleEntity>();
            }

            public sealed class SampleEntity
            {
                public int Id { get; set; }
                public string Name { get; set; } = string.Empty;
            }
            """));

        hostFragments.InfrastructureDiUsings.Add("Microsoft.EntityFrameworkCore");
        hostFragments.InfrastructureDiUsings.Add($"{options.ProjectName}.Infrastructure.Persistence");
        hostFragments.InfrastructureDiLines.Add(
            "services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(\"AppDb\"));");
    }
}

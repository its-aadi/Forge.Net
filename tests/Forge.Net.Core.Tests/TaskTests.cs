using FluentAssertions;
using Forge.Net.Core.Analysis;
using Forge.Net.Core.Models;
using Forge.Net.Core.Presets;
using Forge.Net.Core.Tasks;
using Forge.Net.Templates;

namespace Forge.Net.Core.Tests;

public class SolutionAnalyzerTests
{
    [Fact]
    public void Analyze_Detects_Forge_WebApi_Project_With_Features()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var options = TestHelpers.Options(outputFolder: root, features:
            [
                FeatureIds.MediatR,
                FeatureIds.EfCore,
                FeatureIds.FluentValidation
            ]);
            var scaffold = ScaffoldingServices.CreateGenerator().Generate(options);
            scaffold.Success.Should().BeTrue();

            var sln = Path.Combine(scaffold.SolutionRoot!, $"{options.ProjectName}.sln");
            var result = SolutionAnalyzer.Analyze(sln);

            result.Success.Should().BeTrue();
            result.Context!.ProjectName.Should().Be("Demo");
            result.Context.ProjectType.Should().Be(ProjectType.WebApi);
            result.Context.Framework.Moniker.Should().Be("net8.0");
            result.Context.HasMediatR.Should().BeTrue();
            result.Context.HasEfCore.Should().BeTrue();
            result.Context.HasFluentValidation.Should().BeTrue();
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void Analyze_Fails_For_Non_Forge_Layout()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var slnPath = Path.Combine(root, "Bad.sln");
            File.WriteAllText(slnPath, "Microsoft Visual Studio Solution File, Format Version 12.00");
            Directory.CreateDirectory(Path.Combine(root, "src"));

            var result = SolutionAnalyzer.Analyze(slnPath);
            result.Success.Should().BeFalse();
            result.Errors.Should().NotBeEmpty();
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }
}

public class TaskValidatorTests
{
    [Fact]
    public void ValidateIdentifier_Rejects_Reserved_Words()
    {
        var result = TaskValidator.ValidateIdentifier("class", "Entity name");
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void ValidateProperties_Rejects_Unsupported_Type()
    {
        var result = TaskValidator.ValidateProperties(
        [
            new PropertyDefinition { Name = "X", Type = "CustomType", IsRequired = true }
        ]);
        result.IsValid.Should().BeFalse();
    }
}

public class TaskRegistryTests
{
    [Fact]
    public void GetAvailability_Requires_MediatR_For_Crud()
    {
        var registry = TaskServices.CreateTaskRegistry();
        var context = new ForgeProjectContext
        {
            ProjectName = "Demo",
            SolutionRoot = @"C:\demo",
            SolutionPath = @"C:\demo\Demo.sln",
            ProjectType = ProjectType.WebApi,
            TargetFramework = TargetFrameworkId.Net8,
            Framework = TargetFrameworks.Get(TargetFrameworkId.Net8),
            EnabledFeatures = [FeatureIds.EfCore, FeatureIds.FluentValidation]
        };

        var crud = registry.GetAvailability(context).Single(a => a.Descriptor.Id == TaskIds.Crud);
        crud.IsAvailable.Should().BeFalse();
        crud.UnavailableReason.Should().Contain("mediatr");
    }
}

public class EntityTaskTests
{
    [Fact]
    public void Entity_Task_Creates_Domain_File_And_Patches_DbContext()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var options = TestHelpers.Options(outputFolder: root, features: [FeatureIds.EfCore]);
            var scaffold = ScaffoldingServices.CreateGenerator().Generate(options);
            scaffold.Success.Should().BeTrue();

            var analysis = SolutionAnalyzer.Analyze(Path.Combine(scaffold.SolutionRoot!, "Demo.sln"));
            analysis.Success.Should().BeTrue();
            var context = analysis.Context!;

            var generator = TaskServices.CreateTaskGenerator();
            var result = generator.Execute(context, TaskIds.Entity, new EntityTaskOptions
            {
                EntityName = "Product",
                Properties =
                [
                    new PropertyDefinition { Name = "Id", Type = "int", IsRequired = true },
                    new PropertyDefinition { Name = "Name", Type = "string", IsRequired = true }
                ],
                IncludeEfPersistence = true
            });

            result.Success.Should().BeTrue();
            result.WrittenFiles.Should().Contain(f => f.EndsWith("Domain/Entities/Product.cs", StringComparison.OrdinalIgnoreCase));
            result.PatchedFiles.Should().Contain(f => f.Contains("AppDbContext.cs", StringComparison.OrdinalIgnoreCase));

            var entityPath = Path.Combine(context.SolutionRoot, "src", "Demo.Domain", "Entities", "Product.cs");
            File.Exists(entityPath).Should().BeTrue();

            var dbContext = File.ReadAllText(Path.Combine(context.SolutionRoot, "src", "Demo.Infrastructure", "Persistence", "AppDbContext.cs"));
            dbContext.Should().Contain("DbSet<Product>");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void Entity_Task_Updates_Existing_File_When_Rerun()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var options = TestHelpers.Options(outputFolder: root);
            var scaffold = ScaffoldingServices.CreateGenerator().Generate(options);
            var context = SolutionAnalyzer.Analyze(Path.Combine(scaffold.SolutionRoot!, "Demo.sln")).Context!;
            var generator = TaskServices.CreateTaskGenerator();
            var taskOptions = new EntityTaskOptions
            {
                EntityName = "Product",
                IncludeEfPersistence = false
            };

            generator.Execute(context, TaskIds.Entity, taskOptions).Success.Should().BeTrue();
            var secondRun = generator.Execute(context, TaskIds.Entity, taskOptions);
            secondRun.Success.Should().BeTrue();
            secondRun.PatchedFiles.Should().Contain(f => f.EndsWith("Product.cs", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }
}

public class CrudTaskTests
{
    [Fact]
    public void Crud_Task_Generates_Full_Bundle()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var options = TestHelpers.Options(outputFolder: root, features:
            [
                FeatureIds.MediatR,
                FeatureIds.EfCore,
                FeatureIds.FluentValidation
            ]);
            var scaffold = ScaffoldingServices.CreateGenerator().Generate(options);
            scaffold.Success.Should().BeTrue();

            var context = SolutionAnalyzer.Analyze(Path.Combine(scaffold.SolutionRoot!, "Demo.sln")).Context!;
            var generator = TaskServices.CreateTaskGenerator();
            var result = generator.Execute(context, TaskIds.Crud, new CrudTaskOptions
            {
                EntityName = "Product",
                Properties =
                [
                    new PropertyDefinition { Name = "Id", Type = "int", IsRequired = true },
                    new PropertyDefinition { Name = "Name", Type = "string", IsRequired = true },
                    new PropertyDefinition { Name = "Price", Type = "decimal", IsRequired = true }
                ]
            });

            result.Success.Should().BeTrue();
            result.WrittenFiles.Should().Contain(f => f.Contains("GetProductsQuery.cs", StringComparison.OrdinalIgnoreCase));
            result.WrittenFiles.Should().Contain(f => f.Contains("CreateProductCommand.cs", StringComparison.OrdinalIgnoreCase));
            result.WrittenFiles.Should().Contain(f => f.Contains("ProductsController.cs", StringComparison.OrdinalIgnoreCase));
            result.WrittenFiles.Should().Contain(f => f.Contains("CreateProductDtoValidator.cs", StringComparison.OrdinalIgnoreCase));

            var getById = File.ReadAllText(Path.Combine(context.SolutionRoot, "src", "Demo.Application", "Features", "Product", "GetProductByIdQuery.cs"));
            getById.Should().Contain("_context.Set<Product>()");

            var controller = File.ReadAllText(Path.Combine(context.SolutionRoot, "src", "Demo.Api", "Controllers", "ProductsController.cs"));
            controller.Should().Contain("_mediator.Send(new GetProductsQuery()");
            controller.Should().Contain("CreateProductCommand");
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }
}

public class DbContextPatcherTests
{
    [Fact]
    public void ApplyDbSetPatch_Is_Idempotent()
    {
        const string content = """
            using Microsoft.EntityFrameworkCore;

            namespace Demo.Infrastructure.Persistence;

            public sealed class AppDbContext : DbContext
            {
                public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
                {
                }

                // FORGE:INJECT
                public DbSet<SampleEntity> Samples => Set<SampleEntity>();
            }
            """;

        var patched = DbContextPatcher.ApplyDbSetPatch(content, "Product", "Demo");
        patched.Should().NotBeNull();
        patched!.Should().Contain("DbSet<Product>");

        var second = DbContextPatcher.ApplyDbSetPatch(patched, "Product", "Demo");
        second.Should().Be(patched);
    }
}

public class PropertyParserTests
{
    [Fact]
    public void Parse_Returns_Defaults_For_Empty_Input()
    {
        var props = PropertyParser.Parse("");
        props.Should().Contain(p => p.Name == "Id");
        props.Should().Contain(p => p.Name == "Name");
    }

    [Fact]
    public void Parse_Parses_Custom_Properties()
    {
        var props = PropertyParser.Parse("Sku:string,Quantity:int");
        props.Should().HaveCount(2);
        props[0].Name.Should().Be("Sku");
        props[1].Type.Should().Be("int");
    }
}

public class RepositoryTaskTests
{
    [Fact]
    public void Repository_Task_Generates_Interface_And_Implementation()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var options = TestHelpers.Options(outputFolder: root, features: [FeatureIds.EfCore, FeatureIds.MediatR]);
            var scaffold = ScaffoldingServices.CreateGenerator().Generate(options);
            var context = SolutionAnalyzer.Analyze(Path.Combine(scaffold.SolutionRoot!, "Demo.sln")).Context!;
            var result = TaskServices.CreateTaskGenerator().Execute(context, TaskIds.Repository, new RepositoryTaskOptions
            {
                EntityName = "Order"
            });

            result.Success.Should().BeTrue();
            result.WrittenFiles.Should().Contain(f => f.Contains("IOrderRepository.cs", StringComparison.OrdinalIgnoreCase));
            result.WrittenFiles.Should().Contain(f => f.Contains("EfOrderRepository.cs", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }
}

public class TaskDiffPreviewTests
{
    [Fact]
    public void PreviewDiffs_Shows_New_And_Modified_Files()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var options = TestHelpers.Options(outputFolder: root, features: [FeatureIds.EfCore]);
            var scaffold = ScaffoldingServices.CreateGenerator().Generate(options);
            var context = SolutionAnalyzer.Analyze(Path.Combine(scaffold.SolutionRoot!, "Demo.sln")).Context!;
            var generator = TaskServices.CreateTaskGenerator();
            var taskOptions = new EntityTaskOptions { EntityName = "Widget", IncludeEfPersistence = false };

            var diff = generator.PreviewDiffs(context, TaskIds.Entity, taskOptions);
            diff.Success.Should().BeTrue();
            diff.Files.Should().NotBeEmpty();
            diff.Files.Should().Contain(f => f.Kind == TaskFileChangeKind.Add);
            diff.Files.Should().OnlyContain(f => f.DiffText.Contains('+') || f.DiffText.Contains("(no changes"));
            diff.HasBlockingIssues.Should().BeFalse();

            generator.Execute(context, TaskIds.Entity, taskOptions).Success.Should().BeTrue();

            var updated = generator.PreviewDiffs(context, TaskIds.Entity, taskOptions);
            updated.Files.Should().Contain(f => f.Kind == TaskFileChangeKind.Modify);
            updated.HasBlockingIssues.Should().BeFalse();
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }

    [Fact]
    public void ExecuteOperations_Applies_Previewed_Operations()
    {
        var root = TestHelpers.CreateTempDir();
        try
        {
            var options = TestHelpers.Options(outputFolder: root);
            var scaffold = ScaffoldingServices.CreateGenerator().Generate(options);
            var context = SolutionAnalyzer.Analyze(Path.Combine(scaffold.SolutionRoot!, "Demo.sln")).Context!;
            var generator = TaskServices.CreateTaskGenerator();
            var taskOptions = new EntityTaskOptions { EntityName = "Gadget", IncludeEfPersistence = false };

            var diff = generator.PreviewDiffs(context, TaskIds.Entity, taskOptions);
            diff.Success.Should().BeTrue();

            var result = generator.ExecuteOperations(context, diff.Operations, taskOptions);
            result.Success.Should().BeTrue();
            result.WrittenFiles.Should().NotBeEmpty();
        }
        finally
        {
            TestHelpers.TryDelete(root);
        }
    }
}

public class CustomPresetStoreTests
{
    [Fact]
    public void Save_And_Load_Custom_Preset()
    {
        var temp = Path.Combine(Path.GetTempPath(), "ForgePresetTest_" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("APPDATA", temp);
        try
        {
            PresetCatalogExtensions.SaveCustomPreset(
                "My Preset",
                "Test preset",
                ProjectType.WebApi,
                TargetFrameworkId.Net8,
                [FeatureIds.MediatR, FeatureIds.EfCore]);

            var loaded = CustomPresetStore.Load();
            loaded.Should().Contain(p => p.Name == "My Preset");
        }
        finally
        {
            TestHelpers.TryDelete(temp);
        }
    }
}

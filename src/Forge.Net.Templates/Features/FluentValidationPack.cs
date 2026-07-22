namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;

public sealed class FluentValidationPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.FluentValidation,
        "FluentValidation",
        "Validators registered from the Application assembly.",
        [ProjectType.WebApi, ProjectType.Mvc],
        FeatureCategory.CrossCutting);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        hostPackages.Add(new PackageReferenceSpec(
            "FluentValidation.DependencyInjectionExtensions",
            PackageVersionMap.Resolve("FluentValidation.DependencyInjectionExtensions", options.Framework),
            PackageTarget.Application));

        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Application/Dtos/SampleRequest.cs",
            $$"""
            namespace {{options.ProjectName}}.Application.Dtos;

            public sealed class SampleRequest
            {
                public string Name { get; set; } = string.Empty;
            }
            """));

        files.Add(new GeneratedFile(
            $"src/{options.ProjectName}.Application/Validators/SampleRequestValidator.cs",
            $$"""
            using FluentValidation;
            using {{options.ProjectName}}.Application.Dtos;

            namespace {{options.ProjectName}}.Application.Validators;

            public sealed class SampleRequestValidator : AbstractValidator<SampleRequest>
            {
                public SampleRequestValidator()
                {
                    RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
                }
            }
            """));

        hostFragments.ApplicationDiUsings.Add("FluentValidation");
        hostFragments.ApplicationDiUsings.Add("System.Reflection");
        hostFragments.ApplicationDiLines.Add(
            "services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());");
    }
}

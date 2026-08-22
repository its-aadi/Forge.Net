namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Analysis;
using Forge.Net.Core.Tasks;

public static class MediatRFeatureTaskTemplates
{
    public static IReadOnlyList<TaskFileOperation> Generate(ForgeProjectContext context, MediatRFeatureTaskOptions options)
    {
        var feature = options.FeatureName;
        var folder = options.EntityName ?? feature;
        var isQuery = options.Kind == MediatRFeatureKind.Query;
        var requestSuffix = isQuery ? "Query" : "Command";
        var requestName = feature.EndsWith(requestSuffix, StringComparison.Ordinal)
            ? feature
            : feature + requestSuffix;
        var returnType = options.ReturnType ?? (isQuery ? "string" : "Unit");
        var usesUnit = returnType.Equals("Unit", StringComparison.Ordinal);
        var mediatrReturn = usesUnit ? "MediatR.Unit" : returnType;
        var handlerReturn = usesUnit ? "Unit" : returnType;
        var handlerReturnValue = usesUnit ? "Unit.Value" : isQuery
            ? returnType.Equals("string", StringComparison.Ordinal) ? $"\"{feature} result\"" : $"default({returnType})!"
            : "Unit.Value";

        var usings = usesUnit ? "using MediatR;\n" : "using MediatR;\n";
        if (!usesUnit && !returnType.Equals("string", StringComparison.Ordinal))
            usings += $"using {context.ProjectName}.Domain.Entities;\n";

        return
        [
            new TaskFileOperation(
                $"src/{context.ProjectName}.Application/Features/{folder}/{requestName}.cs",
                $$"""
                {{usings}}
                namespace {{context.ProjectName}}.Application.Features.{{folder}};

                public sealed record {{requestName}} : IRequest<{{handlerReturn}}>;

                public sealed class {{requestName}}Handler : IRequestHandler<{{requestName}}, {{handlerReturn}}>
                {
                    public Task<{{handlerReturn}}> Handle({{requestName}} request, CancellationToken cancellationToken) =>
                        Task.FromResult({{handlerReturnValue}});
                }
                """,
                IsPatch: false)
        ];
    }
}

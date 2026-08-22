namespace Forge.Net.Core.Tasks;

public static class TaskIds
{
    public const string Entity = "entity";
    public const string DtoValidator = "dto-validator";
    public const string MediatRFeature = "mediatr-feature";
    public const string Controller = "controller";
    public const string Crud = "crud";
    public const string Repository = "repository";
    public const string EfConfiguration = "ef-configuration";
    public const string AddFeature = "add-feature";
}

public enum MediatRFeatureKind
{
    Command,
    Query
}

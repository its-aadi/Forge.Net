namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;

public sealed class DockerPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.Docker,
        "Docker",
        "Dockerfile and .dockerignore for the host project.",
        [ProjectType.WebApi, ProjectType.Mvc],
        FeatureCategory.DevOps);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        var tfm = options.Framework.Moniker;
        var sdkTag = options.Framework.Id switch
        {
            TargetFrameworkId.NetCore31 => "3.1",
            TargetFrameworkId.Net5 => "5.0",
            TargetFrameworkId.Net6 => "6.0",
            TargetFrameworkId.Net7 => "7.0",
            TargetFrameworkId.Net8 => "8.0",
            TargetFrameworkId.Net9 => "9.0",
            TargetFrameworkId.Net10 => "10.0",
            _ => "8.0"
        };

        files.Add(new GeneratedFile(
            "Dockerfile",
            $$"""
            FROM mcr.microsoft.com/dotnet/aspnet:{{sdkTag}} AS base
            WORKDIR /app
            EXPOSE 8080
            EXPOSE 8081

            FROM mcr.microsoft.com/dotnet/sdk:{{sdkTag}} AS build
            WORKDIR /src
            COPY ["src/{{options.HostProjectName}}/{{options.HostProjectName}}.csproj", "src/{{options.HostProjectName}}/"]
            COPY ["src/{{options.ProjectName}}.Application/{{options.ProjectName}}.Application.csproj", "src/{{options.ProjectName}}.Application/"]
            COPY ["src/{{options.ProjectName}}.Infrastructure/{{options.ProjectName}}.Infrastructure.csproj", "src/{{options.ProjectName}}.Infrastructure/"]
            COPY ["src/{{options.ProjectName}}.Domain/{{options.ProjectName}}.Domain.csproj", "src/{{options.ProjectName}}.Domain/"]
            RUN dotnet restore "src/{{options.HostProjectName}}/{{options.HostProjectName}}.csproj"
            COPY . .
            WORKDIR "/src/src/{{options.HostProjectName}}"
            RUN dotnet build "{{options.HostProjectName}}.csproj" -c Release -o /app/build

            FROM build AS publish
            RUN dotnet publish "{{options.HostProjectName}}.csproj" -c Release -o /app/publish /p:UseAppHost=false

            FROM base AS final
            WORKDIR /app
            COPY --from=publish /app/publish .
            ENTRYPOINT ["dotnet", "{{options.HostProjectName}}.dll"]
            """));

        files.Add(new GeneratedFile(
            ".dockerignore",
            """
            **/.dockerignore
            **/.git
            **/.gitignore
            **/bin
            **/obj
            **/.vs
            **/logs
            """));
    }
}

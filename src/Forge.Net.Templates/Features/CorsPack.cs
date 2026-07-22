namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;

public sealed class CorsPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.Cors,
        "CORS",
        "Configurable Cross-Origin Resource Sharing policy.",
        [ProjectType.WebApi, ProjectType.Mvc]);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        var services = options.IsLegacyHost
            ? """
              services.AddCors(options =>
                          {
                              options.AddPolicy("DefaultCors", policy =>
                              {
                                  var origins = Configuration.GetSection("Cors:Origins").Get<string[]>() ?? new[] { "http://localhost:3000" };
                                  policy.WithOrigins(origins)
                                      .AllowAnyHeader()
                                      .AllowAnyMethod();
                              });
                          });
              """
            : """
              builder.Services.AddCors(options =>
              {
                  options.AddPolicy("DefaultCors", policy =>
                  {
                      var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? new[] { "http://localhost:3000" };
                      policy.WithOrigins(origins)
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                  });
              });
              """;

        foreach (var line in services.Replace("\r\n", "\n").Split('\n'))
        {
            if (!string.IsNullOrWhiteSpace(line))
                hostFragments.ConfigureServices.Add(line.TrimEnd());
        }

        hostFragments.ConfigurePipeline.Add("app.UseCors(\"DefaultCors\");");
        hostFragments.AppsettingsSections.Add(
            """
            "Cors": {
                "Origins": [ "http://localhost:3000" ]
              }
            """);
    }
}

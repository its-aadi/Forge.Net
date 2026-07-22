namespace Forge.Net.Core.Generation;

using System.Text;
using Forge.Net.Core.Models;

public static class HostComposer
{
    public static string ComposeModernProgram(ScaffoldOptions options, HostFragments fragments, bool useSwagger)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using Microsoft.AspNetCore.Builder;");
        sb.AppendLine("using Microsoft.Extensions.DependencyInjection;");
        sb.AppendLine("using Microsoft.Extensions.Hosting;");
        foreach (var u in fragments.Usings.Distinct().OrderBy(x => x))
            sb.AppendLine($"using {u};");

        sb.AppendLine($"using {options.ProjectName}.Application;");
        sb.AppendLine($"using {options.ProjectName}.Infrastructure;");
        sb.AppendLine();
        sb.AppendLine("var builder = WebApplication.CreateBuilder(args);");
        sb.AppendLine();
        sb.AppendLine("builder.Services.AddApplication();");
        sb.AppendLine("builder.Services.AddInfrastructure(builder.Configuration);");

        if (options.ProjectType == ProjectType.WebApi)
        {
            sb.AppendLine("builder.Services.AddControllers();");
            if (useSwagger)
            {
                sb.AppendLine("builder.Services.AddEndpointsApiExplorer();");
                if (HasAuthentication(fragments))
                    sb.AppendLine("builder.Services.AddSwaggerGen(options => options.AddJwtBearerSecurity());");
                else
                    sb.AppendLine("builder.Services.AddSwaggerGen();");
            }
        }
        else
        {
            sb.AppendLine("builder.Services.AddControllersWithViews();");
        }

        foreach (var line in fragments.ConfigureServices)
            sb.AppendLine(line);

        sb.AppendLine();
        sb.AppendLine("var app = builder.Build();");
        sb.AppendLine();

        foreach (var line in fragments.ConfigurePipelineEarly)
            sb.AppendLine(line);

        if (options.ProjectType == ProjectType.WebApi)
        {
            sb.AppendLine("if (app.Environment.IsDevelopment())");
            sb.AppendLine("{");
            if (useSwagger)
            {
                sb.AppendLine("    app.UseSwagger();");
                sb.AppendLine("    app.UseSwaggerUI();");
            }
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine("app.UseHttpsRedirection();");
        }
        else
        {
            sb.AppendLine("if (!app.Environment.IsDevelopment())");
            sb.AppendLine("{");
            sb.AppendLine("    app.UseExceptionHandler(\"/Home/Error\");");
            sb.AppendLine("    app.UseHsts();");
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine("app.UseHttpsRedirection();");
            sb.AppendLine("app.UseStaticFiles();");
        }

        foreach (var line in fragments.ConfigurePipeline)
            sb.AppendLine(line);

        sb.AppendLine("app.UseRouting();");
        if (HasAuthentication(fragments))
        {
            sb.AppendLine("app.UseAuthentication();");
            sb.AppendLine("app.UseAuthorization();");
        }

        foreach (var line in fragments.ConfigurePipelineLate)
            sb.AppendLine(line);

        if (options.ProjectType == ProjectType.WebApi)
        {
            sb.AppendLine("app.MapControllers();");
        }
        else
        {
            sb.AppendLine("app.MapControllerRoute(");
            sb.AppendLine("    name: \"default\",");
            sb.AppendLine("    pattern: \"{controller=Home}/{action=Index}/{id?}\");");
        }

        foreach (var line in fragments.EndpointMaps)
            sb.AppendLine(line);

        sb.AppendLine();
        sb.AppendLine("app.Run();");
        return DeduplicateUsings(sb.ToString());
    }

    public static string ComposeLegacyProgram(ScaffoldOptions options, HostFragments fragments)
    {
        var usings = new StringBuilder();
        usings.AppendLine("using Microsoft.AspNetCore.Hosting;");
        usings.AppendLine("using Microsoft.Extensions.Hosting;");
        foreach (var u in fragments.Usings.Distinct().OrderBy(x => x))
            usings.AppendLine($"using {u};");

        var chain = new StringBuilder();
        chain.AppendLine("                    Host.CreateDefaultBuilder(args)");
        foreach (var ext in fragments.HostBuilderExtensions)
            chain.AppendLine("                        " + ext.Trim());
        chain.AppendLine("                        .ConfigureWebHostDefaults(webBuilder =>");
        chain.AppendLine("                        {");
        chain.AppendLine("                            webBuilder.UseStartup<Startup>();");
        chain.AppendLine("                        });");

        return $$"""
            {{usings.ToString().TrimEnd()}}

            namespace {{options.HostProjectName}}
            {
                public class Program
                {
                    public static void Main(string[] args)
                    {
                        CreateHostBuilder(args).Build().Run();
                    }

                    public static IHostBuilder CreateHostBuilder(string[] args) =>
            {{chain.ToString().TrimEnd()}}
                }
            }
            """;
    }

    public static string ComposeLegacyStartup(ScaffoldOptions options, HostFragments fragments, bool useSwagger)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using Microsoft.AspNetCore.Builder;");
        sb.AppendLine("using Microsoft.AspNetCore.Hosting;");
        sb.AppendLine("using Microsoft.Extensions.Configuration;");
        sb.AppendLine("using Microsoft.Extensions.DependencyInjection;");
        sb.AppendLine("using Microsoft.Extensions.Hosting;");
        foreach (var u in fragments.Usings.Distinct().OrderBy(x => x))
            sb.AppendLine($"using {u};");
        sb.AppendLine($"using {options.ProjectName}.Application;");
        sb.AppendLine($"using {options.ProjectName}.Infrastructure;");
        sb.AppendLine();
        sb.AppendLine($"namespace {options.HostProjectName}");
        sb.AppendLine("{");
        sb.AppendLine("    public class Startup");
        sb.AppendLine("    {");
        sb.AppendLine("        public Startup(IConfiguration configuration)");
        sb.AppendLine("        {");
        sb.AppendLine("            Configuration = configuration;");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        public IConfiguration Configuration { get; }");
        sb.AppendLine();
        sb.AppendLine("        public void ConfigureServices(IServiceCollection services)");
        sb.AppendLine("        {");
        sb.AppendLine("            services.AddApplication();");
        sb.AppendLine("            services.AddInfrastructure(Configuration);");

        if (options.ProjectType == ProjectType.WebApi)
        {
            sb.AppendLine("            services.AddControllers();");
            if (useSwagger)
            {
                if (HasAuthentication(fragments))
                    sb.AppendLine("            services.AddSwaggerGen(options => options.AddJwtBearerSecurity());");
                else
                    sb.AppendLine("            services.AddSwaggerGen();");
            }
        }
        else
        {
            sb.AppendLine("            services.AddControllersWithViews();");
        }

        foreach (var line in fragments.ConfigureServices)
            sb.AppendLine("            " + line.TrimStart());

        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)");
        sb.AppendLine("        {");

        foreach (var line in fragments.ConfigurePipelineEarly)
            sb.AppendLine("            " + line.TrimStart().Replace("app.", "app."));

        // Normalize WebApplication-style fragments for IApplicationBuilder where needed
        if (options.ProjectType == ProjectType.WebApi)
        {
            sb.AppendLine("            if (env.IsDevelopment())");
            sb.AppendLine("            {");
            if (useSwagger)
            {
                sb.AppendLine("                app.UseSwagger();");
                sb.AppendLine("                app.UseSwaggerUI(c => c.SwaggerEndpoint(\"/swagger/v1/swagger.json\", \"API v1\"));");
            }
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            app.UseHttpsRedirection();");
        }
        else
        {
            sb.AppendLine("            if (!env.IsDevelopment())");
            sb.AppendLine("            {");
            sb.AppendLine("                app.UseExceptionHandler(\"/Home/Error\");");
            sb.AppendLine("                app.UseHsts();");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            app.UseHttpsRedirection();");
            sb.AppendLine("            app.UseStaticFiles();");
        }

        foreach (var line in fragments.ConfigurePipeline)
        {
            var normalized = NormalizeLegacyPipelineLine(line);
            if (!string.IsNullOrWhiteSpace(normalized))
                sb.AppendLine("            " + normalized);
        }

        sb.AppendLine("            app.UseRouting();");
        if (HasAuthentication(fragments))
        {
            sb.AppendLine("            app.UseAuthentication();");
            sb.AppendLine("            app.UseAuthorization();");
        }

        foreach (var line in fragments.ConfigurePipelineLate)
        {
            var normalized = NormalizeLegacyPipelineLine(line);
            if (!string.IsNullOrWhiteSpace(normalized))
                sb.AppendLine("            " + normalized);
        }

        sb.AppendLine("            app.UseEndpoints(endpoints =>");
        sb.AppendLine("            {");
        if (options.ProjectType == ProjectType.WebApi)
        {
            sb.AppendLine("                endpoints.MapControllers();");
        }
        else
        {
            sb.AppendLine("                endpoints.MapControllerRoute(");
            sb.AppendLine("                    name: \"default\",");
            sb.AppendLine("                    pattern: \"{controller=Home}/{action=Index}/{id?}\");");
        }

        foreach (var line in fragments.EndpointMaps)
        {
            var mapped = line.Trim()
                .Replace("app.MapHealthChecks", "endpoints.MapHealthChecks")
                .Replace("app.MapGet", "endpoints.MapGet");
            sb.AppendLine("                " + mapped);
        }

        sb.AppendLine("            });");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return DeduplicateUsings(sb.ToString());
    }

    private static string NormalizeLegacyPipelineLine(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.StartsWith("app.Map", StringComparison.Ordinal))
            return string.Empty;

        return trimmed;
    }

    private static bool HasAuthentication(HostFragments fragments) =>
        fragments.ConfigureServices.Any(l =>
            l.Contains("AddAuthentication", StringComparison.Ordinal));

    private static string DeduplicateUsings(string source)
    {
        var lines = source.Replace("\r\n", "\n").Split('\n').ToList();
        var usings = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        foreach (var line in lines)
        {
            if (line.StartsWith("using ", StringComparison.Ordinal) && line.EndsWith(';'))
            {
                if (!usings.Add(line))
                    continue;
            }
            result.Add(line);
        }
        return string.Join(Environment.NewLine, result);
    }
}

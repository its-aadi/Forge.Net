using FluentAssertions;
using Forge.Net.Core.Generation;
using Forge.Net.Core.Models;
using Forge.Net.Core.Templating;

namespace Forge.Net.Core.Tests;

public class TemplateRendererTests
{
    [Fact]
    public void Render_Preserves_Member_Names()
    {
        var result = TemplateRenderer.Render("Hello {{ ProjectName }}!", new { ProjectName = "Acme" });
        result.Should().Be("Hello Acme!");
    }

    [Fact]
    public void Render_Invalid_Template_Throws()
    {
        var act = () => TemplateRenderer.Render("{{ for x in }}", new { });
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Template parse error:*");
    }
}

public class HostComposerTests
{
    private static ScaffoldOptions Opts(ProjectType type, TargetFrameworkId tfm = TargetFrameworkId.Net8) =>
        TestHelpers.Options(projectType: type, tfm: tfm, outputFolder: TestHelpers.CreateTempDir());

    [Fact]
    public void Modern_WebApi_With_Swagger_Without_Auth()
    {
        var fragments = new HostFragments();
        fragments.Usings.Add("System");
        fragments.ConfigureServices.Add("builder.Services.AddCors();");
        fragments.ConfigurePipelineEarly.Add("app.UseMiddleware<X>();");
        fragments.ConfigurePipeline.Add("app.UseCors();");
        fragments.ConfigurePipelineLate.Add("app.UseRateLimiter();");
        fragments.EndpointMaps.Add("app.MapHealthChecks(\"/health\");");

        var code = HostComposer.ComposeModernProgram(Opts(ProjectType.WebApi), fragments, useSwagger: true);
        code.Should().Contain("AddControllers");
        code.Should().Contain("AddSwaggerGen();");
        code.Should().NotContain("AddJwtBearerSecurity");
        code.Should().Contain("UseSwagger");
        code.Should().Contain("MapControllers");
        code.Should().Contain("MapHealthChecks");
        code.Should().NotContain("UseAuthentication");
    }

    [Fact]
    public void Modern_WebApi_With_Auth_Swagger()
    {
        var fragments = new HostFragments();
        fragments.ConfigureServices.Add("builder.Services.AddAuthentication();");
        var code = HostComposer.ComposeModernProgram(Opts(ProjectType.WebApi), fragments, useSwagger: true);
        code.Should().Contain("AddJwtBearerSecurity");
        code.Should().Contain("UseAuthentication");
        code.Should().Contain("UseAuthorization");
    }

    [Fact]
    public void Modern_WebApi_Without_Swagger()
    {
        var code = HostComposer.ComposeModernProgram(Opts(ProjectType.WebApi), new HostFragments(), useSwagger: false);
        code.Should().Contain("if (app.Environment.IsDevelopment())");
        code.Should().NotContain("UseSwagger");
        code.Should().NotContain("AddSwaggerGen");
    }

    [Fact]
    public void Modern_Mvc()
    {
        var fragments = new HostFragments();
        fragments.ConfigureServices.Add("builder.Services.AddAuthentication();");
        var code = HostComposer.ComposeModernProgram(Opts(ProjectType.Mvc), fragments, useSwagger: false);
        code.Should().Contain("AddControllersWithViews");
        code.Should().Contain("UseStaticFiles");
        code.Should().Contain("UseExceptionHandler");
        code.Should().Contain("MapControllerRoute");
        code.Should().Contain("UseAuthentication");
    }

    [Fact]
    public void Deduplicates_Usings()
    {
        var fragments = new HostFragments();
        fragments.Usings.Add("System");
        fragments.Usings.Add("System");
        var code = HostComposer.ComposeModernProgram(Opts(ProjectType.WebApi), fragments, true);
        code.Split('\n').Count(l => l.Trim() == "using System;").Should().Be(1);
    }

    [Fact]
    public void Legacy_Program_Includes_HostBuilder_Extensions()
    {
        var fragments = new HostFragments();
        fragments.Usings.Add("Serilog");
        fragments.HostBuilderExtensions.Add(".UseSerilog()");
        var code = HostComposer.ComposeLegacyProgram(Opts(ProjectType.WebApi, TargetFrameworkId.Net5), fragments);
        code.Should().Contain("UseSerilog");
        code.Should().Contain("UseStartup<Startup>");
        code.Should().Contain("CreateHostBuilder");
    }

    [Fact]
    public void Legacy_Startup_WebApi_With_Swagger_And_Auth()
    {
        var fragments = new HostFragments();
        fragments.ConfigureServices.Add("services.AddAuthentication();");
        fragments.ConfigurePipelineEarly.Add("app.UseMiddleware<E>();");
        fragments.ConfigurePipeline.Add("app.UseCors();");
        fragments.ConfigurePipeline.Add("app.MapSomething();"); // dropped
        fragments.ConfigurePipelineLate.Add("app.UseRateLimiter();");
        fragments.ConfigurePipelineLate.Add("app.MapDrop();"); // dropped
        fragments.EndpointMaps.Add("app.MapHealthChecks(\"/health\");");
        fragments.EndpointMaps.Add("app.MapGet(\"/\", () => \"ok\");");

        var code = HostComposer.ComposeLegacyStartup(Opts(ProjectType.WebApi, TargetFrameworkId.Net5), fragments, useSwagger: true);
        code.Should().Contain("AddControllers");
        code.Should().Contain("AddJwtBearerSecurity");
        code.Should().Contain("UseSwagger");
        code.Should().Contain("SwaggerEndpoint");
        code.Should().Contain("UseAuthentication");
        code.Should().Contain("endpoints.MapControllers");
        code.Should().Contain("endpoints.MapHealthChecks");
        code.Should().Contain("endpoints.MapGet");
        code.Should().Contain("UseCors");
        code.Should().NotContain("app.MapSomething");
        code.Should().NotContain("app.MapDrop");
    }

    [Fact]
    public void Legacy_Startup_WebApi_Without_Swagger()
    {
        var code = HostComposer.ComposeLegacyStartup(
            Opts(ProjectType.WebApi, TargetFrameworkId.NetCore31), new HostFragments(), useSwagger: false);
        code.Should().Contain("AddControllers");
        code.Should().NotContain("UseSwagger");
        code.Should().NotContain("AddSwaggerGen");
    }

    [Fact]
    public void Legacy_Startup_WebApi_Swagger_Without_Auth()
    {
        var code = HostComposer.ComposeLegacyStartup(
            Opts(ProjectType.WebApi, TargetFrameworkId.Net5), new HostFragments(), useSwagger: true);
        code.Should().Contain("services.AddSwaggerGen();");
        code.Should().NotContain("AddJwtBearerSecurity");
    }

    [Fact]
    public void DeduplicateUsings_Drops_Duplicate_Hardcoded_Usings()
    {
        var fragments = new HostFragments();
        fragments.Usings.Add("Microsoft.AspNetCore.Builder");
        fragments.Usings.Add("Microsoft.Extensions.Hosting");
        var code = HostComposer.ComposeModernProgram(Opts(ProjectType.WebApi), fragments, true);
        code.Split('\n').Count(l => l.Trim() == "using Microsoft.AspNetCore.Builder;").Should().Be(1);
        code.Split('\n').Count(l => l.Trim() == "using Microsoft.Extensions.Hosting;").Should().Be(1);
    }

    [Fact]
    public void Legacy_Startup_Mvc()
    {
        var fragments = new HostFragments();
        fragments.ConfigureServices.Add("services.AddAuthentication();");
        var code = HostComposer.ComposeLegacyStartup(
            Opts(ProjectType.Mvc, TargetFrameworkId.Net5), fragments, useSwagger: false);
        code.Should().Contain("AddControllersWithViews");
        code.Should().Contain("UseStaticFiles");
        code.Should().Contain("MapControllerRoute");
        code.Should().Contain("UseAuthentication");
    }
}

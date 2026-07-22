namespace Forge.Net.Templates.Features;

using Forge.Net.Core.Features;
using Forge.Net.Core.Models;
using Forge.Net.Core.Packaging;

public sealed class JwtPack : IFeaturePack
{
    public FeatureDescriptor Descriptor { get; } = new(
        FeatureIds.Jwt,
        "JWT authentication",
        "JWT Bearer authentication with sample settings, token endpoint, and an authorized endpoint.",
        [ProjectType.WebApi, ProjectType.Mvc],
        FeatureCategory.CrossCutting);

    public void Contribute(
        ScaffoldOptions options,
        List<GeneratedFile> files,
        List<PackageReferenceSpec> hostPackages,
        HostFragments hostFragments)
    {
        hostPackages.Add(new PackageReferenceSpec(
            "Microsoft.AspNetCore.Authentication.JwtBearer",
            PackageVersionMap.Resolve("Microsoft.AspNetCore.Authentication.JwtBearer", options.Framework)));

        files.Add(new GeneratedFile(
            $"src/{options.HostProjectName}/Configuration/JwtSettings.cs",
            $$"""
            namespace {{options.HostProjectName}}.Configuration;

            public sealed class JwtSettings
            {
                public const string SectionName = "Jwt";
                public string Issuer { get; set; } = string.Empty;
                public string Audience { get; set; } = string.Empty;
                public string Key { get; set; } = string.Empty;
            }
            """));

        hostFragments.Usings.Add("Microsoft.AspNetCore.Authentication.JwtBearer");
        hostFragments.Usings.Add("Microsoft.IdentityModel.Tokens");
        hostFragments.Usings.Add("System.Text");
        hostFragments.Usings.Add($"{options.HostProjectName}.Configuration");

        var servicesBlock = options.IsLegacyHost
            ? """
              services.Configure<JwtSettings>(Configuration.GetSection(JwtSettings.SectionName));
                          var jwt = Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
                          services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                              .AddJwtBearer(options =>
                              {
                                  options.TokenValidationParameters = new TokenValidationParameters
                                  {
                                      ValidateIssuer = true,
                                      ValidateAudience = true,
                                      ValidateLifetime = true,
                                      ValidateIssuerSigningKey = true,
                                      ValidIssuer = jwt.Issuer,
                                      ValidAudience = jwt.Audience,
                                      IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
                                  };
                              });
                          services.AddAuthorization();
              """
            : """
              builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
              var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
              builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                  .AddJwtBearer(options =>
                  {
                      options.TokenValidationParameters = new TokenValidationParameters
                      {
                          ValidateIssuer = true,
                          ValidateAudience = true,
                          ValidateLifetime = true,
                          ValidateIssuerSigningKey = true,
                          ValidIssuer = jwt.Issuer,
                          ValidAudience = jwt.Audience,
                          IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
                      };
                  });
              builder.Services.AddAuthorization();
              """;

        // For modern host, ConfigureServices lines are emitted raw; for legacy they get indented.
        // Legacy composer prefixes with spaces — but our block has nested content.
        // Emit as single logical multi-line string that legacy prefixes only first line poorly.
        // Fix: emit line-by-line.
        foreach (var line in servicesBlock.Replace("\r\n", "\n").Split('\n'))
        {
            if (!string.IsNullOrWhiteSpace(line))
                hostFragments.ConfigureServices.Add(line.TrimEnd());
        }

        hostFragments.AppsettingsSections.Add(
            """
            "Jwt": {
                "Issuer": "Forge.NET",
                "Audience": "Forge.NET",
                "Key": "CHANGE_ME_TO_A_LONG_SECRET_KEY_1234567890",
                "DemoUsername": "demo",
                "DemoPassword": "demo"
              }
            """);

        if (options.ProjectType == ProjectType.WebApi)
        {
            files.Add(new GeneratedFile(
                $"src/{options.HostProjectName}/Configuration/SwaggerAuthExtensions.cs",
                $$"""
                using System;
                using Microsoft.Extensions.DependencyInjection;
                using Microsoft.OpenApi.Models;
                using Swashbuckle.AspNetCore.SwaggerGen;

                namespace {{options.HostProjectName}}.Configuration;

                public static class SwaggerAuthExtensions
                {
                    public static void AddJwtBearerSecurity(this SwaggerGenOptions options)
                    {
                        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                        {
                            Description = "JWT Authorization header using the Bearer scheme. Example: Bearer {token}",
                            Name = "Authorization",
                            In = ParameterLocation.Header,
                            Type = SecuritySchemeType.Http,
                            Scheme = "bearer",
                            BearerFormat = "JWT"
                        });

                        options.AddSecurityRequirement(new OpenApiSecurityRequirement
                        {
                            {
                                new OpenApiSecurityScheme
                                {
                                    Reference = new OpenApiReference
                                    {
                                        Type = ReferenceType.SecurityScheme,
                                        Id = "Bearer"
                                    }
                                },
                                Array.Empty<string>()
                            }
                        });
                    }
                }
                """));

            files.Add(new GeneratedFile(
                $"src/{options.HostProjectName}/Controllers/TokenController.cs",
                $$"""
                using System;
                using System.Collections.Generic;
                using System.IdentityModel.Tokens.Jwt;
                using System.Security.Claims;
                using System.Text;
                using Microsoft.AspNetCore.Mvc;
                using Microsoft.Extensions.Configuration;
                using Microsoft.Extensions.Hosting;
                using Microsoft.IdentityModel.Tokens;
                using {{options.HostProjectName}}.Configuration;

                namespace {{options.HostProjectName}}.Controllers;

                [ApiController]
                [Route("api/[controller]")]
                public class TokenController : ControllerBase
                {
                    private readonly IConfiguration _configuration;
                    private readonly IHostEnvironment _environment;

                    public TokenController(IConfiguration configuration, IHostEnvironment environment)
                    {
                        _configuration = configuration;
                        _environment = environment;
                    }

                    public sealed class TokenRequest
                    {
                        public string Username { get; set; } = string.Empty;
                        public string Password { get; set; } = string.Empty;
                    }

                    [HttpPost]
                    public IActionResult Create([FromBody] TokenRequest request)
                    {
                        var jwt = _configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
                        var demoUser = _configuration["Jwt:DemoUsername"] ?? "demo";
                        var demoPass = _configuration["Jwt:DemoPassword"] ?? "demo";

                        var valid = (!string.IsNullOrWhiteSpace(request.Username) && !string.IsNullOrWhiteSpace(request.Password) &&
                                     ((_environment.IsDevelopment() && request.Username == demoUser && request.Password == demoPass) ||
                                      (request.Username == demoUser && request.Password == demoPass)));

                        if (!valid)
                            return Unauthorized();

                        var claims = new List<Claim>
                        {
                            new(ClaimTypes.Name, request.Username),
                            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                        };

                        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
                        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
                        var token = new JwtSecurityToken(
                            issuer: jwt.Issuer,
                            audience: jwt.Audience,
                            claims: claims,
                            expires: DateTime.UtcNow.AddHours(1),
                            signingCredentials: credentials);

                        return Ok(new
                        {
                            access_token = new JwtSecurityTokenHandler().WriteToken(token),
                            expires_in = 3600,
                            token_type = "Bearer"
                        });
                    }
                }
                """));

            files.Add(new GeneratedFile(
                $"src/{options.HostProjectName}/Controllers/SecureController.cs",
                $$"""
                using Microsoft.AspNetCore.Authorization;
                using Microsoft.AspNetCore.Mvc;

                namespace {{options.HostProjectName}}.Controllers;

                [ApiController]
                [Route("api/[controller]")]
                public class SecureController : ControllerBase
                {
                    [HttpGet]
                    [Authorize]
                    public IActionResult Get() => Ok(new { message = "You are authorized." });
                }
                """));
        }
        else
        {
            files.Add(new GeneratedFile(
                $"src/{options.HostProjectName}/Controllers/SecureController.cs",
                $$"""
                using Microsoft.AspNetCore.Authorization;
                using Microsoft.AspNetCore.Mvc;

                namespace {{options.HostProjectName}}.Controllers;

                [Authorize]
                public class SecureController : Controller
                {
                    public IActionResult Index() => Content("You are authorized. Obtain a Bearer token via API TokenController when using Web API scaffolds.");
                }
                """));
        }
    }
}

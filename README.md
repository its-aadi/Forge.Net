# Forge.NET

Windows WPF wizard (and CLI) that scaffolds a **Clean Architecture** ASP.NET Core **Web API** or **MVC** solution with optional integrations.

## Run the wizard

```bash
dotnet run --project src/Forge.Net.App
```

## Run the CLI

```bash
dotnet run --project src/Forge.Net.Cli -- --name MyApi --path C:\src --type WebApi --tfm net8.0 --preset ApiProduction --build
dotnet run --project src/Forge.Net.Cli -- --name MyMvc --path C:\src --type Mvc --tfm net10.0 --preset InternalService
dotnet run --project src/Forge.Net.Cli -- --name MyApi --path C:\src --type WebApi --tfm net8.0 --features serilog,jwt,health,docker
```

## Wizard steps

1. Project name and output folder  
2. Project type (Web API or MVC)  
3. Target framework (.NET Core 3.1 through .NET 10)  
4. Preset + integrations  
5. Create (optional restore/build)

## Feature packs

Exception middleware, response wrapper, Serilog, JWT (+ token endpoint), API versioning, CORS, health checks, FluentValidation, MediatR, EF Core (InMemory), rate limiting (.NET 7+), Docker, unit tests.

## Presets

- **Minimal** — baseline only  
- **API Production** — production-oriented API packs  
- **Internal Service** — Exception, Serilog, Health, FluentValidation, MediatR, EF Core  

## Solution layout

| Project | Role |
|---------|------|
| `Forge.Net.App` | WPF wizard UI |
| `Forge.Net.Cli` | Command-line scaffolder |
| `Forge.Net.Core` | Options, presets, feature registry, generator |
| `Forge.Net.Templates` | Baseline templates and feature packs |
| `Forge.Net.Core.Tests` | Unit tests |

## Tests

```bash
dotnet test
```

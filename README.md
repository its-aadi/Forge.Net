# Forge.NET

Windows WPF wizard (and CLI) that scaffolds a **Clean Architecture** ASP.NET Core **Web API** or **MVC** solution with optional integrations.

## Run the wizard

```bash
dotnet run --project src/Forge.Net.App
```

The app opens on a **home screen** with:
- **Create new project** — 5-step setup wizard (unchanged behavior)
- **Open existing solution** — task hub for repetitive code generation on Forge-scaffolded projects
- **Recent projects** — last opened solutions

## Run the CLI

```bash
# Scaffold (legacy flat args still supported)
dotnet run --project src/Forge.Net.Cli -- --name MyApi --path C:\src --type WebApi --tfm net8.0 --preset ApiProduction --build
dotnet run --project src/Forge.Net.Cli -- scaffold --name MyApi --path C:\src --type WebApi --tfm net8.0 --preset ApiProduction --build

# Analyze an existing solution
dotnet run --project src/Forge.Net.Cli -- analyze --solution C:\src\MyApp\MyApp.sln

# Repetitive tasks
dotnet run --project src/Forge.Net.Cli -- task entity --solution C:\src\MyApp\MyApp.sln --name Product --props "Id:int,Name:string,Price:decimal"
dotnet run --project src/Forge.Net.Cli -- task crud --solution C:\src\MyApp\MyApp.sln --name Product --props "Id:int,Name:string"
dotnet run --project src/Forge.Net.Cli -- task mediatr --solution C:\src\MyApp\MyApp.sln --name ArchiveProduct --kind Command
dotnet run --project src/Forge.Net.Cli -- task controller --solution C:\src\MyApp\MyApp.sln --name Products --entity Product
dotnet run --project src/Forge.Net.Cli -- task dto-validator --solution C:\src\MyApp\MyApp.sln --name CreateProduct --props "Name:string"
dotnet run --project src/Forge.Net.Cli -- task repository --solution C:\src\MyApp\MyApp.sln --name Product
dotnet run --project src/Forge.Net.Cli -- task ef-configuration --solution C:\src\MyApp\MyApp.sln --name Product --props "Id:int,Name:string"
dotnet run --project src/Forge.Net.Cli -- task add-feature --solution C:\src\MyApp\MyApp.sln --name mediatr
```

## Wizard steps

1. Project name and output folder  
2. Project type (Web API or MVC)  
3. Target framework (.NET Core 3.1 through .NET 10)  
4. Preset + integrations  
5. Create (optional restore/build)

## Repetitive tasks (Phase 2)

After opening a Forge-scaffolded solution, run tasks from the task hub or CLI:

| Task | Description |
|------|-------------|
| Add Entity | Domain entity + optional EF DbSet patch |
| Add DTO + Validator | Application DTO with FluentValidation |
| Add MediatR Feature | Single command or query with handler |
| Add Controller | Web API or MVC controller scaffold |
| Add CRUD Bundle | Entity, wired MediatR+EF handlers, DTOs, validators, REST controller |
| Add Repository | EF repository interface + implementation |
| Add EF Configuration | Fluent API configuration + OnModelCreating |
| Add Feature to Project | Add integration pack to an existing solution |

Setup wizard supports **custom presets** (saved to `%AppData%/Forge.Net/presets.json`).

## Distribution

```bash
dotnet pack src/Forge.Net.Cli/Forge.Net.Cli.csproj -c Release -o artifacts/cli
dotnet tool install --global --add-source artifacts/cli Forge.Net.Cli

powershell -File installer/build-release.ps1
```

Release workflow: [`.github/workflows/release.yml`](.github/workflows/release.yml) (on `v*` tags).  
Windows installer script: [`installer/forge-setup.iss`](installer/forge-setup.iss).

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

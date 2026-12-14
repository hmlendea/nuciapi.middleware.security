# Repository structure

## Source tree layout

```
NuciAPI.Middleware.Security.slnx
NuciAPI.Middleware.Security/
  AssemblyInfo.cs
  GeolocationBlacklistMiddleware.cs
  GeolocationBlacklistSettings.cs
  GeolocationWhitelistMiddleware.cs
  GeolocationWhitelistSettings.cs
  HeaderValidationMiddleware.cs
  NuciApiMiddlewareSecurityExtensions.cs
  NuciAPI.Middleware.Security.csproj
  ReplayProtectionMiddleware.cs
  RequestAlreadyProcessedException.cs
  ScannerProtectionMiddleware.cs
NuciAPI.Middleware.Security.ArchitectureTests/
  NuciAPI.Middleware.Security.ArchitectureTests.csproj
  DependencyTests.cs
  ProductionAssemblyTests.cs
  ProjectConventionTests.cs
  SourceFileConventionTests.cs
NuciAPI.Middleware.Security.IntegrationTests/
  NuciAPI.Middleware.Security.IntegrationTests.csproj
  MiddlewarePipelineIntegrationTests.cs
NuciAPI.Middleware.Security.UnitTests/
  NuciAPI.Middleware.Security.UnitTests.csproj
  GeolocationBlacklistMiddlewareTests.cs
  GeolocationWhitelistMiddlewareTests.cs
  HeaderValidationMiddlewareTests.cs
  ReplayProtectionMiddlewareTests.cs
  RequestAlreadyProcessedExceptionTests.cs
  ScannerProtectionMiddlewareTests.cs
.github/workflows/
  dotnet.yml
  github-release.yml
  nuget-release.yml
  security.yml
docs/
ARCHITECTURE.md
CODE_OF_CONDUCT.md
CONTRIBUTING.md
LICENSE
PRIVACY.md
README.md
SECURITY.md
```

## Module organisation

| Module | Path | Responsibility |
|--------|------|----------------|
| Production library | `NuciAPI.Middleware.Security/` | Public extension facade, middleware policies, duplicate exception. |
| Architecture tests | `NuciAPI.Middleware.Security.ArchitectureTests/` | ArchUnit-based dependency, project, source, and production-assembly conventions. |
| Integration tests | `NuciAPI.Middleware.Security.IntegrationTests/` | NUnit and ASP.NET Core TestHost tests covering the hosted middleware pipeline and HTTP responses. |
| Unit tests | `NuciAPI.Middleware.Security.UnitTests/` | NUnit tests covering validation, replay, scanner, exception, and registration behaviour. |

## Directory conventions

- `NuciAPI.Middleware.Security/`: distributable source files and project manifest.
- Production source uses explicit namespace blocks and explicit using directives (`ImplicitUsings` disabled).
- Production classes are `internal sealed`; `AssemblyInfo.cs` supplies `InternalsVisibleTo` for the unit test assembly.
- Test assemblies are `IsPackable=false`, `IsTestProject=true`, and reference the production project only.

## Documentation map

- [Home](./INDEX.md)
- [Repository overview](./repository-overview.md)
- [Quick start](./quick-start.md)
- [Architecture](./architecture.md)
- [Behaviour](./behaviour.md)
- [Components](./components.md)
- [Dependencies](./dependencies.md)
- [State and persistence](./state-and-persistence.md)
- [Testing](./testing.md)
- [Troubleshooting](./troubleshooting.md)

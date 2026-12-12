# Dependencies

## Internal dependencies

| Dependency | Relationship |
|-----------|--------------|
| `NuciAPI.Middleware.Security.ArchitectureTests` | References production project (tests only). |
| `NuciAPI.Middleware.Security.IntegrationTests` | References production project and ASP.NET Core TestHost (tests only). |
| `NuciAPI.Middleware.Security.UnitTests` | References production project (tests only). |

## External runtime dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| `Microsoft.AspNetCore.App` | framework | Middleware, `HttpContext`, `IMemoryCache`, DI abstractions. |
| `NuciAPI.Middleware` | 2.0.2 | `NuciApiMiddleware` base class, `NuciApiHeaderNames`, helpers. |
| `NuciWeb.Geolocation` | 1.0.0 | IP geolocation lookup and country-code results. |
| `NuciWeb.HTTP` | 1.7.3 | `NetworkUtils.GetHostnames` default resolver. |

## External development/testing dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| `Microsoft.AspNetCore.TestHost` | 10.0.15 | In-memory hosted middleware pipeline for integration tests. |
| `Microsoft.CodeAnalysis.CSharp` | 4.13.0 | Roslyn analysis used by architecture tests. |
| `Microsoft.NET.Test.Sdk` | 18.3.0 | .NET test host execution. |
| `Moq` | 4.20.72 | Test doubles. |
| `NUnit` | 4.5.1 | Unit testing framework. |
| `NUnit3TestAdapter` | 6.2.0 | NUnit discovery/execution. |
| `TngTech.ArchUnitNET` | 0.13.5 | Architecture rules. |
| `TngTech.ArchUnitNET.NUnit` | 0.13.5 | ArchUnit NUnit integration. |

## Dependency direction

- Consumer application → `NuciAPI.Middleware.Security` (public surface).
- `NuciAPI.Middleware.Security` → upstream `NuciAPI.Middleware`, `NuciWeb.HTTP`, ASP.NET Core abstractions.
- Test projects → `NuciAPI.Middleware.Security` (no reverse references).

Endpoint implementations never enter the dependency graph of the library itself.

## Runtime dependency boundaries

- Policy components may use framework abstractions and injected collaborators, but must not depend on endpoint implementations or consumer domain types.
- Cross-request state stays behind `IMemoryCache`.
- Exception-to-response translation stays outside the library.

## Upgrade impact

Bumping `NuciAPI.Middleware` or `NuciWeb.HTTP` minor versions may change base middleware or resolver behaviour; verify the compatibility contracts before release (see root [`ARCHITECTURE.md`](../ARCHITECTURE.md) and `SECURITY.md`).

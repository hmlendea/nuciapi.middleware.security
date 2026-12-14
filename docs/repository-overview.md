# Repository overview

`NuciAPI.Middleware.Security` is an ASP.NET Core middleware library for .NET 10 that adds opt-in request protections to consuming APIs. The package implements five independent protection concerns:

- **Header validation** — rejects requests missing or malformed client ID, request ID, and timestamp headers.
- **Replay protection** — rejects duplicate requests and timestamps outside a five-minute freshness window.
- **Geolocation whitelisting** — resolves the client IP to a country and returns HTTP `403 Forbidden` unless that country is configured as permitted.
- **Geolocation blacklisting** — resolves the client IP to a country and returns HTTP `403 Forbidden` when that country is configured as blocked.
- **Scanner protection** — detects recognised scanner signatures in paths, queries, headers, user agents, client hints, and resolved hostnames, then temporarily bans the client IP for ten hours with an HTTP `403 Forbidden` response.

## Scope

- Primary artefact: `Nuci.Middleware.Security` NuGet package targeting `net10.0`, distributed as a library.
- Consumers: ASP.NET Core API applications that register and route the middleware.
- Boundaries owned by the consumer: process startup, dependency injection, middleware ordering, exception-to-response mapping, reverse-proxy/trusted-header configuration, endpoint execution.

## Entry points

| Entry point | Role |
|-------------|------|
| `NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationWhitelist` | Registers geolocation lookup, whitelist settings, and cache (`IMemoryCache`) in DI. |
| `NuciApiMiddlewareSecurityExtensions.AddNuciApiGeolocationBlacklist` | Registers geolocation lookup, blacklist settings, and cache (`IMemoryCache`) in DI. |
| `NuciApiMiddlewareSecurityExtensions.AddNuciApiScannerProtection` | Registers scanner cache (`IMemoryCache`) in DI. |
| `NuciApiMiddlewareSecurityExtensions.AddNuciApiReplayProtection` | Registers replay cache (`IMemoryCache`) in DI. |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiGeolocationWhitelist` | Inserts `GeolocationWhitelistMiddleware` into the pipeline. |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiGeolocationBlacklist` | Inserts `GeolocationBlacklistMiddleware` into the pipeline. |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiScannerProtection` | Inserts `ScannerProtectionMiddleware` into the pipeline. |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiHeaderValidation` | Inserts `HeaderValidationMiddleware` into the pipeline. |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiReplayProtection` | Inserts `ReplayProtectionMiddleware` into the pipeline. |

## Deployment context

The package is included from NuGet and compiles inside the consuming ASP.NET Core process. It does not run independently, expose a port, or maintain its own process. All security state is process-local `IMemoryCache` and is lost on process restart. See [architecture](./architecture.md), [state and persistence](./state-and-persistence.md), and [deployment](./build-and-deployment.md) for more detail.

## Distribution

- GitHub repository: https://github.com/hmlendea/nuciapi.middleware.security
- NuGet package: https://nuget.org/packages/NuciAPI.Middleware.Security
- Default branch: `master`
- Licence: GNU General Public License version 3 or later (see root `LICENSE`).

# Testing

## Strategy

Automated tests are organised into three projects and run through the .NET test host.

| Project | Framework | Focus |
|---------|-----------|-------|
| `NuciAPI.Middleware.Security.ArchitectureTests` | NUnit + ArchUnit + Roslyn | Dependency direction, project placement, production-assembly closure, using-directive and namespace placement conventions. |
| `NuciAPI.Middleware.Security.IntegrationTests` | NUnit + ASP.NET Core TestHost | Hosted middleware-pipeline responses, registration, ordering, endpoint delegation, validation failures, replay rejection, scanner bans, and safe/blocked paths. |
| `NuciAPI.Middleware.Security.UnitTests` | NUnit + Moq | Unit-level policy branches, request delegation, cache-backed duplicate/ban behaviour, exception message and guards, hostname resolver substitution, null guards. |

## Commands

```bash
dotnet test NuciAPI.Middleware.Security.slnx
dotnet build NuciAPI.Middleware.Security.slnx
```

## Coverage

- Middleware registration facade.
- Header validation (valid and each invalid case).
- Replay protection (skew, duplicate, expiry, null guard, forwarding).
- Geolocation whitelisting (permitted and non-permitted countries, configurable lookup-failure behaviour, cached decisions, and safe forwarding).
- Geolocation blacklisting (blocked and non-blocked countries, configurable lookup-failure behaviour, cached decisions, and safe forwarding).
- Scanner protection (banned-IP short-circuit, resource/query/path/header/user-agent/client-hint rules, root-request special-case, hostname blocking, safe forwarding).
- `RequestAlreadyProcessedException` message.
- Architecture and project conventions.

## Known gaps

The suite does not provide a distributed-cache test, proxy-forwarding integration test, or observability verification. Those remain consumer-level responsibilities. See root [`ARCHITECTURE.md`](../ARCHITECTURE.md) `Testing and Verification` for the canonical verification statement.

## Test doubles

Tests may replace hostname resolution via the internal `ScannerProtectionMiddleware` constructor, allowing deterministic scanner decisions. `Moq` is used for other doubles; `IMemoryCache` is exercised in-process.
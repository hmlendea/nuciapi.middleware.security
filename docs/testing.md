# Testing

## Strategy

Automated tests are organised into two projects and run through the .NET test host.

| Project | Framework | Focus |
|---------|-----------|-------|
| `NuciAPI.Middleware.Security.UnitTests` | NUnit + Moq | Unit-level policy branches, request delegation, cache-backed duplicate/ban behaviour, exception message and guards, hostname resolver substitution, null guards. |
| `NuciAPI.Middleware.Security.ArchitectureTests` | NUnit + ArchUnit + Roslyn | Dependency direction, project placement, production-assembly closure, using-directive and namespace placement conventions. |

## Commands

```bash
dotnet test NuciAPI.Middleware.Security.sln
dotnet build NuciAPI.Middleware.Security.sln
```

## Coverage

- Middleware registration facade.
- Header validation (valid and each invalid case).
- Replay protection (skew, duplicate, expiry, null guard, forwarding).
- Scanner protection (banned-IP short-circuit, resource/query/path/header/user-agent/client-hint rules, root-request special-case, hostname blocking, safe forwarding).
- `RequestAlreadyProcessedException` message.
- Architecture and project conventions.

## Known gaps

The suite does not provide a hosted end-to-end test, distributed-cache test, proxy-forwarding integration test, or observability verification. Those remain consumer-level responsibilities. See root [`ARCHITECTURE.md`](../ARCHITECTURE.md) `Testing and Verification` for the canonical verification statement.

## Test doubles

Tests may replace hostname resolution via the internal `ScannerProtectionMiddleware` constructor, allowing deterministic scanner decisions. `Moq` is used for other doubles; `IMemoryCache` is exercised in-process.
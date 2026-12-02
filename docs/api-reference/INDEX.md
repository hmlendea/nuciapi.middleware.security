# API reference

This library is an ASP.NET Core middleware library; it exposes no controllers, actions, or HTTP endpoints.

## Public API surface

The public surface is a static extension-method facade plus one public exception type:

| Symbol | Kind | Signature |
|--------|------|-----------|
| `NuciApiMiddlewareSecurityExtensions.AddNuciApiScannerProtection` | Extension method | `IServiceCollection AddNuciApiScannerProtection(IServiceCollection services)` |
| `NuciApiMiddlewareSecurityExtensions.AddNuciApiReplayProtection` | Extension method | `IServiceCollection AddNuciApiReplayProtection(IServiceCollection services)` |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiHeaderValidation` | Extension method | `IApplicationBuilder UseNuciApiHeaderValidation(IApplicationBuilder app)` |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiScannerProtection` | Extension method | `IApplicationBuilder UseNuciApiScannerProtection(IApplicationBuilder app)` |
| `NuciApiMiddlewareSecurityExtensions.UseNuciApiReplayProtection` | Extension method | `IApplicationBuilder UseNuciApiReplayProtection(IApplicationBuilder app)` |
| `RequestAlreadyProcessedException` | Class | `RequestAlreadyProcessedException(string requestId)` |

Internal (test-visible via `InternalsVisibleTo`): `HeaderValidationMiddleware`, `ReplayProtectionMiddleware`, `ScannerProtectionMiddleware`, `NuciApiMiddleware` base inherited from `NuciAPI.Middleware`.

## Version

Package version `1.0.7`; target framework `net10.0`.

## Related

- [Behaviour and flows](./behaviour.md)
- [Components](./components.md)
- [Architecture](./architecture.md)
- [Error handling](./error-handling.md)

# Integrations

## Integrated external systems

| Integration | Compatibility | Purpose | Required |
|-------------|---------------|---------|----------|
| `NuciAPI.Middleware` | 2.0.2 | Base middleware contract and `NuciApiHeaderNames` header names | Yes |
| `NuciWeb.Geolocation` | 1.0.0 | Client-IP country lookup via `IGeolocationLookup` | Yes (when geolocation whitelisting or blacklisting is enabled) |
| `NuciWeb.HTTP` | 1.7.3 | Default client-IP hostname resolution via `NetworkUtils.GetHostnames` | Yes (public constructor path) |
| ASP.NET Core | net10.0 | Middleware pipeline, `HttpContext`, `IMemoryCache`, DI | Yes |
| `IMemoryCache` | process-local | Replay nonce + IP ban storage | Yes |
| `NetworkUtils.GetHostnames` | network utility | Hostname lookup from client IP; no network call by library itself | Optional per request (scanner) |

## Authentication / authorisation

The library performs no authentication or authorisation. It validates structural header formats, temporal freshness, duplicate requests, and scanner signatures; consumers own real authN/authZ.

## External integrations not used

- No database, message bus, observability sink, or logging provider is configured by the package. Geolocation whitelisting and blacklisting use the configured `NuciWeb.Geolocation` HTTP provider.
- Package does not transmit personal data to maintainers; geolocation requests send client IP addresses to the configured provider (see root `PRIVACY.md`).

## Integration boundaries

Direction | Boundary | Contract |
|----------|----------|----------|
| Inbound registration | `Add*` / `Use*` extension methods | ASP.NET Core `IServiceCollection` / `IApplicationBuilder` pipeline |
| Outbound lookup | Geolocation provider | `IGeolocationLookup`, supplied by `NuciWeb.Geolocation` |
| Outbound lookup | Hostname resolver | `Func<string, List<string>>`, default `NetworkUtils.GetHostnames` |
| Outbound state | `IMemoryCache` | Boolean transient entries with fixed absolute expiries |

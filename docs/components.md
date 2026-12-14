# Components

Per-component deep dives. For component responsibilities and dependencies, see root [`ARCHITECTURE.md`](../ARCHITECTURE.md); this file adds implementation detail.

## `NuciApiMiddlewareSecurityExtensions`

- Namespace: `NuciAPI.Middleware.Security`.
- Kind: `public static class`.
- Public API:
  - `IServiceCollection AddNuciApiGeolocationWhitelist(IServiceCollection services, params string[] permittedCountryCodes)` → registers geolocation lookup, whitelist settings, and memory cache.
  - `IServiceCollection AddNuciApiGeolocationWhitelist(IServiceCollection services, GeolocationWhitelistSettings settings)` → registers geolocation lookup, supplied whitelist settings, and memory cache.
  - `IServiceCollection AddNuciApiGeolocationBlacklist(IServiceCollection services, params string[] blockedCountryCodes)` → registers geolocation lookup, blacklist settings, and memory cache.
  - `IServiceCollection AddNuciApiGeolocationBlacklist(IServiceCollection services, GeolocationBlacklistSettings settings)` → registers geolocation lookup, supplied blacklist settings, and memory cache.
  - `IServiceCollection AddNuciApiScannerProtection(IServiceCollection services)` → calls `services.AddMemoryCache()`.
  - `IServiceCollection AddNuciApiReplayProtection(IServiceCollection services)` → calls `services.AddMemoryCache()`.
  - `IApplicationBuilder UseNuciApiGeolocationWhitelist(IApplicationBuilder app)` → `app.UseMiddleware<GeolocationWhitelistMiddleware>()`.
  - `IApplicationBuilder UseNuciApiGeolocationBlacklist(IApplicationBuilder app)` → `app.UseMiddleware<GeolocationBlacklistMiddleware>()`.
  - `IApplicationBuilder UseNuciApiHeaderValidation(IApplicationBuilder app)` → `app.UseMiddleware<HeaderValidationMiddleware>()`.
  - `IApplicationBuilder UseNuciApiScannerProtection(IApplicationBuilder app)` → `app.UseMiddleware<ScannerProtectionMiddleware>()`.
  - `IApplicationBuilder UseNuciApiReplayProtection(IApplicationBuilder app)` → `app.UseMiddleware<ReplayProtectionMiddleware>()`.

## `GeolocationBlacklistSettings`

- Kind: `public sealed class`.
- `BlockedCountryCodes`: configured ISO 3166-1 alpha-2 country codes to block.
- `LookupCacheDuration`: positive duration for caching each IP decision; defaults to one hour.
- `AreRequestsPermittedWhenLookupFails`: permits requests when the provider fails or returns no country; defaults to `true`.

## `GeolocationBlacklistMiddleware`

- Kind: `internal sealed class`, derives from `NuciApiMiddleware`.
- Resolves the client IP with `GetClientIpAddress`, looks up its country through `IGeolocationLookup`, caches successful decisions, and returns `403 Forbidden` for blocked countries or lookup failures when `AreRequestsPermittedWhenLookupFails` is `false`.

## `GeolocationWhitelistSettings`

- Kind: `public sealed class`.
- `PermittedCountryCodes`: configured ISO 3166-1 alpha-2 country codes.
- `LookupCacheDuration`: positive duration for caching each IP decision; defaults to one hour.
- `AreRequestsPermittedWhenLookupFails`: permits requests when the provider fails or returns no country; defaults to `false`.

## `GeolocationWhitelistMiddleware`

- Kind: `internal sealed class`, derives from `NuciApiMiddleware`.
- Resolves the client IP with `GetClientIpAddress`, looks up its country through `IGeolocationLookup`, caches successful decisions, and returns `403 Forbidden` for non-permitted countries or lookup failures when `AreRequestsPermittedWhenLookupFails` is `false`.

## `HeaderValidationMiddleware`

- Kind: `internal sealed class`, derives from `NuciApiMiddleware`.
- Constructor: `RequestDelegate next`.
- Overrides: `InvokeAsync(HttpContext)`.
- Steps:
  1. `ValidateClientId(context)`.
  2. `ValidateRequestId(context)`.
  3. `ValidateTimestamp(context)`.
  4. `await Next(context)`.
- Uses `NuciApiHeaderNames` from `NuciAPI.Middleware`.

## `ReplayProtectionMiddleware`

- Kind: `internal sealed class`, derives from `NuciApiMiddleware`.
- Constructor: `RequestDelegate next, IMemoryCache memoryCache` with `ArgumentNullException` guard.
- Overrides: `InvokeAsync(HttpContext)`.
- Steps:
  1. Read `ClientId`, `RequestId`, `Timestamp` headers (parses timestamp without format re-validation).
  2. Compute `difference = DateTimeOffset.UtcNow - timestamp`.
  3. Throw `BadHttpRequestException` if `difference` outside `± five minutes`.
  4. Claim `nonce:{clientId}:{requestId}:{path}` via `memoryCache.GetOrCreate` with absolute expiry = five minutes.
  5. Throw `RequestAlreadyProcessedException(requestId)` on existing key.
  6. `await Next(context)`.

## `ScannerProtectionMiddleware`

- Kind: `internal sealed class`, derives from `NuciApiMiddleware`.
- Public constructor: `RequestDelegate next, IMemoryCache memoryCache` → delegates to internal constructor with `NetworkUtils.GetHostnames`.
- Internal constructor: `RequestDelegate next, IMemoryCache memoryCache, Func<string, List<string>> hostnameResolver`.
- Overrides: `InvokeAsync(HttpContext)`.
- Internal state:
  - `private readonly IMemoryCache memoryCache`.
  - `private readonly Func<string, List<string>> hostnameResolver`.
  - `private static readonly TimeSpan BanDuration = TimeSpan.FromHours(10)`.
  - `private static readonly string[] SafeVerbs = ["POST","GET","PUT","DELETE","PATCH"]`.
  - Static arrays: `ForbiddenUserAgentKeywords`, `ForbiddenClientHintsKeywords`, `ForbiddenFromHeaders`, `ForbiddenHostnames`, `ForbiddenResourcePatterns`, `ForbiddenQueryPatterns`.
- Flow:
  1. `clientIpAddress = GetClientIpAddress(context)`.
  2. If `IsIpAddressBanned` → `403`.
  3. If `ShouldBanRequestAsync` → `BanIpAddress`, `403`.
  4. `await Next(context)`.
- Helpers:
  - `IsIpAddressBanned`: `!string.IsNullOrWhiteSpace(ip) && memoryCache.TryGetValue(GetBannedIpAddressCacheKey(ip), out _)`.
  - `ShouldBanRequestAsync`: normalises path/query, checks `From` header, resource regexes, query regexes, root-request rules, `User-Agent`, `sec-ch-ua`, hostname resolution.
  - `ReadRequestBodyAsStringAsync`: buffers request body for root-request inspection, resets `Position = 0` after read.
  - `BanIpAddress`: `memoryCache.Set(GetBannedIpAddressCacheKey(ip), true, BanDuration)`.
  - `GetBannedIpAddressCacheKey`: `nuciapi.middleware.banned-ip:{ip}`.
  - Regex factories: `CreateExactPathRegex` (anchored escaped) and `CreateRawRegex` (compiled, ignore-case, 1-second timeout).

## `RequestAlreadyProcessedException`

- Kind: `public class`, derives from `Exception`.
- Constructor: `string requestId` → base message `Request '{requestId}' has already been processed.`.
- Documented via XML comment.

## `AssemblyInfo.cs`

- Supplies `[assembly: InternalsVisibleTo("NuciAPI.Middleware.Security.UnitTests")]`.

## Integration test project components

| File | Responsibility |
|------|----------------|
| `MiddlewarePipelineIntegrationTests.cs` | Hosted TestServer pipeline registration, endpoint delegation, response translation, header validation, replay protection, scanner bans, and safe/blocked paths. |

## Unit test project components

| File | Responsibility |
|------|----------------|
| `HeaderValidationMiddlewareTests.cs` | Valid and invalid client ID, request ID, and timestamp branches; forwarding. |
| `ReplayProtectionMiddlewareTests.cs` | Timestamp skew, duplicate nonce, forwarding, null guard, expiry. |
| `GeolocationWhitelistMiddlewareTests.cs` | Permitted and non-permitted countries, lookup failure, cached decisions, and forwarding. |
| `GeolocationBlacklistMiddlewareTests.cs` | Blocked and non-blocked countries, lookup failure, cached decisions, and forwarding. |
| `ScannerProtectionMiddlewareTests.cs` | Banned IP short-circuit, `403` paths, safe forwarding, root-request rules, resolver substitution. |
| `RequestAlreadyProcessedExceptionTests.cs` | Message formatting and request ID preservation. |

## Architecture test project components

| File | Responsibility |
|------|----------------|
| `DependencyTests.cs` | ArchUnit dependency direction rules. |
| `ProductionAssemblyTests.cs` | Verifies production assembly is internal-closed, no package leakage. |
| `ProjectConventionTests.cs` | Solution/project placement and packaging conventions. |
| `SourceFileConventionTests.cs` | Using directives, namespace placement, explicit usings. |
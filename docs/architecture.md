# Architecture

This document deep dives into the library's architecture, complementing the root [`ARCHITECTURE.md`](../ARCHITECTURE.md). It does not duplicate the root document; instead it elaborates on policy composition, extension boundaries, and safe modification paths.

## Composition facade

`NuciApiMiddlewareSecurityExtensions` provides two kinds of public members:

- `AddNuciApiScannerProtection` / `AddNuciApiReplayProtection`: register `IMemoryCache` in the consumer service collection.
- `AddNuciApiGeolocationWhitelist`: registers geolocation lookup, whitelist settings, and `IMemoryCache` in the consumer service collection.
- `AddNuciApiGeolocationBlacklist`: registers geolocation lookup, blacklist settings, and `IMemoryCache` in the consumer service collection.
- `UseNuciApiScannerProtection` / `UseNuciApiGeolocationWhitelist` / `UseNuciApiGeolocationBlacklist` / `UseNuciApiHeaderValidation` / `UseNuciApiReplayProtection`: insert the corresponding middleware into `IApplicationBuilder`.

### Registration mechanics

Both protection registration methods call `services.AddMemoryCache()`. The library does not use a shared named cache; callers may invoke either, both, or neither. Cache is only registered when the matching `Add*` method is called, even though `Use*` middleware depends on `IMemoryCache` being available. Missing cache registration is a consumer composition error caught at host startup or first request.

## Middleware base class

All middleware derive from `NuciAPI.Middleware.NuciApiMiddleware`, declared in the upstream `NuciAPI.Middleware` package (version 2.0.2). Each overrides `InvokeAsync` and delegates via `Next(context)`.

### Internal constructors and InternalsVisibleTo

`AssemblyInfo.cs` supplies `InternalsVisibleTo("NuciAPI.Middleware.Security.UnitTests")`, allowing unit tests to construct and inspect `internal sealed` middleware classes directly. `ScannerProtectionMiddleware` exposes both an internal constructor accepting an injectable `Func<string, List<string>>` hostname resolver and a public constructor defaulting to `NuciWeb.HTTP.NetworkUtils.GetHostnames`.

## Policy behaviours

### Header validation

Validates three headers in order: client ID must exceed three characters; request ID must parse as a `Guid` and equal its uppercase form; timestamp must parse as `DateTimeOffset`. All three throw `BadHttpRequestException`.

### Replay protection

Parses headers without re-validating their format (it assumes header validation ran first). Enforces `± five minutes` skew against `DateTimeOffset.UtcNow`, then claims `nonce:{clientId}:{requestId}:{path}` via `IMemoryCache.GetOrCreate` with a five-minute absolute relative expiry. Duplicate detection happens before invoking the downstream delegate, so downstream failure leaves the nonce and retries are still blocked until expiry.

### Geolocation whitelisting

Resolves the client IP via the base `GetClientIpAddress`, queries `IGeolocationLookup` for its ISO 3166-1 alpha-2 country code, and caches successful decisions under `nuciapi.middleware.geolocation-whitelist:{ip}` for the configured duration. Requests whose country is not in the configured whitelist, requests without a usable client IP, failed lookups, and provider errors return `403 Forbidden` by default. Set `AreRequestsPermittedWhenLookupFails` to `true` to permit failed lookups.

### Geolocation blacklisting

Mirrors whitelisting with inverted semantics. Resolves the client IP via the base `GetClientIpAddress`, queries `IGeolocationLookup`, and caches successful decisions under `nuciapi.middleware.geolocation-blacklist:{ip}` for the configured duration. Requests whose country is in the configured blacklist return `403 Forbidden`. Missing client IP, failed lookups, and provider errors permit the request by default; set `AreRequestsPermittedWhenLookupFails` to `false` to block them.

### Scanner protection

Sequence per request:
1. Read client IP via `GetClientIpAddress(context)`. If banned, return `403` immediately.
2. Normalise URL-decoded path and query string (`NormalizationForm.FormKC`, trim leading `?`).
3. Reject forbidden `From` header values (`oai-searchbot(at)openai.com`).
4. Reject paths matching any `ForbiddenResourcePatterns` regex.
5. Reject query strings matching any `ForbiddenQueryPatterns` regex.
6. Root path `/` special handling: reject unsafe verbs; reject root requests with empty query and empty body for safe verbs.
7. Reject `User-Agent` containing any forbidden keyword (`ForbiddenUserAgentKeywords`).
8. Reject `sec-ch-ua` containing `.Not/A)Brand`.
9. Resolve hostnames from client IP and reject hostnames matching `ForbiddenHostnames` (`formerlying.com`, `mail.uber-uk.online`, `.dfri.se`, Tor exit patterns).
10. On match, cache the IP under `nuciapi.middleware.banned-ip:{ip}` for ten hours and return `403`.

All regexes are compiled and case-insensitive with a one-second execution timeout.

## Extension points

### Hostname resolution

The public constructor uses `NetworkUtils.GetHostnames`. Tests and consumer-side adaptations can supply `Func<string, List<string>>` through the internal constructor. Empty resolver results do not block; resolver failures are not translated by the library.

### Cache coordination

State is scoped to `IMemoryCache` with fixed keys and expiries. Distributed coordination is not registered by the package; introducing one requires replacing the consumer-side composition and preserving atomic nonce claim semantics plus ban expiry semantics.

### Extension points API surface

The package maintains no public interfaces or virtual methods. Extension happens through composition (`Add*` / `Use*`) and source-level modification. Consumers must not rely on non-public members.

## Constraints

| Constraint | Scope |
|------------|-------|
| Process-local cache | Replay and ban decisions are node-local; not cluster-wide |
| Fixed windows | Five-minute skew/nonce expiry, ten-hour ban expiry — compiled constants |
| Consumer-owned ordering | Middleware placement is consumer-controlled (recommended: scanner, geolocation whitelisting, geolocation blacklisting, header validation, replay) |
| Deny-list dependence | Scanner recognises enumerated patterns; novel probes may pass, benign traffic may match |
| Request-body inspection | Root requests buffer and read the body; host limits apply |
| Exception translation | Invalid/duplicate requests produce exceptions, not package-generated responses |

## Relation to root ARCHITECTURE.md

The root document defines intent and contracts. This document covers mechanics, regex policy contents, constructor visibility, and composition failure modes. Consult the root document for system context, component responsibilities, runtime process diagrams, and compatibility contracts.

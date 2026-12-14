# Error handling

## Exception taxonomy

| Exception | Condition | Transport | Expected consumer treatment |
|-----------|-----------|-----------|-----------------------------|
| `BadHttpRequestException` | Missing/invalid `ClientId`, `RequestId`, or format-invalid `Timestamp` | Thrown from `HeaderValidationMiddleware` or `ReplayProtectionMiddleware` | Consumer-owned exception handler → API error response |
| `RequestAlreadyProcessedException` | Composite nonce already claimed (`clientId + requestId + path`) within five minutes | Thrown from `ReplayProtectionMiddleware` | Consumer-owned exception handler → API error response |
| HTTP `403 Forbidden` | Non-permitted country, blocked country, configured geolocation lookup failure, scanner match, or IP ban | Set locally by the relevant middleware; downstream not invoked | No exception translation required |

`RequestAlreadyProcessedException` base message: `Request '{requestId}' has already been processed.` and preserves `requestId`.

## Failures not translated by the package

| Failure source | Behaviour |
|----------------|-----------|
| Client IP unavailable or unparseable | Scanner still blocks current match but cannot create a reusable IP ban. |
| Cache failure | Not retried; surfaces per host `IMemoryCache` behaviour. |
| Hostname resolver failure | Not translated; empty results do not block. |
| `IMemoryCache` registration missing | Consumer composition error at host startup/first request. |

## Error logging / audit logging

The package does not log request contents or security events; consumers must add their own logging, metrics, and response formatting for diagnostics (see root `ARCHITECTURE.md` `Cross-Cutting Concerns` → Error Handling).

## Module details

| Symbol | Namespace | Exception thrown |
|--------|-----------|------------------|
| `HeaderValidationMiddleware.InvokeAsync` | `NuciAPI.Middleware.Security` | `BadHttpRequestException` |
| `ReplayProtectionMiddleware.InvokeAsync` | `NuciAPI.Middleware.Security` | `BadHttpRequestException`, `RequestAlreadyProcessedException` |
| `ScannerProtectionMiddleware.InvokeAsync` | `NuciAPI.Middleware.Security` | none (returns `403`) |
| `RequestAlreadyProcessedException` | `NuciAPI.Middleware.Security` | — |

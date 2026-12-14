# Invariants and contracts

## Public contract invariants

| Contract | Owner | Invariant |
|----------|-------|-----------|
| Registration facade | `NuciApiMiddlewareSecurityExtensions` | Public `AddNuciApi*` and `UseNuciApi*` methods remain callable with ASP.NET Core builders until a documented breaking change. |
| Header contract | Header validation | Client ID > 3 chars; uppercase textual GUID request ID; parseable `DateTimeOffset` timestamp required for header validation. |
| Replay key contract | Replay protection | Nonce scoped by `clientId + requestId + path`. |
| Exception contract | `RequestAlreadyProcessedException` | Base message preserves `requestId`: `Request '{requestId}' has already been processed.` |
| Geolocation contract | Geolocation whitelisting | Requests from non-permitted countries and lookup failures return HTTP `403 Forbidden` by default; lookup failures can be configured to permit requests. |
| Geolocation blacklist contract | Geolocation blacklisting | Requests from blocked countries return HTTP `403 Forbidden`; lookup failures permit requests by default and can be configured to block them. |
| Scanner response contract | Scanner protection | Detected/banned requests return HTTP `403 Forbidden` and do not invoke the next delegate. |

## Dependency rules

| Rule | Statement |
|------|-----------|
| Composition | Consumers compose and order middleware; security middleware delegates only toward the consumer's downstream pipeline. |
| Policy boundary | Policy components depend on framework abstractions and injected collaborators, never on endpoint implementations or consumer domain types. |
| State boundary | Cross-request security state remains behind `IMemoryCache`; no implicit database or process-global store. |
| No package response generation | Exception-to-response translation stays outside the library; scanner alone generates a response (`403` via `HttpContext.Response.StatusCode`). |

## Security invariants

| Invariant | Statement |
|-----------|-----------|
| Trust boundary | Incoming request data — headers, path, query, body, client IP — is untrusted. |
| Client IP trust | Client IP resolution depends on host proxy configuration; the package establishes no proxy trust. |
| Cache sensitivity | Cache keys contain client-controlled identifiers and IP addresses; treat cache contents as sensitive in diagnostics. |
| State durability | State is lost on process restart and cache eviction; no cross-restart security guarantees. |

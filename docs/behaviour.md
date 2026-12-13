# Behaviour and flows

User-facing security behaviours and end-to-end request flows.

## Geolocation whitelist behaviour

When enabled, the middleware resolves the request client IP through `NuciWeb.Geolocation`, caches successful country decisions for the configured duration, and forwards requests whose ISO 3166-1 alpha-2 country code is configured. Missing IP addresses and non-permitted countries return HTTP `403 Forbidden`. Unsuccessful lookups and provider errors are permitted by default; set `AreRequestsPermittedWhenLookupFails` to `false` to return `403 Forbidden` without invoking the downstream delegate.

## Header validation behaviour

A request must supply `ClientId`, `RequestId`, and `Timestamp` headers such that:
- `ClientId` length exceeds three characters.
- `RequestId` parses as a `Guid` and is identical to its uppercase form.
- `Timestamp` parses as `DateTimeOffset`.

Failure throws `BadHttpRequestException`.

## Replay protection behaviour

A request must supply valid-ish `ClientId`, `RequestId`, and `Timestamp` headers (format validated by header validation; replay protection re-parses without format checks). The library enforces:
- Timestamp skew `± five minutes` against host UTC time.
- Composite nonce uniqueness over `client ID + request ID + request path` within five minutes.

A duplicate nonce throws `RequestAlreadyProcessedException`.

## Scanner protection behaviour

Requests matching recognised scanner signatures return HTTP `403 Forbidden` and do not invoke downstream delegates:
- `From` header `oai-searchbot(at)openai.com` (exact match).
- Path matches any `ForbiddenResourcePatterns` regex.
- Query matches any `ForbiddenQueryPatterns` regex.
- Root path `/` with an unsafe verb, or with empty query and empty body.
- `User-Agent` containing any forbidden keyword.
- `sec-ch-ua` containing `.Not/A)Brand`.
- Client IP resolves to a forbidden hostname.
- Client IP already banned (cached for ten hours).

## recommendation on middleware order

1. Scanner protection first — rejects malicious traffic early.
2. Geolocation whitelisting — rejects non-permitted countries before endpoint processing.
3. Header validation — rejects malformed headers before replay evaluation.
4. Replay protection — nonce checks on validated identifiers.

## End-to-end flow: cleaned request

```
Client request -> Scanner check (passes) -> Header validation (passes)
-> Replay protection (claims nonce) -> Downstream endpoint -> Client response
```

## End-to-end flow: replay replay duplicate

```
Client request -> Scanner check (passes) -> Header validation (passes)
-> Replay protection (nonce found) -> RequestAlreadyProcessedException
-> Host exception handler -> Client error response
```

## End-to-end flow: scanner blocked request

```
Client request -> Scanner check (match or banned IP) -> HTTP 403 Forbidden
(pipeline stopped; downstream not invoked)
```

## Middleware contracts

| Middleware | Public constructor | Internal constructor | Throws/returns |
|------------|--------------------|----------------------|----------------|
| `HeaderValidationMiddleware` | `NuciApiMiddleware(next)` | - | `BadHttpRequestException` |
| `ReplayProtectionMiddleware` | - | `- (next, IMemoryCache)` | `BadHttpRequestException`, `RequestAlreadyProcessedException` |
| `ScannerProtectionMiddleware` | `(next, IMemoryCache)` | `(next, IMemoryCache, Func<string,List<string>>)` | HTTP `403 Forbidden` |

## Relation to root ARCHITECTURE.md

The root document's [Key Flows](#key-flows) section documents validated-request, replay-rejection, and scanner-blocking sequences with mermaid diagrams. This behaviour document adds concrete examples, middleware contracts, and ordering rationale.

# Security model

This document complements the root [`SECURITY.md`](../SECURITY.md) with implementation-level detail about how the package protects requests, what threats it addresses, and what remains the consumer's responsibility.

## Threat model mitigated

| Threat | Mitigation |
|--------|------------|
| Missing or malformed request identifiers | Required-headers validation rejects requests lacking valid `ClientId`, `RequestId`, `Timestamp`. |
| Replayed requests | Composite nonce (`clientId + requestId + path`) within a five-minute freshness window; duplicates throw. |
| Scanner probing | Path/query/header/user-agent/client-hint/hostname deny-list matching; banned client IP returns `403` for ten hours. |
| Country-based access | IP geolocation whitelist forwards configured countries; failed lookups return `403` by default and can be configured to permit requests. IP geolocation blacklist blocks configured countries; failed lookups permit requests by default and can be configured to block them. |

## Threats outside scope

- Authentication and authorisation of callers — performed by consumers.
- Endpoint logic vulnerabilities — not scanned, sandboxed, or hardened by this package.
- Spoofed client IP when trusted proxy forwarding is misconfigured — client IP depends on host configuration; the package establishes no proxy trust.
- Distributed replay/ban consistency — `IMemoryCache` is process-local; multi-instance coordination is consumer-owned.

## Data handling

The package neither logs nor persists request headers, path, query, body, or client IP. Cache keys include client-controlled identifiers (client ID, request ID, path) and client IP addresses; treat cache contents as security-sensitive in diagnostics.

## Operator output

Scanner blocks return HTTP `403 Forbidden`. Validation and replay failures propagate `BadHttpRequestException` and `RequestAlreadyProcessedException` for the consumer's exception handler to map. Consumers must add their own logging, metrics, and response management for audit and diagnostics.

## Reporting security vulnerabilities

See the root [`SECURITY.md`](../SECURITY.md).

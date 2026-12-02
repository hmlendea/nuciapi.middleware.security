# Design decisions

## Process-local `IMemoryCache`

Nonces (five minutes) and bans (ten hours) live in the consumer's `IMemoryCache`. Rationale: zero external infrastructure for consumers; simplicity; no transparent distributed semantics that could silently degrade into stale nonces or lost bans. Trade-off: node-local protection only; multi-instance cut-over requires consumer-provided shared coordination with atomic claim semantics.

## Deny-list scanner policy

The scanner is an enumerated deny-list of resource paths, query forms, client signatures, and hostnames — not behavioural analysis. Rationale: predictable, auditable blocking; avoids false-positive behavioural models. Trade-off: novel probes pass; benign traffic matching a known pattern is blocked.

## Middleware splitting

Scanner, header validation, and replay protection are separate middleware (`UseNuciApiScannerProtection`, `UseNuciApiHeaderValidation`, `UseNuciApiReplayProtection`) so consumers can enable each independently. Ordering is consumer-controlled; the recommended order is scanner → header validation → replay protection.

## Fixed policy windows

Five-minute skew/nonce expiry and ten-hour ban duration are compiled constants, not runtime settings. Rationale: stable security policy without configuration surface; no secret values are exposed.

## No package-level response generation

Invalid requests propagate `BadHttpRequestException`; duplicates propagate `RequestAlreadyProcessedException`; scanner matches return `403` locally. Rationale: consumers own exception-to-response translation and endpoint contract; the library never prescribes status mapping.

## Internal middleware, public extensions

Middleware classes are `internal sealed`, protected by `InternalsVisibleTo` for unit tests; consumers compose via public extension methods only. Rationale: stable public contract, no API surface beyond registration/pipeline insertion.

## Extension points

Hostname resolution is injectable via the internal scanner constructor (default `NetworkUtils.GetHostnames`), enabling test substitution and consumer adaptation by source change. Cache coordination requires source-level or consumer-side replacement with claimed-replay and ban-expiry semantics.

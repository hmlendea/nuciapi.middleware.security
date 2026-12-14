# State and persistence

## Summary

The package holds transient security state in the consumer-provided `IMemoryCache`. It does not persist state to disk, database, or network services, and does not own a distributed cache implementation.

## Replay nonce state

- Cache key: `nonce:{clientId}:{requestId}:{path}`.
- Value: boolean flag.
- Creation: `IMemoryCache.GetOrCreate` on first accepted nonce.
- Expiry: absolute expiry of five minutes from claim.
- Scope: process-local (`IMemoryCache` instance per host process).

## Geolocation decision state

- Cache key: `nuciapi.middleware.geolocation-whitelist:{ip}`.
- Value: boolean permitted flag.
- Creation: after a successful country lookup.
- Expiry: the configured `GeolocationWhitelistSettings.LookupCacheDuration` (default one hour).
- Scope: process-local (`IMemoryCache` instance per host process).

## Geolocation blacklist decision state

- Cache key: `nuciapi.middleware.geolocation-blacklist:{ip}`.
- Value: boolean blocked flag.
- Creation: after a successful country lookup.
- Expiry: the configured `GeolocationBlacklistSettings.LookupCacheDuration` (default one hour).
- Scope: process-local (`IMemoryCache` instance per host process).

## Scanner IP ban state

- Cache key: `nuciapi.middleware.banned-ip:{ip}`.
- Value: boolean flag.
- Creation: on scanner match (non-empty client IP).
- Expiry: ten hours from ban.

## Failure semantics

| Failure | Behaviour |
|---------|-----------|
| Cache miss / eviction | Protection state expired or absent; request proceeds. |
| Cache eviction mid-request | Entry may expire mid-request; duplicate semantics follow cache state. |
| Process restart | All nonce, geolocation, and ban state lost. |
| Hostname resolver returns empty | No blocking; resolver failure is not translated by the package. |
| Geolocation lookup fails or the provider errors | Whitelisting returns HTTP `403 Forbidden` by default, or proceeds when configured to fail open; blacklisting proceeds by default, or returns `403` when configured to fail closed; the failure is not cached. |

## Multi-instance deployments

Each application instance owns its own `IMemoryCache`. Replay and ban decisions are therefore node-local unless the consumer adapts the composition to a shared coordination mechanism with atomic claim semantics and ban expiry handling.

## Security note

Cache keys include client-controlled identifiers (client ID, request ID, path) and client IP addresses; treat cache contents as security-sensitive operational state and avoid dumping cache contents in logs.

## Related

- [Architecture](./architecture.md)
- [Security model](./security.md)

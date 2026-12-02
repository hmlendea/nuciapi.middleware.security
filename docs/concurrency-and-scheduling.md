# Concurrency and scheduling

## Concurrency model

ASP.NET Core may invoke middleware concurrently for many requests. Middleware instances hold no mutable per-request state; every method uses only local variables and shared collaborators (`IMemoryCache`, hostname resolver). The middleware methods are themselves async only where they await the downstream delegate (`await Next(context)`) or root-request body reads (`ReadRequestBodyAsStringAsync`).

Cache interaction is handled by `IMemoryCache`, which is thread-safe. Replay protection uses `GetOrCreate` for claim + expiry in one guarded access; there is no per-request locking in the library itself.

## Scheduling

The package performs no scheduling: no timers, background jobs, or scheduled tasks. Cache expiry is handled entirely by `IMemoryCache` absolute expiry timers on each entry (five minutes for nonces, ten hours for IP bans).

## Weaknesses

- Cache is process-local; concurrency outside one process (multi-instance) is not coordinated.
- Scanner root-request body buffering consumes memory contingent on host request-size limits; no back-off or rate limiting is supplied by the package.

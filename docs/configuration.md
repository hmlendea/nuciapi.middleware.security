# Configuration

Geolocation whitelisting and blacklisting are configured by the consumer through `GeolocationWhitelistSettings` / `GeolocationBlacklistSettings` or the country-code overloads of `AddNuciApiGeolocationWhitelist` / `AddNuciApiGeolocationBlacklist`. Replay windows, scanner ban duration, and scanner deny-list patterns remain compiled-in constants.

## Sources

| Setting | Source | Editable at runtime |
|---------|--------|---------------------|
| Permitted country codes | `GeolocationWhitelistSettings.PermittedCountryCodes` | At host composition |
| Blocked country codes | `GeolocationBlacklistSettings.BlockedCountryCodes` | At host composition |
| Geolocation lookup cache duration | `GeolocationWhitelistSettings.LookupCacheDuration` / `GeolocationBlacklistSettings.LookupCacheDuration` | At host composition |
| Geolocation lookup-failure behaviour | `GeolocationWhitelistSettings.AreRequestsPermittedWhenLookupFails` / `GeolocationBlacklistSettings.AreRequestsPermittedWhenLookupFails` | At host composition |
| Replay skew / nonce expiry | Compiled `TimeSpan.FromMinutes(5)` | No |
| IP-ban duration | Compiled `TimeSpan.FromHours(10)` | No |
| Scanner signatures/deny-list | Compiled `ScannerProtectionMiddleware.cs` constants | No |
| Enabled protections | Consumer calls `AddNuciApi*` / `UseNuciApi*` | Via host composition |
| Middleware order | Consumer pipeline ordering | Via host composition |
| Client IP resolution | Host reverse-proxy / forwarding | Host configuration |
| NuGet Trusted Publishing | GitHub release workflow `NUGET_USER` secret | Repository secret |

## Override policy

No package configuration file, environment variable, or secret override is defined. Changing any window or signature requires source modification and recompilation.

## Related

See root [`ARCHITECTURE.md`](../ARCHITECTURE.md) `Cross-Cutting Concerns` → Configuration.

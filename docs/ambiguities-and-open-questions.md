# Ambiguities and open questions

- `ScannerProtectionMiddleware` exposes both a public constructor (`hostnameResolver` defaults to `NetworkUtils.GetHostnames`) and an internal constructor (injectable resolver). Production use of a custom resolver requires a source-level change or additional composition mechanism; no public composition API exists.
- `ReplayProtectionMiddleware` parses headers without re-validating their format; it assumes header validation ran first. If consumers order replay protection before header validation, malformed headers throw `DateTimeOffset.Parse` exceptions rather than `BadHttpRequestException`.
- Production cache use is sole `IMemoryCache` per registration call; multiple cache instances could arise from repeated `Add*` calls — consumption behaviour with duplicate cache registration is untested.
- No public configuration exists for replay windows, ban duration, or scanner signatures; all policy changes are source changes. Geolocation whitelisting is the exception: permitted countries and lookup cache duration are consumer-configured through `GeolocationWhitelistSettings`.
- Successful geolocation decisions are cached per client IP in process-local `IMemoryCache`; lookup failures are not cached. The default fail-closed behaviour can be changed through `AreRequestsPermittedWhenLookupFails`.

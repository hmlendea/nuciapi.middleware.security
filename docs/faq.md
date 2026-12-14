# Frequently asked questions

**Does the package support distributed cache?**
No. All replay and scanner state is process-local `IMemoryCache`. Multi-instance deployments see independent caches per instance unless consumers add shared coordination.

**Are policy windows configurable?**
Replay skew/nonce retention and ten-hour IP bans are compiled constants. Geolocation permitted countries, blocked countries, decision-cache duration, and lookup-failure behaviour are configured through `GeolocationWhitelistSettings` and `GeolocationBlacklistSettings`. Whitelist lookup failures are blocked by default; blacklist lookup failures permit requests by default.

**Does the package log request contents?**
No. The package neither logs nor persists request headers, paths, query, bodies, or client addresses.

**Can I replace the hostname resolver?**
In unit tests only, via the internal `ScannerProtectionMiddleware` constructor. Production use requires a source-level change or additional composition mechanism; the public surface defaults to `NetworkUtils.GetHostnames`.

**Who maps exceptions to status codes?**
The consumer. The library throws `BadHttpRequestException` and `RequestAlreadyProcessedException`; scanner matches return `403` directly.

**What is the recommended middleware order?**
Scanner protection, then geolocation whitelisting, then geolocation blacklisting, then header validation, then replay protection.

**Can I restrict access to specific countries?**
Yes. Enable geolocation whitelisting with `AddNuciApiGeolocationWhitelist` and `UseNuciApiGeolocationWhitelist`, supplying the permitted ISO 3166-1 alpha-2 country codes. Requests from other countries receive HTTP `403 Forbidden`.

**Can I block access from specific countries?**
Yes. Enable geolocation blacklisting with `AddNuciApiGeolocationBlacklist` and `UseNuciApiGeolocationBlacklist`, supplying the blocked ISO 3166-1 alpha-2 country codes. Requests from those countries receive HTTP `403 Forbidden`, while lookup failures permit requests by default.

**Does the package validate proxy-trusted client IP forwarding?**
No. Client IP extraction depends on host reverse-proxy configuration; the package does not establish proxy trust.

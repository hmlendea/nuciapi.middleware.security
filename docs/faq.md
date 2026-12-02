# Frequently asked questions

**Does the package support distributed cache?**
No. All replay and scanner state is process-local `IMemoryCache`. Multi-instance deployments see independent caches per instance unless consumers add shared coordination.

**Are policy windows configurable?**
No. Five-minute replay skew/nonce retention and ten-hour IP bans are compiled constants; changes require a source change and new release.

**Does the package log request contents?**
No. The package neither logs nor persists request headers, paths, query, bodies, or client addresses.

**Can I replace the hostname resolver?**
In unit tests only, via the internal `ScannerProtectionMiddleware` constructor. Production use requires a source-level change or additional composition mechanism; the public surface defaults to `NetworkUtils.GetHostnames`.

**Who maps exceptions to status codes?**
The consumer. The library throws `BadHttpRequestException` and `RequestAlreadyProcessedException`; scanner matches return `403` directly.

**What is the recommended middleware order?**
Scanner protection, then header validation, then replay protection.

**Does the package validate proxy-trusted client IP forwarding?**
No. Client IP extraction depends on host reverse-proxy configuration; the package does not establish proxy trust.

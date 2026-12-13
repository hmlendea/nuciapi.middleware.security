# Troubleshooting

| Symptom | Probable cause | Resolution |
|---------|----------------|------------|
| Request blocked with `403` despite benign traffic | Geolocation country not permitted, configured fail-closed lookup failure, scanner deny-list match, or IP ban | Review the configured country codes, `AreRequestsPermittedWhenLookupFails`, and provider response; for scanner matches review `ScannerProtectionMiddleware.cs`; bans clear after ten hours per IP |
| `BadHttpRequestException` on valid-looking request | Malformed `ClientId` (≤3 chars), `RequestId` not uppercase GUID, or unparseable `Timestamp` | Ensure required headers conform to contracts in README `Data Formats and Protocols` |
| Repeated accepted request blocked | Ten-hour ban on client IP or stale replay state | Wait for ban expiry; state is process-local and lost on restart |
| Replay accepted across processes | Node-local `IMemoryCache` | Expected; multi-instance cut-over needs consumer-provided shared coordination |
| Hostname block not occurring | Empty resolver result or no forwarding configured | Resolver returns empty → no block; ensure trusted proxy configuration supplies real client IP |

## Maintenance

Diagnostics must be supplied by the consuming host: logging, metrics, and response formatting are consumer responsibilities; the package emits none.

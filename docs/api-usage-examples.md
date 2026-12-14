# API usage examples

Examples of header values, requests, and expected behaviour for the consuming client.

## Header formats

| Header | Contract | Example |
|--------|----------|---------|
| `ClientId` | Text longer than three characters. | `client-001` |
| `RequestId` | Uppercase textual GUID. | `3FA85F64-5717-4562-B3FC-2C963F66A3B7` |
| `Timestamp` | `DateTimeOffset` within five minutes of host UTC. | `2026-12-02T12:00:00Z` |

## Flow: accepted request

```
Client -> Scanner (safe) -> HeaderValidation (valid) -> Replay (claims nonce)
-> Downstream -> Response 200 OK.
```

## Flow: duplicate request

```
Client -> Scanner (safe) -> HeaderValidation (valid) -> Replay (nonce exists)
-> RequestAlreadyProcessedException -> Host exception handler -> Error response.
```

## Flow: geolocation block

```
Client -> Scanner (safe) -> GeolocationWhitelist (country not permitted or lookup failure configured to block)
-> Response 403 Forbidden (pipeline stops; downstream not invoked).
```

## Flow: geolocation blacklist block

```
Client -> Scanner (safe) -> GeolocationBlacklist (country blocked or lookup failure configured to block)
-> Response 403 Forbidden (pipeline stops; downstream not invoked).
```

## Flow: scanner block

```
Client -> Scanner (signature match or banned IP) -> Response 403 Forbidden
(pipeline stops; downstream not invoked).
```

## Error mapping guidance

| Package condition | Exception / Response | Consumer mapping expectation |
|------------------|----------------------|------------------------------|
| Missing/malformed required header or timestamp | `BadHttpRequestException` | Map to `400 Bad Request`. |
| Duplicate nonce | `RequestAlreadyProcessedException` | Map to `400 Bad Request` typically (e.g. `409 Conflict` optional). |
| Scanner detection or ban | HTTP `403 Forbidden` | Return directly, no exception translation required. |
| Non-permitted country or geolocation lookup failure | HTTP `403 Forbidden` by default | Set `AreRequestsPermittedWhenLookupFails` to `true` to allow lookup failures. |

The library does not prescribe status mapping; consumers must configure exception handling.

## Security notes

- Header identifiers are client-controlled and participate in nonce/cache keys; treat them as sensitive operational data.
- Timestamps are checked against host UTC time; clock drift may require coordinated NTP handling.

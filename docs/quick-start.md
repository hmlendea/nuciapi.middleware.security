# Quick start

`NuciAPI.Middleware.Security` is distributed as a NuGet package and targets .NET 10 (`net10.0`). It only runs inside a consuming ASP.NET Core process.

## Install

```bash
dotnet add package NuciAPI.Middleware.Security
```

## Register and use the protections

```csharp
using NuciAPI.Middleware.Security;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddNuciApiScannerProtection();
builder.Services.AddNuciApiReplayProtection();
builder.Services.AddNuciApiGeolocationWhitelist("RO", "IS");

WebApplication application = builder.Build();

application.UseNuciApiScannerProtection();
application.UseNuciApiGeolocationWhitelist();
application.UseNuciApiHeaderValidation();
application.UseNuciApiReplayProtection();

application.MapControllers();
application.Run();
```

## Required headers

Clients using header validation or replay protection must supply:

- `ClientId` — text longer than three characters.
- `RequestId` — uppercase textual GUID.
- `Timestamp` — valid `DateTimeOffset` within five minutes of host UTC time.

## Expected results

| Situation | Result |
|-----------|--------|
| Required header missing or malformed | `BadHttpRequestException` propagated to host |
| Timestamp outside ± five minutes | `BadHttpRequestException` propagated to host |
| Same client ID + request ID + path repeated within five minutes | `RequestAlreadyProcessedException` |
| Client country not configured | HTTP `403 Forbidden`, pipeline stopped |
| Geolocation lookup fails | Request proceeds by default; set `AreRequestsPermittedWhenLookupFails` to `false` to return HTTP `403 Forbidden` |
| Scanner signature detected or IP banned | HTTP `403 Forbidden`, pipeline stopped |
| All checks pass | Request reaches downstream middleware/endpoints |

## Build from source

```bash
git clone https://github.com/hmlendea/nuciapi.middleware.security.git
cd nuciapi.middleware.security
dotnet build NuciAPI.Middleware.Security.sln
dotnet test NuciAPI.Middleware.Security.sln
```

A consumer-owned exception handler must translate `BadHttpRequestException` and `RequestAlreadyProcessedException` into API responses. See [architecture](./architecture.md) and [behaviour and flows](./behaviour.md).

# Build and deployment

## Build unit

The package is a distributable NuGet library consumed inside an ASP.NET Core process. It does not run independently and exposes no port, service, or worker.

## Build commands

```bash
dotnet build NuciAPI.Middleware.Security.slnx
dotnet pack NuciAPI.Middleware.Security/NuciAPI.Middleware.Security.csproj -c Release --no-restore
```

## Release

Releases are triggered by publishing a GitHub release with a tag in the form `v<version>`.

| Workflow | Trigger | What it does |
|----------|---------|--------------|
| GitHub Release | GitHub release published | Packs `NuciAPI.Middleware.Security.<version>.nupkg`; appends SHA256 checksum to release notes. |
| NuGet.org Release | GitHub release published | Publishes the package via NuGet Trusted Publishing (OIDC). |

Both workflows derive version from the tag, compile in `Release` configuration, and do not sign the package. Trusted publishing requires a NuGet.org policy for `hmlendea/nuciapi.middleware.security` with workflow file `nuget-release.yml`; the `NUGET_USER` repository secret holds the NuGet profile name.

## Version

The package version is `1.0.8` (`<Version>1.0.8</Version>` in `NuciAPI.Middleware.Security.csproj`), derived from tags.

## Deployment topology

Each consuming application hosts the middleware in-process. All state is process-local `IMemoryCache` and is lost on restart. Multi-instance deployments see independent caches per instance unless consumers add shared coordination.

## Configuration of the host

Consumers must configure trusted forwarded headers before relying on client-IP bans or hostname resolution; the package does not establish proxy trust.

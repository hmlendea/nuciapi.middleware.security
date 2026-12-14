[![Donate](https://img.shields.io/badge/-%E2%99%A5%20Donate-%23ff69b4)](https://hmlendea.go.ro/funding)
[![Latest Release](https://img.shields.io/github/v/release/hmlendea/nuciapi.middleware.security)](https://github.com/hmlendea/nuciapi.middleware.security/releases/latest)
[![Build Status](https://github.com/hmlendea/nuciapi.middleware.security/actions/workflows/dotnet.yml/badge.svg)](https://github.com/hmlendea/nuciapi.middleware.security/actions/workflows/dotnet.yml)
[![Security Scan](https://github.com/hmlendea/nuciapi.middleware.security/actions/workflows/security.yml/badge.svg)](https://github.com/hmlendea/nuciapi.middleware.security/actions/workflows/security.yml)
[![NuGet](https://img.shields.io/nuget/v/NuciAPI.Middleware.Security)](https://nuget.org/packages/NuciAPI.Middleware.Security)
[![License](https://img.shields.io/github/license/hmlendea/nuciapi.middleware.security)](https://github.com/hmlendea/nuciapi.middleware.security/blob/master/LICENSE)

# NuciAPI.Middleware.Security

Security middleware for ASP.NET Core APIs that validates request headers, rejects replayed requests, and blocks recognised scanner traffic with temporary IP bans.

## 📑 Table of Contents

- [Capabilities](#capabilities)
- [Usage](#usage)
- [Known Limitations](#known-limitations)
- [Installation](#installation)
  - [Package Manager Installation](#package-manager-installation)
  - [Manual Installation](#manual-installation)
- [Compatibility](#compatibility)
- [Privacy and Data](#privacy-and-data)
- [Development](#development)
  - [Requirements](#requirements)
  - [Setup](#setup)
  - [Build](#build)
  - [Test](#test)
  - [Continuous Integration](#continuous-integration)
  - [Release](#release)
  - [Dependencies](#dependencies)
- [GitHub Actions](#github-actions)
- [Project Structure](#project-structure)
  - [Projects and Packages](#projects-and-packages)
  - [Directories](#directories)
- [Architecture](#architecture)
- [Documentation](#documentation)
- [Data Formats and Protocols](#data-formats-and-protocols)
- [Contributing](#contributing)
- [Code of Conduct](#code-of-conduct)
- [Related Projects](#related-projects)
- [Security](#security)
- [Support](#support)
- [Project Engagement](#project-engagement)
- [License](#license)

## ✨ Capabilities

- Validate required client, request, and timestamp headers prior to endpoint execution.
- Reject duplicate requests and timestamps beyond the five-minute acceptance interval.
- Detect recognised scanner signatures in request paths, query strings, headers, client hints, user agents, and resolved hostnames.
- Temporarily prohibit scanner clients for ten hours and return HTTP `403 Forbidden`.
- Permit requests only from configured countries through IP geolocation, or block requests from configured countries.
- Activate header validation, replay protection, scanner protection, geolocation whitelisting, and geolocation blacklisting independently in an ASP.NET Core pipeline.

## 🚀 Usage

Register the cache-backed protections and add the middleware to the request pipeline:

```csharp
using NuciAPI.Middleware.Security;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddNuciApiScannerProtection();
builder.Services.AddNuciApiReplayProtection();
builder.Services.AddNuciApiGeolocationWhitelist("RO", "IS");
builder.Services.AddNuciApiGeolocationBlacklist("KP");

WebApplication application = builder.Build();

application.UseNuciApiScannerProtection();
application.UseNuciApiGeolocationWhitelist();
application.UseNuciApiGeolocationBlacklist();
application.UseNuciApiHeaderValidation();
application.UseNuciApiReplayProtection();

application.MapControllers();
application.Run();
```

The recommended middleware order is:
1. Scanner protection, so recognised malicious traffic is rejected early.
2. Geolocation whitelisting, so non-permitted countries are rejected before endpoint processing.
3. Geolocation blacklisting, so explicitly blocked countries are rejected before endpoint processing.
4. Header validation, so malformed headers are rejected prior to replay evaluation.
5. Replay protection, so nonce checks operate on validated identifiers.

Header and replay validation throw `BadHttpRequestException` for invalid requests. Duplicate requests throw `RequestAlreadyProcessedException`, while scanner protection, geolocation whitelisting, and geolocation blacklisting return HTTP `403 Forbidden` when they reject a request. Geolocation whitelist lookup failures are blocked by default and can be configured to allow requests, while geolocation blacklist lookup failures permit requests by default and can be configured to block them. Configure the application's exception handling to map thrown exceptions to the preferred API responses.

Clients using header or replay protection must supply the headers documented in [Data Formats and Protocols](#data-formats-and-protocols).

## ⚠️ Known Limitations

- Replay nonces and scanner bans use process-local `IMemoryCache`; multiple application instances do not share this state.
- Scanner protection, geolocation whitelisting, and geolocation blacklisting depend on accurate client IP resolution, so reverse proxy forwarding must be configured correctly.
- Protection intervals and scanner signatures are fixed by the package; geolocation country codes, lookup cache duration, and lookup-failure behaviour are consumer-configured. Whitelist lookup failures are blocked by default; blacklist lookup failures permit requests by default.

## 📦 Installation

[![Obtain it from NuGet](https://raw.githubusercontent.com/hmlendea/readme-assets/master/badges/stores/nuget.png)](https://nuget.org/packages/NuciAPI.Middleware.Security)
[![Obtain it from GitHub](https://raw.githubusercontent.com/hmlendea/readme-assets/master/badges/stores/github.png)](https://github.com/hmlendea/nuciapi.middleware.security/releases)

### Package Manager Installation

```bash
dotnet add package NuciAPI.Middleware.Security
```

Or, via the `Package Manager Console`:

```powershell
Install-Package NuciAPI.Middleware.Security
```

### Manual Installation

Each published [GitHub release](https://github.com/hmlendea/nuciapi.middleware.security/releases) includes a `.nupkg` asset and records its SHA256 checksum in the release notes. After downloading the asset, verify it with:

```bash
sha256sum NuciAPI.Middleware.Security.*.nupkg
```

Compare the calculated digest with the release notes, then reference the download directory as a local NuGet source:

```bash
dotnet add package NuciAPI.Middleware.Security --source ./downloads
```

## 🧩 Compatibility

| Component | Supported Versions | Notes |
|-----------|--------------------|-------|
| .NET | 10.0 | The package targets `net10.0`. |
| ASP.NET Core | 10.0 | The package requires the `Microsoft.AspNetCore.App` shared framework. |

## 🛡️ Privacy and Data

NuciAPI.Middleware.Security processes request headers, identifiers, request paths, and client addresses to validate requests, detect replays, block scanners, and optionally resolve client countries through the configured geolocation provider. It does not transmit data to the project maintainers.

For the detailed description of how the application handles privacy and personal data, see the [Privacy Statement](./PRIVACY.md).

| Data | Purpose | Storage | Retention | Optional |
|------|---------|---------|-----------|----------|
| Client identifier, request identifier, and request path | Detect replayed requests | Process-local `IMemoryCache` | Five minutes | No, when replay protection is active |
| Client IP address | Resolve country and enforce temporary scanner bans | Geolocation provider and process-local `IMemoryCache` | Provider-defined and ten hours | No, when the relevant protection is active |
| Geolocation country decision | Enforce configured country access | Process-local `IMemoryCache` | Configured cache duration | No, when geolocation whitelisting or blacklisting is active |
| Selected headers and root-request body | Evaluate scanner signatures and vacant root requests | Not persisted by this package | Request lifetime | No, when scanner protection is active |

## 🛠️ Development

### Requirements

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Git](https://git-scm.com/)

### Setup

Clone the repository and restore the [solution](./NuciAPI.Middleware.Security.slnx):

```bash
git clone https://github.com/hmlendea/nuciapi.middleware.security.git
cd nuciapi.middleware.security
dotnet restore NuciAPI.Middleware.Security.slnx
```

### Build

Compile the solution:

```bash
dotnet build NuciAPI.Middleware.Security.slnx --no-restore
```

Create a local NuGet package:

```bash
dotnet pack NuciAPI.Middleware.Security/NuciAPI.Middleware.Security.csproj -c Release --no-restore
```

### Test

Execute the unit tests:

```bash
dotnet test NuciAPI.Middleware.Security.slnx
```

### Continuous Integration

The [.NET workflow](./.github/workflows/dotnet.yml) restores dependencies, compiles the solution, and executes the tests for pushes and pull requests targeting `master`.

The [Security workflow](./.github/workflows/security.yml) runs vulnerability scans and CodeQL analysis on pushes, pull requests, and a weekly schedule.

### Release

The [GitHub Release workflow](./.github/workflows/github-release.yml) and [NuGet Release workflow](./.github/workflows/nuget-release.yml) are initiated when a GitHub release is published.

To publish a release:
1. Create a GitHub release with a tag in the form `v<version>`.
2. Publish the release.
3. Confirm that the GitHub Release workflow uploads `NuciAPI.Middleware.Security.<version>.nupkg` and appends its SHA256 checksum to the release notes.
4. Confirm that the NuGet Release workflow publishes the same package version to NuGet.org.

Both workflows derive the package version from the tag and compile in `Release` configuration. The NuGet Release workflow uses [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) with GitHub Actions OIDC, the repository's `NUGET_USER` secret, and a short-lived NuGet.org API key. Neither workflow signs the package.

Before publishing, configure a NuGet.org Trusted Publishing policy for owner `hmlendea`, repository `nuciapi.middleware.security`, and workflow file `nuget-release.yml`. Add the NuGet profile name, not an email address, as the `NUGET_USER` repository secret.

### Dependencies

| Package | Version | Scope | Purpose |
|---------|---------|-------|---------|
| `Microsoft.AspNetCore.App` | 10.0 | Runtime | Provides the ASP.NET Core middleware and HTTP abstractions. |
| `NuciAPI.Middleware` | 2.0.2 | Runtime | Provides the base middleware contract and shared header names. |
| `NuciWeb.Geolocation` | 1.0.0 | Runtime | Resolves client IP addresses to country codes. |
| `NuciWeb.HTTP` | 1.7.3 | Runtime | Provides client IP and hostname network utilities. |
| `Microsoft.NET.Test.Sdk` | 18.3.0 | Test | Executes tests via the .NET test host. |
| `Moq` | 4.20.72 | Test | Provides test doubles. |
| `NUnit` | 4.5.1 | Test | Provides the unit-testing framework. |
| `NUnit3TestAdapter` | 6.2.0 | Test | Integrates NUnit discovery and execution with the .NET test host. |

## ⚙️ GitHub Actions

| Workflow | Purpose | What it does |
|----------|---------|--------------|
| [.NET](https://github.com/hmlendea/nuciapi.middleware.security/blob/master/.github/workflows/dotnet.yml) | Builds and tests the solution on pushes and pull requests targeting `master`. | Restores dependencies, compiles the solution, and executes the unit tests. |
| [Security](https://github.com/hmlendea/nuciapi.middleware.security/blob/master/.github/workflows/security.yml) | Scans for vulnerable packages and runs CodeQL analysis. | Runs `dotnet list package --vulnerable`, initialises and builds with CodeQL, then performs analysis; also runs on a weekly schedule. |
| [GitHub Release](https://github.com/hmlendea/nuciapi.middleware.security/blob/master/.github/workflows/github-release.yml) | Packages a release when a GitHub release is published. | Packs the `NuciAPI.Middleware.Security` NuGet package asset and appends its SHA256 checksum to the release notes. |
| [NuGet.org Release](https://github.com/hmlendea/nuciapi.middleware.security/blob/master/.github/workflows/nuget-release.yml) | Publishes the package to NuGet.org when a GitHub release is published. | Publishes the package via NuGet Trusted Publishing with GitHub Actions OIDC. |

## 🗂️ Project Structure

The solution separates the distributable middleware library from its NUnit test project.

### Projects and Packages

| Project | Type | Purpose |
|---------|------|---------|
| [NuciAPI.Middleware.Security](./NuciAPI.Middleware.Security/NuciAPI.Middleware.Security.csproj) | NuGet library | Implements header validation, replay protection, scanner protection, geolocation whitelisting, and geolocation blacklisting. |
| [NuciAPI.Middleware.Security.ArchitectureTests](./NuciAPI.Middleware.Security.ArchitectureTests/NuciAPI.Middleware.Security.ArchitectureTests.csproj) | NUnit architecture test project | Verifies dependency rules and project/source file conventions. |
| [NuciAPI.Middleware.Security.IntegrationTests](./NuciAPI.Middleware.Security.IntegrationTests/NuciAPI.Middleware.Security.IntegrationTests.csproj) | NUnit integration test project | Verifies the hosted middleware pipeline, HTTP responses, validation, replay protection, scanner bans, and endpoint delegation. |
| [NuciAPI.Middleware.Security.UnitTests](./NuciAPI.Middleware.Security.UnitTests/NuciAPI.Middleware.Security.UnitTests.csproj) | NUnit test project | Verifies middleware registration, validation, replay detection, and scanner filtering. |

### Directories

| Directory | Purpose |
|-----------|---------|
| [`.github/workflows`](./.github/workflows) | Contains continuous integration, GitHub Release, and NuGet.org publication automation. |
| [`NuciAPI.Middleware.Security`](./NuciAPI.Middleware.Security) | Contains the middleware library source. |
| [`NuciAPI.Middleware.Security.ArchitectureTests`](./NuciAPI.Middleware.Security.ArchitectureTests) | Contains the architecture tests. |
| [`NuciAPI.Middleware.Security.IntegrationTests`](./NuciAPI.Middleware.Security.IntegrationTests) | Contains the hosted NUnit integration tests. |
| [`NuciAPI.Middleware.Security.UnitTests`](./NuciAPI.Middleware.Security.UnitTests) | Contains the NUnit unit tests. |

## 🏗️ Architecture

NuciAPI.Middleware.Security is an ASP.NET Core middleware pipeline library composed of independent scanner, geolocation-whitelisting, geolocation-blacklisting, header-validation, and replay-protection components backed by process-local `IMemoryCache` state, with consumers owning host composition, middleware ordering, and exception translation.

See the [Architecture Documentation](./ARCHITECTURE.md) for the system context, principal components, runtime processes, ownership boundaries, dependencies, constraints, and extension points.

## 📚 Documentation

A `docs/` knowledge base complements the root `ARCHITECTURE.md` and other root policy documents. It covers architecture deep dives, component behaviour, state semantics, testing strategy, usage examples, and troubleshooting.

| Resource | Description |
|----------|-------------|
| [docs/INDEX.md](./docs/INDEX.md) | Master documentation index and navigation. |
| [docs/quick-start.md](./docs/quick-start.md) | Getting started guide for consumers. |
| [docs/architecture.md](./docs/architecture.md) | Architectural deep dive complementing root `ARCHITECTURE.md`. |
| [docs/state-and-persistence.md](./docs/state-and-persistence.md) | Replay nonce and scanner IP-ban state semantics. |
| [docs/testing.md](./docs/testing.md) | Test strategy, organisation, and coverage. |
| [docs/api-reference/INDEX.md](./docs/api-reference/INDEX.md) | Public API surface reference. |

## 🧾 Data Formats and Protocols

| Format or Protocol | Specification | Purpose |
|--------------------|---------------|---------|
| Client identifier header | `NuciApiHeaderNames.ClientId`; text longer than three characters | Identifies the client and contributes to replay nonce keys. |
| Request identifier header | `NuciApiHeaderNames.RequestId`; uppercase GUID | Uniquely identifies a request and contributes to replay nonce keys. |
| Timestamp header | `NuciApiHeaderNames.Timestamp`; valid `DateTimeOffset` within five minutes of UTC | Establishes request freshness for replay protection. |

## 🤝 Contributing

You are welcome to submit any suggestion, feedback, or modification to this project.

When doing so, please:
- Maintain cross-platform compatibility
- Preserve the existing public contract unless a breaking change is intentional
- Submit focused pull requests that conform to the existing code style
- Maintain your branch synchronised with `master`
- Revise the documentation when functionality changes
- Properly test all modifications, including edge cases and error conditions
- Include tests for additional or modified functionality
- Raise a new [issue](https://github.com/hmlendea/nuciapi.middleware.security/issues) for problems or suggestions

See the [Contributing Guidelines](./CONTRIBUTING.md) for details on how to report issues, suggest enhancements, and submit changes.

## 📜 Code of Conduct

See the [Code of Conduct](./CODE_OF_CONDUCT.md) for the standards of conduct expected in all project spaces.

## 🔗 Related Projects

- [NuciAPI.Middleware](https://github.com/hmlendea/nuciapi.middleware): Base middleware package used by this library.
- [NuciAPI.Middleware.ExceptionHandling](https://github.com/hmlendea/nuciapi.middleware.exceptionhandling): Companion middleware for central exception handling.
- [NuciAPI.Middleware.Logging](https://github.com/hmlendea/nuciapi.middleware.logging): Companion middleware for API request logging.

## 🔒 Security

NuciAPI.Middleware.Security is security-focused middleware that validates request headers, rejects replayed requests, and blocks recognised scanner traffic with temporary IP bans.

For information on reporting security vulnerabilities, see the [Security Policy](./SECURITY.md).

## 💬 Support

For support, please [open an issue](https://github.com/hmlendea/nuciapi.middleware.security/issues).

## 💝 Project Engagement

Discovered a problem with NuciAPI.Middleware.Security or have a suggestion for it? [Open an issue](https://github.com/hmlendea/nuciapi.middleware.security/issues)!

If you find this project useful, consider [funding it](https://hmlendea.go.ro/funding) or starring ⭐️ it on GitHub!

[![Donate](https://raw.githubusercontent.com/hmlendea/readme-assets/master/donate_generic.png)](https://hmlendea.go.ro/funding)

## 📄 License

This project is being distributed under the `GNU General Public License version 3` or later.
See [LICENSE](./LICENSE) for additional information.

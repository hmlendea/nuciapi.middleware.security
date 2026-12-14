# Privacy and Personal Data

This document describes how the `NuciAPI.Middleware.Security` package handles personal data when it runs inside a consuming ASP.NET Core host. The package is a self-hostable middleware library, so the operator of the consuming instance controls its configuration, storage, logs, and request handling. The package does not transmit personal data to the project maintainers; optional geolocation whitelisting and blacklisting transmit client IP addresses to the configured provider.

## 📑 Table of Contents

- [What This Document Covers](#what-this-document-covers)
- [Self-Hosted Deployments](#self-hosted-deployments)
- [Data We Handle](#data-we-handle)
  - [Data Provided to the Application](#data-provided-to-the-application)
  - [Data Generated or Collected by the Application](#data-generated-or-collected-by-the-application)
  - [Data Received from Integrations](#data-received-from-integrations)
- [Processing and Use](#processing-and-use)
- [Storage, Retention, and Deletion](#storage-retention-and-deletion)
- [External Processing and Integrations](#external-processing-and-integrations)
- [Data Protection and Security](#data-protection-and-security)
- [Document Changes](#document-changes)
- [Contact](#contact)

## 🔎 What This Document Covers

This document describes how NuciAPI.Middleware.Security at https://github.com/hmlendea/nuciapi.middleware.security manages personal data. It covers the application conduct and verified integrations described below. Where the software is self-hosted, the instance operator may have separate responsibilities described below.

## 🏠 Self-Hosted Deployments

This document covers the `NuciAPI.Middleware.Security` package as published by the project maintainers. The package runs inside a host application that an operator deploys and runs. The operator controls the instance's configuration, local storage, logs, backups, access controls, data preservation, and request handling. The project maintainers do not control, access, or receive data handled by a deployed instance unless the operator configures the instance to send it.

The package does not send telemetry, update checks, crash reports, email, or analytics to the project maintainers. When geolocation whitelisting or blacklisting is enabled, the client IP is sent to the configured `NuciWeb.Geolocation` provider for country resolution. Scanner protection performs hostname resolution through the host's configured DNS resolver as part of normal operation. When an operator configures reverse proxies, load balancers, or monitoring, those components handle request data under the operator's control.

## 📥 Data We Handle

### Data Provided to the Application

- Consumer APIs and their clients supply the request data that the middleware reads: the client identifier, request identifier, and timestamp headers, the HTTP method, path, and query string, selected request headers and client hints, the user agent, the root-request body, and the client IP address.

### Data Generated or Collected by the Application

- The middleware writes process-local cache entries: a replay nonce keyed by client identifier, request identifier, and request path; a geolocation decision keyed by client IP address; and a scanner ban keyed by client IP address. The package does not generate telemetry, analytics, or diagnostic uploads.

### Data Received from Integrations

- The package receives country results from the configured geolocation provider and hostname results from the host environment. When geolocation whitelisting or blacklisting is enabled, it sends the client IP address to that provider.

## 🧭 Processing and Use

The application processes the data described above for these verified functions:
- Header validation — client identifier, request identifier, and timestamp headers
- Replay protection — timestamp header, client identifier, request identifier, and request path, stored as a short-lived nonce
- Geolocation whitelisting — client IP address sent to the configured geolocation provider, and returned country code, used to permit configured countries
- Geolocation blacklisting — client IP address sent to the configured geolocation provider, and returned country code, used to block configured countries
- Scanner protection — request path, query string, selected headers, client hints, user agent, root-request body, client IP address, and resolved hostnames, used to detect recognised scanner signatures and to record a temporary ban

## 🗄️ Storage, Retention, and Deletion

Replay nonces and scanner bans are stored in the host process's `IMemoryCache`, not in a database, file, or external store. Replay nonces expire after five minutes; scanner bans expire after ten hours. The package does not persist this data beyond cache expiry, and a process restart removes all cache state. The project maintainers do not receive, store, or back up this data. In a self-hosted deployment, the operator controls cache configuration, process lifetime, log capture, and any backup of the host.

## 🔗 External Processing and Integrations

The package does not send data to the project maintainers, analytics providers, or other third parties. Geolocation whitelisting and blacklisting send client IP addresses to the configured geolocation provider; the provider's privacy policy and retention practices apply. Scanner protection performs hostname resolution through the host's configured DNS resolver, which is part of the host network environment. Any reverse proxy, load balancer, monitoring agent, or log destination that handles request data is configured and controlled by the operator.

## 🛡️ Data Protection and Security

The package keeps transient replay and scanner state in the host process's `IMemoryCache` with fixed absolute expiries, and it does not write this state to disk, a database, or an external service. The package performs no authentication, does not store credentials, and does not emit the data it reads to logs. In a self-hosted deployment, the operator is responsible for updating the package, protecting configuration and secrets, controlling access to the host and its logs, limiting network exposure, configuring reverse proxy trust, and securing backups and monitoring. No safeguard provides absolute security.

The original maintainers are not responsible for changes, modifications, or privacy issues introduced by downstream forks.

## 🔄 Document Changes

Update this document when application data processes, storage, integrations, or deployment responsibilities change. The current version is published at [PRIVACY.md](./PRIVACY.md).

## 📬 Contact

For questions about application data handling, contact the project maintainers. For a self-hosted instance, contact the instance operator, unless the project explicitly manages the request. Include the package version and the middleware involved when raising a data-handling question through the [repository issue tracker](https://github.com/hmlendea/nuciapi.middleware.security/issues); do not send passwords, access tokens, or other secrets.

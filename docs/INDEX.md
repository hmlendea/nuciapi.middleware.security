# Documentation Index

This directory contains the documentation knowledge base for the `NuciAPI.Middleware.Security` repository.

## Repository summary

`NuciAPI.Middleware.Security` is an ASP.NET Core middleware library that adds opt-in request protections for consuming APIs: required-header validation, short-window replay detection, geolocation whitelisting or blacklisting, and scanner or bot blocking with temporary IP bans. The consuming API owns hosting, middleware ordering, exception translation, proxy configuration, and endpoint execution; the package owns policy components and process-local cache state.

## Root document map

- [Architecture](../ARCHITECTURE.md) — system context, components, runtime process, data, flows, dependencies, constraints, extension points.
- [Security Policy](../SECURITY.md) — vulnerability reporting and disclosure.
- [Privacy Policy](../PRIVACY.md) — data handling and personal-data description.
- [Contributing Guidelines](../CONTRIBUTING.md) — contribution workflow.

## Documentation catalogue

| Resource | Description |
|----------|-------------|
| [Repository overview](./repository-overview.md) | Repository purpose, scope, entry points, deployment context. |
| [Repository structure](./repository-structure.md) | Source tree layout, module organisation, docs navigation. |
| [Quick start](./quick-start.md) | Getting started guide for newcomers. |
| [Architecture](./architecture.md) | Architectural deep dive complementing the root `ARCHITECTURE.md`. |
| [Security model](./security.md) | Security model, threats, mitigations complementing the root `SECURITY.md`. |
| [Behaviour and flows](./behaviour.md) | User-facing behaviours and security flows. |
| [Components](./components.md) | Per-component deep dives. |
| [Dependencies](./dependencies.md) | External and internal dependencies. |
| [Data and state](./state-and-persistence.md) | Cache state, nonce and ban semantics, persistence boundaries. |
| [Testing](./testing.md) | Test strategy, organisation, coverage. |
| [API usage examples](./api-usage-examples.md) | Example requests, headers, and responses. |
| [Troubleshooting](./troubleshooting.md) | Common issues and resolutions. |

## Navigation aids

- **Start here:** [Quick start](./quick-start.md).
- **Deep dive:** [Architecture](./architecture.md).

## Maintenance metadata

- **Last reviewed:** 2026-12-02
- **Owner:** Horațiu Mlendea
- **Coverage status:** Core behaviours, architecture, security, state, testing, and usage are documented; release automation and contribution lifecycle details live in the root documents.

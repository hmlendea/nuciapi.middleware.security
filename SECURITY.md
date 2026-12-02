# Security Policy

This policy covers security vulnerabilities in NuciAPI.Middleware.Security, a security-focused ASP.NET Core middleware package distributed through NuGet and GitHub Releases. The latest maintained version is 1.0.7. Please report vulnerabilities privately so they can be validated and remediated before public disclosure.

## 📑 Table of Contents

- [Supported Versions](#supported-versions)
- [Reporting a Vulnerability](#reporting-a-vulnerability)
- [Scope](#scope)
- [Disclosure Policy](#disclosure-policy)
- [Automated Security Scanning](#automated-security-scanning)

## 🛡️ Supported Versions

Use this table to indicate which project versions currently receive security maintenance.
<!-- `Latest version` is literal text and must not be replaced with a version number. -->

| Version | Distribution Channel | Supported |
|---------|--------------------|-----------|
| Latest version | NuGet | ✅ |
| Latest version | GitHub Releases | ✅ |
| Latest version | Unofficial third-party distribution channels | ❌ |
| Preceding versions | Any distribution channel | ❌ |

## 🚨 Reporting a Vulnerability

Please do not disclose suspected vulnerabilities publicly before maintainers have had an opportunity to validate and remediate them.

To report a vulnerability:
- [GitHub Security Advisories](https://github.com/hmlendea/nuciapi.middleware.security/security/advisories)
- Contact the maintainers directly

## 📌 Scope

The original maintainers are not responsible for changes, modifications, or security issues introduced by downstream forks.

The subsequent report categories are in scope for this repository:
- Request header validation logic
- Replay-protection logic
- Scanner detection logic
- Request blocking logic
- Temporary IP-ban logic

The subsequent categories are out of scope unless explicitly stated to the contrary:
- Vulnerabilities in applications or infrastructure that consume this package
- Vulnerabilities in the .NET runtime, ASP.NET Core, or third-party dependencies

## 📢 Disclosure Policy

This project follows coordinated disclosure:
1. Vulnerabilities are investigated privately.
2. A remediation plan is prepared and validated.
3. Public disclosure is published after a fix, mitigation, or agreed risk decision is available.
4. Credit is attributed in accordance with reporter preference and project policy.

## 🔍 Automated Security Scanning

This repository runs automated security scans on every push, pull request, and weekly schedule. The scan includes:
- **Vulnerable package detection** Checks all direct and transitive NuGet dependencies for known vulnerabilities using `dotnet list package --vulnerable --include-transitive`
- **CodeQL static analysis** Performs semantic code analysis for C# security issues using GitHub CodeQL

Results are published to the [Security](https://github.com/hmlendea/nuciapi.middleware.security/security) tab and the [Actions](https://github.com/hmlendea/nuciapi.middleware.security/actions/workflows/security.yml) workflow page.

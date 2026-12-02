# Logging

This package does not log. It performs no logging of request contents (headers, path, query, body, client IP) or security-relevant audit events, and emits no telemetry to maintainers or external services.

| Requirement | Package status | Responsible party |
|-------------|----------------|-------------------|
| Logging framework | None configured | Not the package |
| Log levels | None | Not the package |
| Structured fields | None | Not the package |
| Correlation / tracing | None | Not the package |
| Sinks/destinations | None | Consuming host |
| Redaction/masking | None | Consuming host |
| Retention/rotation | None | Consuming host |
| Sampling | None | Not applicable |
| Error logging | Not performed | Consuming host |
| Audit logging | Not performed | Consuming host |
| Configuration | No package logging configuration | Not applicable |

Diagnostics (logging, metrics, response formatting) are entirely consumer-level responsibilities. Consumers should log scanner blocks, validation failures, and exceptions according to their own audit/security policies.

# Logging and error handling

Status, 27 October 2026: Phase 3 logging/error foundation implemented and tested. Feature-specific audit events remain with their owning modules.

Use Serilog with structured console/local rolling-file output, configured minimum levels and retention. Logs live outside source and are ignored. Request/trace IDs connect client ProblemDetails to server diagnostics. Log startup, unexpected exceptions, database/storage/background failures and minimal security events.

Never log passwords, access/refresh/verification/reset tokens, cookies, authorization headers, secret keys, reset links, SQL connection credentials or sensitive request bodies. Redact SignalR access_token query values and avoid default request-body logging. Capture account identifiers only where operationally necessary; personal text/messages/media are not routine diagnostics.

Global exception handling maps known validation/authorization/not-found/conflict failures to documented HTTP status and ProblemDetails. Unexpected failures return a safe title and traceId while diagnostic details remain on the server. Production responses have no stack trace, SQL or filesystem paths. Preserve cancellation semantics instead of reporting every aborted browser request as a server failure.

Identity/user use cases return safe domain results; do not broadly swallow SQL errors or turn every exception into 200. Expected unique-key races become the specified idempotent/conflict result. Storage cleanup failures are recorded without exposing file keys to clients and are retried by bounded recovery.

Tests capture representative logs and assert secrets are absent, confirm sanitized ProblemDetails, and correlate trace IDs. Future moderation audit events are persistent restricted records with a different purpose than general diagnostics.

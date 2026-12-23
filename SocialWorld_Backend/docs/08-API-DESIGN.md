# API design

Status: proposed contracts. No endpoint is implemented or deployed. The [catalogue](22-API-ENDPOINT-CATALOGUE.md) tracks the planned module ownership.

## HTTP and contracts

Use /api with resource routes, JSON camelCase DTOs, GUID identifiers, UTC ISO 8601 timestamps and explicit cancellation tokens. Responses project allowed fields rather than exposing EF or Identity entities. Existing contracts evolve additively; introduce versioned routes only when a breaking change requires them.

POST creates a resource with 201 and Location; GET returns 200; PUT sets an idempotent relationship/flag and returns 204; DELETE removes a relationship with 204. PATCH modifies an owned resource, with rowversion/If-Match returning 412 on stale edits. Use 400 for malformed/validation input, 401 for missing/invalid authentication, 403 for explicit policy denials, 404 for missing or inaccessible private resources, 409 for uniqueness/business conflicts, 413 for upload size, 415 for media type, 429 for limits and 500 for sanitized unexpected failures.

## Validation and errors

Validate DTO required fields, lengths, enum bounds, pagination and media limits at the API boundary; use cases enforce business rules; SQL constraints close race conditions. Never determine ownership from an input userId.

ProblemDetails includes type, title, status, detail, instance and traceId. ValidationProblemDetails additionally carries field errors. Details never include stack traces, SQL, storage paths, passwords or credentials.

Proposed error example:

```json
{"type":"about:blank","title":"Validation failed","status":400,"errors":{"username":["Use 3–30 letters, digits or underscores."]},"traceId":"example-request"}
```

## Pagination and concurrency

Feed, messages, comments and notifications use opaque keyset cursors with stable (CreatedAtUtc, Id) ordering, default limit 20 and maximum 50. Return {items, nextCursor, hasMore}. Validate cursor format and parameter consistency. Small search/admin pages may use bounded offset pagination. Do not serialize unlimited relationships or media.

Likes/follows/saves use idempotent PUT/DELETE semantics backed by unique keys; no duplicate count increment on retry. Mutations spanning multiple rows are transactional. ClientMessageId de-duplicates messaging retries.

## Security and documentation

Default endpoints require a validated JWT and current active session. Anonymous auth bootstrap/recovery and explicitly public reads are exceptions. Cookie operations require CSRF protection and validated Origin. Media and SignalR obey the same content access policy. Rate limits apply especially to auth, uploads, search and messaging.

Use ASP.NET built-in OpenAPI 10 document generation and Swagger UI as a viewer, with bearer security definitions and accurate responses. Do not introduce two competing document generators. OpenAPI schemas, example requests/responses and per-endpoint validation/status behavior become executable evidence in each module, rather than treating this catalogue as implemented functionality.

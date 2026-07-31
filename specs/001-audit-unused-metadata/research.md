# Research: Account-Wide Metadata Usage Audit

**Feature**: `001-audit-unused-metadata` | **Date**: 2026-07-31

## R1: Stripe Data Access Pattern for Full-Account Scan

**Decision**: Use Stripe.NET `ListAutoPagingAsync` on each supported object type's list endpoint to enumerate all objects and read `metadata` from each returned object.

**Rationale**: Full enumeration guarantees a point-in-time snapshot consistent with list API freshness. The Search API has indexing lag (up to minutes) and is unsuitable for accurate usage-percentage calculations across an entire population. `ListAutoPagingAsync` handles cursor pagination automatically and is the recommended SDK pattern.

**Alternatives considered**:
- **Search API per key** — Rejected: requires knowing keys upfront; cannot discover unknown keys; indexing delay violates accuracy requirement (SC-002).
- **Stripe Sigma / Reporting** — Rejected: not available in all accounts; adds external dependency outside app scope.
- **Manual pagination with `List`** — Rejected: more error-prone than auto-pagination; same data source.

## R2: Supported Object Types and SDK Services

**Decision**: Implement a registry mapping each `StripeObjectType` to its Stripe.NET V1 list service and update service:

| Object Type      | List Service              | Update Service            |
|------------------|---------------------------|---------------------------|
| Customer         | `Customers`               | `Customers`               |
| Subscription     | `Subscriptions`           | `Subscriptions`           |
| Product          | `Products`                | `Products`                |
| Price            | `Prices`                  | `Prices`                  |
| Invoice          | `Invoices`                | `Invoices`                |
| PaymentIntent      | `PaymentIntents`          | `PaymentIntents`          |
| Charge           | `Charges`                 | `Charges`                 |
| Refund           | `Refunds`                 | `Refunds`                 |

**Rationale**: Matches FR-002 minimum set. All are updateable Stripe objects with `metadata` per Stripe API documentation.

**Alternatives considered**:
- **Scan only customers** — Rejected: spec requires multiple object types.
- **Scan all 50+ metadata-capable types in v1** — Rejected: scope creep; extensible registry allows future types without v1 delay.

## R3: Metadata Key Deletion Mechanism

**Decision**: Remove a metadata key by calling the object-type update endpoint with the key set to an empty string (`metadata[key]=""`), using object IDs captured during the scan (stored in `MetadataKeyFinding.AffectedObjectIds`).

**Rationale**: Stripe documents empty string as the correct single-key deletion mechanism. Re-scanning to find IDs at delete time would be slow and could miss objects if data changed.

**Alternatives considered**:
- **Clear all metadata** (`metadata=""`) — Rejected: would remove unrelated keys; violates FR-010.
- **Search at delete time** — Rejected: indexing lag and duplicate API work.

## R4: Credential Handling

**Decision**: Accept Stripe restricted API key (`rk_`) via secure connection UI; store in `ProtectedSessionStorage` or server-side session scoped to the Blazor circuit; never log, persist to disk, or echo in error messages. Validate key on connect with a lightweight API call (e.g., retrieve account balance or list with limit 1).

**Rationale**: Aligns with constitution Security by Design (FR-012, SC-006) and Stripe best practices recommending restricted keys over secret keys.

**Alternatives considered**:
- **Environment variable only** — Rejected: spec requires user connect flow (FR-001); env var acceptable as dev fallback.
- **OAuth Connect** — Rejected: out of scope for single-account admin tool v1.

## R5: Scan Progress and Long-Running Operations

**Decision**: Run scans as background `Task` on the server with a scoped `IScanProgressStore` tracking per-session state (status, current object type, objects processed, errors). Blazor UI polls or uses `PeriodicTimer` to refresh progress display. Deletion jobs use the same pattern.

**Rationale**: Blazor Server keeps state on server; background task with progress store avoids blocking the UI circuit during multi-minute scans. No additional infrastructure (Redis, message bus) needed for v1 single-user sessions.

**Alternatives considered**:
- **Synchronous scan on button click** — Rejected: large accounts would timeout the circuit (edge case: very large accounts).
- **Hangfire / external queue** — Rejected: unnecessary complexity for v1.

## R6: Usage Calculation and Flagging Logic

**Decision**: Domain service `MetadataUsageAnalyzer` computes:
- `ObjectsWithKey / TotalObjects * 100` per (object type, key)
- `IsUnderused = usagePercent < UnderusedThreshold` (default 10%, configurable constant in Application layer)
- Key presence = key exists in object's metadata dictionary (empty value still counts as present)

**Rationale**: Matches spec assumptions; pure domain logic testable without Stripe.

**Alternatives considered**:
- **Value consistency check** — Rejected: spec defines presence-only usage.

## R7: Error Handling and Partial Failures

**Decision**: Use explicit result types (`OperationResult<T>`, `DeletionOutcome`) with success count, failure count, and per-object failure details (object id, object type, error code/message sanitized). Transient Stripe errors retry up to 3 times with exponential backoff for delete operations.

**Rationale**: Constitution III Explicit Error Handling; FR-011, FR-013.

**Alternatives considered**:
- **Throw on first failure** — Rejected: violates partial-result reporting requirement.

## R8: UI Technology Constraints

**Decision**: Blazor Server pages with HTML + Tailwind v4 (standalone CLI at `tools/tailwind/`), Lucide icons via inline SVG or small icon component, Chart.js for usage-percentage bar charts in review views. No third-party Blazor component libraries.

**Rationale**: User-provided project constraints.

**Alternatives considered**: All component libraries listed in constraints — rejected per project rules.

## R9: Testing Strategy

**Decision**:
- **Unit tests** (xUnit v3 + NSubstitute): `MetadataUsageAnalyzer`, scan orchestration, deletion orchestration with mocked `IStripeMetadataRepository`.
- **Integration tests** (optional, mocked HTTP): Infrastructure Stripe adapter against recorded responses.
- **E2E** (Playwright): connect (test key), run scan, filter flagged, confirm delete flow against Stripe test mode.

**Rationale**: Constitution IV Testability; project testing standards.

**Alternatives considered**: FluentAssertions, Moq — rejected per project rules.

## R10: Project Structure

**Decision**: Clean architecture multi-project layout under `src/` with four projects (Domain, Application, Infrastructure, Web) and matching test projects under `tests/`.

**Rationale**: Constitution II Separation of Concerns; user architecture constraints.

**Alternatives considered**:
- **Single project** — Rejected: violates clean architecture and testability goals.

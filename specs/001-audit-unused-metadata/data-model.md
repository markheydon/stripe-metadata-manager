# Data Model: Account-Wide Metadata Usage Audit

**Feature**: `001-audit-unused-metadata` | **Date**: 2026-07-31

## Overview

Entities live in the **Domain** layer. Session-scoped scan/deletion state lives in **Application** layer stores (not persisted to disk). No database in v1.

---

## Enumerations

### `StripeObjectType`

Represents a Stripe resource type that supports metadata.

| Value            | Display Name     |
|------------------|------------------|
| `Customer`       | Customer         |
| `Subscription`   | Subscription     |
| `Product`          | Product          |
| `Price`            | Price            |
| `Invoice`          | Invoice          |
| `PaymentIntent`    | Payment Intent   |
| `Charge`           | Charge           |
| `Refund`           | Refund           |

**Validation**: Only registered types in `IStripeObjectTypeRegistry` are scannable.

### `ScanStatus`

| Value        | Description                              |
|--------------|------------------------------------------|
| `NotStarted` | No scan has been run in this session     |
| `Running`    | Scan in progress                         |
| `Completed`  | Scan finished successfully               |
| `Failed`     | Scan terminated with unrecoverable error |
| `Cancelled`  | User cancelled mid-scan (future)         |

### `DeletionJobStatus`

| Value        | Description                                |
|--------------|--------------------------------------------|
| `Pending`    | Awaiting user confirmation                 |
| `Running`    | Deletion in progress                       |
| `Completed`  | Finished (may include partial failures)    |
| `Failed`     | Job failed before processing any objects   |

---

## Domain Entities

### `StripeAccountContext`

Session context for the connected account.

| Field           | Type     | Rules                                      |
|-----------------|----------|--------------------------------------------|
| `AccountId`     | string   | Stripe account id (`acct_...`), set after validation |
| `LiveMode`      | bool     | From first successful API response         |
| `ConnectedAt`   | DateTime | UTC timestamp                              |

**Notes**: API key is NOT stored on this entity; held separately in session security store.

---

### `StripeObjectSnapshot`

Lightweight representation of a Stripe object during scan (not persisted long-term).

| Field        | Type                    | Rules                                |
|--------------|-------------------------|--------------------------------------|
| `ObjectType` | `StripeObjectType`      | Required                             |
| `ObjectId`   | string                  | Stripe id (`cus_`, `sub_`, etc.)     |
| `Metadata`   | `IReadOnlyDictionary<string, string>` | May be empty |

---

### `MetadataKeyFinding`

Core scan result: usage statistics for one key on one object type.

| Field                 | Type                 | Rules                                           |
|-----------------------|----------------------|-------------------------------------------------|
| `ObjectType`          | `StripeObjectType`   | Required                                        |
| `Key`                 | string               | 1–40 chars; no `[` or `]` per Stripe rules      |
| `TotalObjectCount`    | int                  | ≥ 0                                             |
| `ObjectsWithKeyCount` | int                  | 0 ≤ count ≤ TotalObjectCount                    |
| `UsagePercent`        | decimal              | 0–100, computed                                 |
| `IsUnderused`         | bool                 | `UsagePercent < UnderusedThreshold`             |
| `AffectedObjectIds`   | `IReadOnlyList<string>` | IDs of objects carrying this key (for delete) |

**Computed**:
```
UsagePercent = TotalObjectCount == 0 ? 0 : (ObjectsWithKeyCount / TotalObjectCount) * 100
IsUnderused = UsagePercent < UnderusedThreshold (default 10)
```

**Invariant**: `AffectedObjectIds.Count == ObjectsWithKeyCount`

---

### `MetadataScanResult`

Aggregate output of a completed scan.

| Field              | Type                              | Rules                    |
|--------------------|-----------------------------------|--------------------------|
| `ScanId`           | Guid                              | Unique per scan          |
| `StartedAt`        | DateTime                          | UTC                      |
| `CompletedAt`      | DateTime?                         | Set when completed       |
| `Status`           | `ScanStatus`                      |                          |
| `Findings`         | `IReadOnlyList<MetadataKeyFinding>` | All key×type combinations |
| `ObjectTypeTotals` | `Dictionary<StripeObjectType, int>` | Total objects per type   |
| `Errors`           | `IReadOnlyList<ScanError>`        | Non-fatal per-type errors |

---

### `ScanError`

| Field        | Type               | Rules                          |
|--------------|--------------------|--------------------------------|
| `ObjectType` | `StripeObjectType` | Type that failed               |
| `Message`    | string             | Sanitized; no API keys         |
| `IsFatal`    | bool               | Stopped entire scan if true    |

---

### `DeletionJob`

User-initiated bulk metadata key removal.

| Field              | Type                 | Rules                                    |
|--------------------|----------------------|------------------------------------------|
| `JobId`            | Guid                 | Unique                                   |
| `ObjectType`       | `StripeObjectType`   | Target type                              |
| `MetadataKey`      | string               | Key to remove                            |
| `TargetObjectIds`  | `IReadOnlyList<string>` | From finding at confirmation time   |
| `Status`           | `DeletionJobStatus`  |                                          |
| `StartedAt`        | DateTime             | UTC                                      |
| `CompletedAt`      | DateTime?            |                                          |
| `Outcomes`         | `IReadOnlyList<ObjectDeletionOutcome>` | Per-object results |

---

### `ObjectDeletionOutcome`

| Field        | Type               | Rules                                |
|--------------|--------------------|--------------------------------------|
| `ObjectId`   | string             | Stripe object id                     |
| `ObjectType` | `StripeObjectType` |                                      |
| `Succeeded`  | bool               |                                      |
| `ErrorMessage` | string?          | Sanitized; null on success           |

---

### `DeletionSummary`

Aggregate result for UI display.

| Field           | Type | Rules                    |
|-----------------|------|--------------------------|
| `SuccessCount`  | int  |                          |
| `FailureCount`  | int  |                          |
| `TotalAttempted`| int  | SuccessCount + FailureCount |

**Invariant**: `TotalAttempted == TargetObjectIds.Count`

---

## Application State (Session-Scoped, Not Domain)

### `ScanProgress`

| Field                    | Type               | Purpose                          |
|--------------------------|--------------------|----------------------------------|
| `Status`                 | `ScanStatus`       | Current scan state               |
| `CurrentObjectType`      | `StripeObjectType?`| Type being scanned               |
| `ProcessedObjectCount`   | int                | Objects enumerated so far        |
| `CompletedObjectTypes`   | int                | Types fully scanned              |
| `TotalObjectTypes`       | int                | Usually 8                        |
| `LastUpdatedAt`          | DateTime           | For stale detection              |

### `DeletionProgress`

| Field              | Type                 | Purpose                    |
|--------------------|----------------------|----------------------------|
| `JobId`            | Guid                 |                            |
| `ProcessedCount`   | int                  |                            |
| `TotalCount`       | int                  |                            |
| `Status`           | `DeletionJobStatus`  |                            |

---

## Relationships

```text
StripeAccountContext (1) ── session ── (0..1) MetadataScanResult
MetadataScanResult (1) ── contains ── (*) MetadataKeyFinding
MetadataKeyFinding (*) ── references ── (*) StripeObjectSnapshot (via AffectedObjectIds)
DeletionJob (1) ── targets ── (1) MetadataKeyFinding (by ObjectType + Key)
DeletionJob (1) ── contains ── (*) ObjectDeletionOutcome
```

---

## State Transitions

### Scan

```text
NotStarted → Running → Completed
Running → Failed
Running → Cancelled (future)
```

### Deletion Job

```text
Pending → Running → Completed
Pending → Failed (validation error)
Running → Completed (with partial failures still Completed)
```

---

## Validation Rules (System Boundaries)

| Input                    | Rule                                              |
|--------------------------|---------------------------------------------------|
| API key                  | Non-empty; starts with `rk_` or `sk_`; not logged |
| Metadata key (display)   | Matches finding from scan; not user free-text     |
| Underused threshold      | Fixed 10% in v1 (Application constant)            |
| Sample object IDs (UI)   | Max 100 displayed; full list available for delete |

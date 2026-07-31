# Application Service Contracts

**Feature**: `001-audit-unused-metadata` | **Date**: 2026-07-31

These contracts define the Application layer public interfaces. Implementations live in `StripeMetadataManager.Application` and `StripeMetadataManager.Infrastructure`. UI (`Web`) depends only on these abstractions.

---

## `IStripeConnectionService`

Establishes and validates Stripe account connection for the current session.

### `ConnectAsync`

```text
ConnectAsync(string apiKey, CancellationToken cancellationToken = default)
  → Task<ConnectionResult>
```

| Parameter   | Type   | Description                                      |
|-------------|--------|--------------------------------------------------|
| `apiKey`    | string | Restricted or secret key; never persisted to disk |

**Returns** `ConnectionResult`:
| Field       | Type    | Description                    |
|-------------|---------|--------------------------------|
| `Succeeded` | bool    |                                |
| `AccountId` | string? | Stripe account id on success   |
| `LiveMode`  | bool    |                                |
| `ErrorMessage`| string? | Sanitized; no key echoed       |

**Failures**: Invalid key, network error, insufficient permissions.

### `Disconnect`

```text
Disconnect()
  → void
```

Clears session credentials and scan state.

### `IsConnected`

```text
IsConnected
  → bool
```

---

## `IMetadataScanService`

Orchestrates account-wide metadata scans.

### `StartScanAsync`

```text
StartScanAsync(CancellationToken cancellationToken = default)
  → Task<Guid>
```

Starts background scan. Returns `scanId`.

**Preconditions**: `IStripeConnectionService.IsConnected == true`, no scan `Running`.

**Failures**: Not connected, scan already running → throws `InvalidOperationException` with user-safe message.

### `GetScanProgress`

```text
GetScanProgress()
  → ScanProgressDto
```

| Field                  | Type     |
|------------------------|----------|
| `ScanId`               | Guid?    |
| `Status`               | string   |
| `CurrentObjectType`    | string?  |
| `ProcessedObjectCount` | int      |
| `CompletedObjectTypes` | int      |
| `TotalObjectTypes`     | int      |

### `GetScanResult`

```text
GetScanResult(Guid scanId)
  → MetadataScanResultDto?
```

Returns null if scan not found or not completed.

**MetadataScanResultDto**:
| Field              | Type                        |
|--------------------|-----------------------------|
| `ScanId`           | Guid                        |
| `StartedAt`        | DateTime                    |
| `CompletedAt`      | DateTime?                   |
| `Status`           | string                      |
| `Findings`         | `MetadataKeyFindingDto[]`   |
| `ObjectTypeTotals` | `Dictionary<string, int>` |
| `Errors`           | `ScanErrorDto[]`            |

**MetadataKeyFindingDto**:
| Field                 | Type       |
|-----------------------|------------|
| `ObjectType`          | string     |
| `Key`                 | string     |
| `TotalObjectCount`    | int        |
| `ObjectsWithKeyCount` | int        |
| `UsagePercent`        | decimal    |
| `IsUnderused`         | bool       |
| `SampleObjectIds`     | string[]   | Max 100 ids for UI |

### `GetFindingDetail`

```text
GetFindingDetail(Guid scanId, string objectType, string key)
  → MetadataKeyFindingDetailDto?
```

Includes full `AffectedObjectIds` for deletion confirmation (may be large).

---

## `IMetadataDeletionService`

Bulk metadata key removal.

### `PrepareDeletion`

```text
PrepareDeletion(Guid scanId, string objectType, string key)
  → DeletionPreviewDto
```

| Field              | Type   |
|--------------------|--------|
| `ObjectType`       | string |
| `MetadataKey`      | string |
| `AffectedCount`    | int    |
| `ConfirmationToken`| Guid   | Short-lived token binding preview |

**Failures**: Finding not found, scan stale, zero affected objects.

### `ConfirmDeletionAsync`

```text
ConfirmDeletionAsync(Guid confirmationToken, CancellationToken cancellationToken = default)
  → Task<Guid>
```

Starts background deletion job. Returns `jobId`.

**Preconditions**: Valid confirmation token not expired (15 min TTL).

### `GetDeletionProgress`

```text
GetDeletionProgress(Guid jobId)
  → DeletionProgressDto
```

### `GetDeletionResult`

```text
GetDeletionResult(Guid jobId)
  → DeletionResultDto?
```

**DeletionResultDto**:
| Field           | Type                    |
|-----------------|-------------------------|
| `JobId`         | Guid                    |
| `Status`        | string                  |
| `SuccessCount`  | int                     |
| `FailureCount`  | int                     |
| `Failures`      | `ObjectDeletionFailureDto[]` |

**ObjectDeletionFailureDto**:
| Field          | Type   |
|----------------|--------|
| `ObjectId`     | string |
| `ObjectType`   | string |
| `ErrorMessage` | string |

---

## `IMetadataUsageAnalyzer` (Domain-facing, Application)

Pure analysis; no Stripe dependency.

```text
Analyze(
  IReadOnlyDictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>> snapshots,
  decimal underusedThresholdPercent = 10
)
  → IReadOnlyList<MetadataKeyFinding>
```

---

## `IStripeMetadataRepository` (Infrastructure)

Stripe API adapter; implemented in Infrastructure only.

```text
ListObjectsAsync(StripeObjectType objectType, CancellationToken cancellationToken)
  → IAsyncEnumerable<StripeObjectSnapshot>

UpdateMetadataRemoveKeyAsync(
  StripeObjectType objectType,
  string objectId,
  string metadataKey,
  CancellationToken cancellationToken
)
  → Task<StripeUpdateResult>

ValidateCredentialsAsync(CancellationToken cancellationToken)
  → Task<StripeAccountContext>
```

**StripeUpdateResult**: `{ Succeeded: bool, ErrorMessage?: string }`

---

## UI Page Contract (Blazor Routes)

| Route                    | Purpose                                      | User Story |
|--------------------------|----------------------------------------------|------------|
| `/`                      | Redirect to connect or dashboard             | —          |
| `/connect`               | Enter API key, connect to Stripe             | US1        |
| `/scan`                  | Start scan, show progress                    | US1        |
| `/results/{scanId}`      | Browse findings, filter underused            | US2        |
| `/results/{scanId}/finding/{type}/{key}` | Finding detail, sample IDs     | US2        |
| `/delete/confirm`        | Deletion confirmation (token in query/state) | US3        |
| `/delete/result/{jobId}` | Deletion outcome summary                     | US3        |

**Components** (HTML + Tailwind, Lucide icons):
- `FindingTable` — sortable/filterable findings grid
- `UsageChart` — Chart.js bar chart of usage % per finding
- `ProgressPanel` — scan/deletion progress
- `ConfirmDeleteDialog` — destructive action confirmation
- `ObjectIdList` — paginated object id display

---

## Error Response Contract

All user-facing errors use:

```text
UserError {
  Code: string       // e.g. "NOT_CONNECTED", "SCAN_FAILED", "DELETE_PARTIAL"
  Message: string   // Human-readable, no secrets
  Details?: string[] // Optional bullet details (failed object ids, etc.)
}
```

Never include API keys, raw Stripe exception bodies, or stack traces in `Message`.

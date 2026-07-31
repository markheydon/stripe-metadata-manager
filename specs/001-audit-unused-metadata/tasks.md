# Tasks: Account-Wide Metadata Usage Audit

**Input**: Design documents from `/specs/001-audit-unused-metadata/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Unit tests included per constitution IV and plan testing strategy (xUnit v3, NSubstitute). E2E Playwright in Polish phase.

**Organization**: Tasks grouped by user story for independent implementation and testing.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label (US1, US2, US3)

## Path Conventions

Clean architecture layout from plan.md: `src/StripeMetadataManager.{Domain|Application|Infrastructure|Web}/`, `tests/`, `tools/tailwind/`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Solution scaffolding, dependencies, and Tailwind/Chart.js assets

- [x] T001 Create `StripeMetadataManager.sln` at repository root with folder structure `src/` and `tests/`
- [x] T002 Create `src/StripeMetadataManager.Domain/StripeMetadataManager.Domain.csproj` targeting .NET 10 with no external dependencies
- [x] T003 [P] Create `src/StripeMetadataManager.Application/StripeMetadataManager.Application.csproj` targeting .NET 10 referencing Domain
- [x] T004 [P] Create `src/StripeMetadataManager.Infrastructure/StripeMetadataManager.Infrastructure.csproj` targeting .NET 10 referencing Application
- [x] T005 [P] Create `src/StripeMetadataManager.Web/StripeMetadataManager.Web.csproj` as Blazor Server app targeting .NET 10 referencing Application and Infrastructure
- [x] T006 [P] Create `tests/StripeMetadataManager.Domain.Tests/StripeMetadataManager.Domain.Tests.csproj` with xUnit v3 and NSubstitute
- [x] T007 [P] Create `tests/StripeMetadataManager.Application.Tests/StripeMetadataManager.Application.Tests.csproj` with xUnit v3 and NSubstitute referencing Application
- [x] T008 [P] Create `tests/StripeMetadataManager.E2E/StripeMetadataManager.E2E.csproj` with Playwright test SDK referencing Web
- [x] T009 Add Stripe.net 52.x package to `src/StripeMetadataManager.Infrastructure/StripeMetadataManager.Infrastructure.csproj`
- [x] T010 Create `tools/tailwind/` directory and add `tools/tailwind/README.md` documenting placement of Tailwind v4 standalone binary
- [x] T011 Create `src/StripeMetadataManager.Web/Styles/app.css` with `@import "tailwindcss"`, `@source "../**/*.razor"`, and `@source "../**/*.razor.css"`
- [x] T012 Add `src/StripeMetadataManager.Web/wwwroot/js/chart.min.js` (Chart.js) and reference path in layout
- [x] T013 Create `build-css.ps1` at repo root running `tools/tailwind/tailwindcss.exe -i src/StripeMetadataManager.Web/Styles/app.css -o src/StripeMetadataManager.Web/wwwroot/css/app.css`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Domain model, Stripe adapter, session stores, connection service, DI — blocks all user stories

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [x] T014 [P] Create `StripeObjectType` enum in `src/StripeMetadataManager.Domain/Enums/StripeObjectType.cs`
- [x] T015 [P] Create `ScanStatus` enum in `src/StripeMetadataManager.Domain/Enums/ScanStatus.cs`
- [x] T016 [P] Create `DeletionJobStatus` enum in `src/StripeMetadataManager.Domain/Enums/DeletionJobStatus.cs`
- [x] T017 [P] Create `StripeObjectSnapshot` entity in `src/StripeMetadataManager.Domain/Entities/StripeObjectSnapshot.cs`
- [x] T018 [P] Create `MetadataKeyFinding` entity in `src/StripeMetadataManager.Domain/Entities/MetadataKeyFinding.cs`
- [x] T019 [P] Create `MetadataScanResult` and `ScanError` entities in `src/StripeMetadataManager.Domain/Entities/MetadataScanResult.cs`
- [x] T020 [P] Create `DeletionJob` and `ObjectDeletionOutcome` entities in `src/StripeMetadataManager.Domain/Entities/DeletionJob.cs`
- [x] T021 [P] Create `StripeAccountContext` entity in `src/StripeMetadataManager.Domain/Entities/StripeAccountContext.cs`
- [x] T022 Create `IMetadataUsageAnalyzer` interface in `src/StripeMetadataManager.Domain/Interfaces/IMetadataUsageAnalyzer.cs`
- [x] T023 Implement `MetadataUsageAnalyzer` in `src/StripeMetadataManager.Application/Services/MetadataUsageAnalyzer.cs` (10% threshold, key-presence logic per data-model.md)
- [x] T024 [P] Create `OperationResult.cs` and `UserError.cs` in `src/StripeMetadataManager.Application/Common/`
- [x] T025 [P] Create scan/deletion DTOs in `src/StripeMetadataManager.Application/Dtos/` (`ScanProgressDto`, `MetadataScanResultDto`, `MetadataKeyFindingDto`, etc. per contracts)
- [x] T026 [P] Create `IStripeMetadataRepository` in `src/StripeMetadataManager.Application/Interfaces/IStripeMetadataRepository.cs`
- [x] T027 [P] Create `IScanStateStore` and `ISessionCredentialStore` in `src/StripeMetadataManager.Application/Stores/`
- [x] T028 Implement `InMemoryScanStateStore` in `src/StripeMetadataManager.Application/Stores/InMemoryScanStateStore.cs`
- [x] T029 Implement `ProtectedSessionCredentialStore` in `src/StripeMetadataManager.Infrastructure/Security/ProtectedSessionCredentialStore.cs`
- [x] T030 Create `StripeClientFactory` in `src/StripeMetadataManager.Infrastructure/Stripe/StripeClientFactory.cs`
- [x] T031 Create `StripeObjectTypeRegistry` mapping 8 object types to list/update services in `src/StripeMetadataManager.Infrastructure/Stripe/StripeObjectTypeRegistry.cs`
- [x] T032 Implement `ListObjectsAsync` with `ListAutoPagingAsync` for all 8 types in `src/StripeMetadataManager.Infrastructure/Stripe/StripeMetadataRepository.cs`
- [x] T033 Implement `UpdateMetadataRemoveKeyAsync` (empty-string key deletion) in `src/StripeMetadataManager.Infrastructure/Stripe/StripeMetadataRepository.cs`
- [x] T034 Implement `ValidateCredentialsAsync` in `src/StripeMetadataManager.Infrastructure/Stripe/StripeMetadataRepository.cs`
- [x] T035 Create `IStripeConnectionService` in `src/StripeMetadataManager.Application/Interfaces/IStripeConnectionService.cs`
- [x] T036 Implement `StripeConnectionService` in `src/StripeMetadataManager.Application/Services/StripeConnectionService.cs`
- [x] T037 Register all services and stores in `src/StripeMetadataManager.Web/Program.cs` (scoped lifetime for session state)
- [x] T038 Configure Blazor Server pipeline, routing, and `MainLayout.razor` in `src/StripeMetadataManager.Web/`
- [x] T039 [P] Add unit tests for `MetadataUsageAnalyzer` in `tests/StripeMetadataManager.Application.Tests/MetadataUsageAnalyzerTests.cs` (threshold, empty value counts as present, per-type independence)
- [x] T040 [P] Add unit tests for percentage edge cases (0 objects, 100%, borderline 10%) in `tests/StripeMetadataManager.Application.Tests/MetadataUsageAnalyzerTests.cs`

**Checkpoint**: Foundation ready — user story implementation can begin

---

## Phase 3: User Story 1 - Scan Account for Underused Metadata Keys (Priority: P1) 🎯 MVP

**Goal**: Connect to Stripe, run account-wide scan across 8 object types, flag keys below 10% usage, show progress and summary results

**Independent Test**: Run scan against test account (or mocked repository); verify keys below 10% flagged, above 10% not flagged; progress visible during scan (spec US1 acceptance scenarios 1–4)

### Implementation for User Story 1

- [x] T041 [P] [US1] Create `IMetadataScanService` in `src/StripeMetadataManager.Application/Interfaces/IMetadataScanService.cs` per contracts/application-services.md
- [x] T042 [US1] Implement background scan orchestration in `src/StripeMetadataManager.Application/Services/MetadataScanService.cs` (enumerate types, aggregate keys, call analyzer, store result)
- [x] T043 [US1] Implement `GetScanProgress` and `GetScanResult` in `src/StripeMetadataManager.Application/Services/MetadataScanService.cs`
- [x] T044 [US1] Add scan error handling with per-type `ScanError` collection and sanitized messages in `MetadataScanService.cs` (FR-013)
- [x] T045 [P] [US1] Create `LucideIcon.razor` in `src/StripeMetadataManager.Web/Components/LucideIcon.razor` for inline SVG icons
- [x] T046 [P] [US1] Create `ProgressPanel.razor` in `src/StripeMetadataManager.Web/Components/ProgressPanel.razor` (status, object type, counts)
- [x] T047 [US1] Create `Connect.razor` page at `src/StripeMetadataManager.Web/Pages/Connect.razor` with password input and RAK security notice (FR-012)
- [x] T048 [US1] Create `Scan.razor` page at `src/StripeMetadataManager.Web/Pages/Scan.razor` with Start Scan button and progress polling via `PeriodicTimer`
- [x] T049 [US1] Add post-scan summary table on `Scan.razor` showing flagged findings (object type, key, usage %) for MVP result visibility
- [x] T050 [US1] Create `Index.razor` at `src/StripeMetadataManager.Web/Pages/Index.razor` redirecting to `/connect` or `/scan` based on connection state
- [x] T051 [US1] Wire navigation and Tailwind-styled layout in `src/StripeMetadataManager.Web/Components/Layout/MainLayout.razor` and `NavMenu.razor`
- [x] T052 [US1] Add unit tests for `MetadataScanService` with mocked `IStripeMetadataRepository` in `tests/StripeMetadataManager.Application.Tests/MetadataScanServiceTests.cs`

**Checkpoint**: User Story 1 independently testable — connect, scan, see flagged keys with progress feedback

---

## Phase 4: User Story 2 - Review Findings Before Acting (Priority: P2)

**Goal**: Browse scan results with filters, charts, and finding detail with sample object IDs

**Independent Test**: Present completed scan results; filter to underused only; open finding detail; verify counts, percentages, and object ID samples (spec US2 acceptance scenarios 1–3)

### Implementation for User Story 2

- [x] T053 [P] [US2] Create `FindingTable.razor` in `src/StripeMetadataManager.Web/Components/FindingTable.razor` with sortable columns (type, key, counts, %, flagged)
- [x] T054 [P] [US2] Create `UsageChart.razor` in `src/StripeMetadataManager.Web/Components/UsageChart.razor` using Chart.js bar chart for usage percentages
- [x] T055 [P] [US2] Create `ObjectIdList.razor` in `src/StripeMetadataManager.Web/Components/ObjectIdList.razor` with pagination (max 100 sample display)
- [x] T056 [US2] Implement `GetFindingDetail` in `src/StripeMetadataManager.Application/Services/MetadataScanService.cs` returning full affected object IDs
- [x] T057 [US2] Create `Results.razor` at `src/StripeMetadataManager.Web/Pages/Results.razor` route `/results/{scanId}` with underused filter and object-type filter (FR-006)
- [x] T058 [US2] Create `FindingDetail.razor` at `src/StripeMetadataManager.Web/Pages/FindingDetail.razor` route `/results/{scanId}/finding/{type}/{key}` with stats cards and `ObjectIdList` (FR-007)
- [x] T059 [US2] Update `Scan.razor` to link to `/results/{scanId}` on scan completion instead of inline-only summary
- [x] T060 [US2] Add concurrent-change notice banner on `Results.razor` per spec edge case (point-in-time snapshot)

**Checkpoint**: User Stories 1 and 2 independently functional — full review workflow without delete

---

## Phase 5: User Story 3 - Delete Underused Metadata Keys (Priority: P3)

**Goal**: Confirm and bulk-delete underused metadata keys with success/failure reporting

**Independent Test**: Select flagged key, confirm deletion shows correct counts, cancel leaves data unchanged, confirm removes key from affected objects only; partial failures reported (spec US3 acceptance scenarios 1–4)

### Implementation for User Story 3

- [x] T061 [P] [US3] Create deletion DTOs (`DeletionPreviewDto`, `DeletionProgressDto`, `DeletionResultDto`) in `src/StripeMetadataManager.Application/Dtos/` if not created in Phase 2
- [x] T062 [US3] Create `IMetadataDeletionService` in `src/StripeMetadataManager.Application/Interfaces/IMetadataDeletionService.cs` per contracts
- [x] T063 [US3] Implement `PrepareDeletion` with confirmation token (15 min TTL) in `src/StripeMetadataManager.Application/Services/MetadataDeletionService.cs`
- [x] T064 [US3] Implement background `ConfirmDeletionAsync` with per-object outcomes in `src/StripeMetadataManager.Application/Services/MetadataDeletionService.cs` (FR-010, FR-011)
- [x] T065 [US3] Add transient error retry (3 attempts, exponential backoff) in `MetadataDeletionService.cs` per research R7
- [x] T066 [US3] Implement `GetDeletionProgress` and `GetDeletionResult` in `MetadataDeletionService.cs`
- [x] T067 [P] [US3] Create `ConfirmDeleteDialog.razor` in `src/StripeMetadataManager.Web/Components/ConfirmDeleteDialog.razor` showing type, key, affected count (FR-009)
- [x] T068 [US3] Create `DeleteConfirm.razor` at `src/StripeMetadataManager.Web/Pages/DeleteConfirm.razor` route `/delete/confirm`
- [x] T069 [US3] Create `DeleteResult.razor` at `src/StripeMetadataManager.Web/Pages/DeleteResult.razor` route `/delete/result/{jobId}` with success/failure table
- [x] T070 [US3] Add delete CTA on `FindingDetail.razor` linking to confirmation flow for flagged findings only (FR-008)
- [x] T071 [US3] Add unit tests for `MetadataDeletionService` with mocked repository in `tests/StripeMetadataManager.Application.Tests/MetadataDeletionServiceTests.cs` (cancel, success, partial failure)

**Checkpoint**: All three user stories independently functional end-to-end

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Security hardening, E2E validation, documentation, build verification

- [x] T072 [P] Create `UserErrorAlert.razor` in `src/StripeMetadataManager.Web/Components/UserErrorAlert.razor` for consistent error display (no secrets in messages)
- [x] T073 Add logging filter in `src/StripeMetadataManager.Infrastructure/` to prevent API key leakage in logs (FR-012, SC-006)
- [x] T074 Run `build-css.ps1` and verify `src/StripeMetadataManager.Web/wwwroot/css/app.css` includes Tailwind utilities for all Razor pages
- [x] T075 Configure Playwright E2E test for connect → scan → filter → delete flow in `tests/StripeMetadataManager.E2E/MetadataAuditFlowTests.cs`
- [x] T076 Execute validation scenarios from `specs/001-audit-unused-metadata/quickstart.md` and document results
- [x] T077 Create `README.md` at repository root with build, Tailwind, run, and test instructions

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — start immediately
- **Foundational (Phase 2)**: Depends on Phase 1 — **BLOCKS all user stories**
- **User Story 1 (Phase 3)**: Depends on Phase 2
- **User Story 2 (Phase 4)**: Depends on Phase 2 and US1 scan results (`GetScanResult`, `scanId`)
- **User Story 3 (Phase 5)**: Depends on Phase 2 and US2 finding detail (`GetFindingDetail`, affected IDs)
- **Polish (Phase 6)**: Depends on US1–US3 for full E2E validation

### User Story Dependencies

| Story | Depends on | Independently testable via |
|-------|------------|----------------------------|
| US1 (P1) | Foundational only | Unit tests + Connect/Scan UI + scan summary |
| US2 (P2) | US1 scan data | Pre-seeded scan state or completed US1 scan |
| US3 (P3) | US2 finding detail | Pre-seeded finding with object IDs |

### Within Each User Story

- Application services before Blazor pages that consume them
- Shared components before pages that embed them
- Unit tests alongside or immediately after service implementation

### Parallel Opportunities

- **Phase 1**: T003–T008, T006–T008 in parallel after T001–T002
- **Phase 2**: T014–T021 (entities/enums), T024–T027 (DTOs/interfaces) in parallel; T039–T040 parallel
- **US1**: T045–T046 (components) parallel before T047–T048 (pages)
- **US2**: T053–T055 (components) all parallel
- **US3**: T061, T067 parallel; T062–T066 sequential service work
- **Polish**: T072, T074 parallel

---

## Parallel Example: User Story 1

```bash
# Components in parallel:
Task T045: "Create LucideIcon.razor in src/StripeMetadataManager.Web/Components/LucideIcon.razor"
Task T046: "Create ProgressPanel.razor in src/StripeMetadataManager.Web/Components/ProgressPanel.razor"

# After T042 completes:
Task T047: "Create Connect.razor page"
# T048 depends on T046 for ProgressPanel
```

---

## Parallel Example: User Story 2

```bash
# All three components in parallel:
Task T053: "FindingTable.razor"
Task T054: "UsageChart.razor"
Task T055: "ObjectIdList.razor"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (**critical blocker**)
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Connect with test key, run scan, verify flagged keys and progress UI
5. Demo MVP — account-wide metadata discovery without delete

### Incremental Delivery

1. Setup + Foundational → foundation ready
2. Add US1 → scan + flag (MVP)
3. Add US2 → review, filter, charts, detail
4. Add US3 → confirmed bulk delete with failure reporting
5. Polish → E2E, security audit, README

### Parallel Team Strategy

1. Team completes Setup + Foundational together
2. After Foundational:
   - Developer A: US1 (scan flow)
   - Developer B: US2 components (can mock scan data in UI)
   - Developer C: US3 service layer (can mock repository)
3. Integrate after US1 provides real scan data

---

## Notes

- All UI uses HTML + Tailwind only — no component libraries (MudBlazor, Fluent UI, etc.)
- Tailwind build must use binary in `tools/tailwind/` — no npm/Node pipeline
- Business logic stays in Application/Domain — Razor pages call services only
- Unit tests: xUnit v3, NSubstitute, built-in Assert only
- E2E: Playwright full workflows only in Phase 6
- `[P]` tasks = different files, safe to parallelize
- Commit after each task or logical group

---

## Task Summary

| Phase | Task IDs | Count |
|-------|----------|-------|
| Setup | T001–T013 | 13 |
| Foundational | T014–T040 | 27 |
| US1 (P1) | T041–T052 | 12 |
| US2 (P2) | T053–T060 | 8 |
| US3 (P3) | T061–T071 | 11 |
| Polish | T072–T077 | 6 |
| **Total** | T001–T077 | **77** |

**MVP scope**: Phases 1–3 (T001–T052) — connect, scan, flag underused metadata with progress and summary

**Format validation**: All 77 tasks use `- [x] [TaskID] [P?] [Story?] Description with file path` format

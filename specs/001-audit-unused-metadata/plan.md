# Implementation Plan: Account-Wide Metadata Usage Audit

**Branch**: `001-audit-unused-metadata` | **Date**: 2026-07-31 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-audit-unused-metadata/spec.md`

## Summary

Build a Blazor Server application that connects to a Stripe account, scans all metadata-supporting object types via full list enumeration, flags metadata keys used on fewer than 10% of objects per type, and allows confirmed bulk deletion of underused keys. Clean architecture separates domain analysis logic from Stripe infrastructure and Tailwind-based UI. Session-scoped state tracks scan progress and results without persisting API credentials.

## Technical Context

**Language/Version**: C# / .NET 10

**Primary Dependencies**:
- Blazor Server (ASP.NET Core)
- Stripe.net 52.x (`StripeClient`, `ListAutoPagingAsync`)
- Tailwind CSS v4 standalone CLI (`tools/tailwind/`)
- Lucide Icons (inline SVG / icon component)
- Chart.js (usage percentage charts in review UI)

**Storage**: None (v1); session-scoped in-memory stores for scan results, progress, and credentials

**Testing**: xUnit v3, NSubstitute, built-in Assert; Playwright for E2E full workflows

**Target Platform**: Windows/Linux/macOS server or local dev; Blazor Server hosted web app

**Project Type**: Web application (Blazor Server, clean architecture)

**Performance Goals**: Complete review flow in under 5 minutes for accounts with ≤10,000 objects per type (SC-003); scan progress visible throughout long operations

**Constraints**:
- No MudBlazor, Fluent UI, Radzen, Syncfusion, or other component libraries
- UI = HTML + Tailwind classes only
- Tailwind build: `tailwindcss -i Styles/app.css -o wwwroot/css/app.css` via binary in `tools/tailwind/`
- All `.razor` and `.razor.css` included via `@source` in `app.css`
- No Node, npm, or PostCSS
- Domain must not depend on Infrastructure
- UI must not contain business logic
- Aspire AppHost not tested

**Scale/Scope**: Single Stripe account per session; 8 object types in v1; one feature (audit + delete underused keys)

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Pre-Design | Post-Design | Notes |
|-----------|------------|-------------|-------|
| I. Security by Design | ✅ Pass | ✅ Pass | RAK in session only; sanitized errors; no key logging (research R4, contracts) |
| II. Separation of Concerns | ✅ Pass | ✅ Pass | 4-layer clean architecture; analyzer pure in domain/application |
| III. Explicit Error Handling | ✅ Pass | ✅ Pass | `OperationResult`, partial deletion outcomes, retry policy (R7) |
| IV. Testability | ✅ Pass | ✅ Pass | `IMetadataUsageAnalyzer` + mocked `IStripeMetadataRepository`; Playwright E2E |
| V. Traceability | ✅ Pass | ✅ Pass | FR→contract→quickstart scenarios mapped |
| VI. Documented Behavior | ✅ Pass | ✅ Pass | Contracts document inputs, outputs, failures |

**Gate status**: PASS — no violations requiring Complexity Tracking entries.

## Project Structure

### Documentation (this feature)

```text
specs/001-audit-unused-metadata/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/           # Phase 1
│   └── application-services.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/
  StripeMetadataManager.Domain/
    Entities/
      MetadataKeyFinding.cs
      MetadataScanResult.cs
      StripeObjectSnapshot.cs
      DeletionJob.cs
    Enums/
      StripeObjectType.cs
      ScanStatus.cs
      DeletionJobStatus.cs
    Interfaces/
      IMetadataUsageAnalyzer.cs

  StripeMetadataManager.Application/
    Services/
      StripeConnectionService.cs
      MetadataScanService.cs
      MetadataDeletionService.cs
    Interfaces/
      IStripeConnectionService.cs
      IMetadataScanService.cs
      IMetadataDeletionService.cs
      IStripeMetadataRepository.cs
    Dtos/
    Stores/
      IScanStateStore.cs
      ISessionCredentialStore.cs

  StripeMetadataManager.Infrastructure/
    Stripe/
      StripeMetadataRepository.cs
      StripeObjectTypeRegistry.cs
      StripeClientFactory.cs
    Security/
      ProtectedSessionCredentialStore.cs

  StripeMetadataManager.Web/
    Components/
      FindingTable.razor
      UsageChart.razor
      ProgressPanel.razor
      ConfirmDeleteDialog.razor
      ObjectIdList.razor
      LucideIcon.razor
    Pages/
      Connect.razor
      Scan.razor
      Results.razor
      FindingDetail.razor
      DeleteConfirm.razor
      DeleteResult.razor
    Styles/
      app.css                 # Tailwind @source directives
    wwwroot/
      css/app.css             # Tailwind output
      js/chart.min.js           # Chart.js
    Program.cs

tools/
  tailwind/
    tailwindcss.exe           # v4 standalone binary

tests/
  StripeMetadataManager.Domain.Tests/
  StripeMetadataManager.Application.Tests/
  StripeMetadataManager.E2E/
```

**Structure Decision**: Four-project clean architecture under `src/` with dedicated test projects. Blazor Server `Web` project is the host and sole UI entry point. Stripe integration isolated in `Infrastructure`. Tailwind binary and build output paths follow project-specific constraints.

## Phase 0: Research Summary

All technical unknowns resolved — see [research.md](./research.md).

Key decisions:
1. `ListAutoPagingAsync` for accurate full-account enumeration (not Search API)
2. Delete via empty-string metadata key update using IDs from scan
3. Session-scoped credential and scan state
4. Background tasks with progress stores for long operations
5. Stripe.net 52.x with restricted API keys

## Phase 1: Design Summary

### Data Model

See [data-model.md](./data-model.md) for entities, enums, validation rules, and state transitions.

### Contracts

See [contracts/application-services.md](./contracts/application-services.md) for:
- `IStripeConnectionService`, `IMetadataScanService`, `IMetadataDeletionService`
- `IStripeMetadataRepository`, `IMetadataUsageAnalyzer`
- Blazor route map and UI component contracts
- `UserError` response shape

### UI Design Notes

| Page | Key elements |
|------|----------------|
| Connect | Key input (password field), connect button, security notice recommending RAK |
| Scan | Start button, `ProgressPanel`, link to results when complete |
| Results | `FindingTable` with object-type filter and underused toggle; `UsageChart` summary |
| Finding Detail | Stats cards, `ObjectIdList` sample, delete CTA |
| Delete Confirm | `ConfirmDeleteDialog` with counts; explicit confirm/cancel |
| Delete Result | Success/failure summary table |

Tailwind `app.css` must include:

```css
@import "tailwindcss";
@source "../**/*.razor";
@source "../**/*.razor.css";
```

### Implementation Phases (for tasks.md)

**Phase A — Foundation**
- Solution scaffolding, project references, DI setup
- Tailwind binary + CSS pipeline
- Domain entities and `MetadataUsageAnalyzer`

**Phase B — Stripe Infrastructure**
- `StripeMetadataRepository` with type registry
- Credential store and connection validation
- Unit tests with mocked repository

**Phase C — Scan Flow (US1)**
- `MetadataScanService` background scan
- Progress store and scan pages
- Analyzer integration tests

**Phase D — Review Flow (US2)**
- Results and finding detail pages
- Filter, sort, Chart.js usage chart
- Sample vs full ID list

**Phase E — Delete Flow (US3)**
- Deletion preview/confirm/execute
- Partial failure reporting
- E2E Playwright tests

## Complexity Tracking

> No constitution violations — table intentionally empty.

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|

## Post-Design Constitution Re-Check

All six principles remain satisfied. Security boundaries documented in contracts. Business logic (`MetadataUsageAnalyzer`, scan/deletion orchestration) excluded from Razor components — pages bind to Application services only.

## Generated Artifacts

| Artifact | Path |
|----------|------|
| Research | `specs/001-audit-unused-metadata/research.md` |
| Data model | `specs/001-audit-unused-metadata/data-model.md` |
| Contracts | `specs/001-audit-unused-metadata/contracts/application-services.md` |
| Quickstart | `specs/001-audit-unused-metadata/quickstart.md` |
| Plan | `specs/001-audit-unused-metadata/plan.md` |

**Next command**: `/speckit-tasks`

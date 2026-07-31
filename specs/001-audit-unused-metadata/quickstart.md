# Quickstart: Account-Wide Metadata Usage Audit

**Feature**: `001-audit-unused-metadata` | **Date**: 2026-07-31

Validation guide for proving the feature works end-to-end. Implementation details belong in `tasks.md`.

**User-facing testing guide**: [docs/testing.md](../../docs/testing.md) (manual scenarios, E2E setup, unit test commands).

## Prerequisites

- .NET 10 SDK
- Stripe test mode restricted API key (`rk_test_...`) with read/write on: Customers, Subscriptions, Products, Prices, Invoices, Payment Intents, Charges, Refunds
- Tailwind v4 standalone CLI binary in `tools/tailwind/` (see [plan.md](../plan.md) build rules)

Optional for E2E:
- Playwright CLI
- Stripe CLI for seeding test data

## Repository Layout (after implementation)

```text
src/
  StripeMetadataManager.Domain/
  StripeMetadataManager.Application/
  StripeMetadataManager.Infrastructure/
  StripeMetadataManager.Web/          # Blazor Server host
tests/
  StripeMetadataManager.Domain.Tests/
  StripeMetadataManager.Application.Tests/
  StripeMetadataManager.E2E/          # Playwright
tools/
  tailwind/                           # tailwindcss binary
```

## Build and Run

```powershell
# Build Tailwind CSS (required before first run and after UI changes)
.\tools\tailwind\tailwindcss.exe -i src\StripeMetadataManager.Web\Styles\app.css -o src\StripeMetadataManager.Web\wwwroot\css\app.css

# Run the web app
dotnet run --project src\StripeMetadataManager.Web
```

Open `https://localhost:5xxx` (port from launch settings).

## Seed Stripe Test Data (optional)

Create test customers with uneven metadata distribution to validate the 10% threshold:

```powershell
# Example: create 10 customers, only 1 with legacy_id metadata (10% → borderline)
# Use Stripe Dashboard or Stripe CLI in test mode
stripe customers create -d "metadata[legacy_id]=old123"
# Create 9 more customers without legacy_id
```

Target distribution for clear validation:
- `legacy_id` on customers: 5% of population → **flagged**
- `category` on products: 80% → **not flagged**

## Validation Scenarios

### Scenario 1: Connect to Stripe (FR-001, FR-012)

1. Navigate to `/connect`
2. Enter test restricted key
3. **Expected**: Redirect to scan page; account id shown; no key visible in URL or page source after submit
4. **Fail if**: Key appears in error messages or browser history

### Scenario 2: Run Account Scan (US1, FR-002–FR-005, FR-014)

1. From `/scan`, click **Start Scan**
2. **Expected**: Progress panel shows current object type and counts
3. Wait for completion
4. **Expected**: Redirect or link to `/results/{scanId}`
5. **Verify**: Findings grouped by object type and key with counts and percentages
6. **Verify**: `legacy_id` on customers flagged when usage < 10%

**Unit test shortcut** (no Stripe):

```powershell
dotnet test tests\StripeMetadataManager.Application.Tests --filter "MetadataUsageAnalyzer"
```

### Scenario 3: Filter and Review Findings (US2, FR-006–FR-007)

1. Open `/results/{scanId}`
2. Toggle **Underused only** filter
3. **Expected**: Only findings with `IsUnderused == true`
4. Open finding detail for a flagged subscription key
5. **Expected**: Total count, with-key count, percentage, sample object IDs

### Scenario 4: Delete Underused Metadata (US3, FR-008–FR-011)

1. From finding detail, click **Delete metadata key**
2. **Expected**: Confirmation shows object type, key name, exact affected count
3. Cancel → **Expected**: No Stripe changes
4. Confirm → **Expected**: Progress then result page with success count
5. In Stripe Dashboard, verify key removed from affected objects only

### Scenario 5: Partial Failure Reporting (FR-011, SC-005)

1. Use a key with restricted write permission on one object type (or revoke write mid-delete in test)
2. Run deletion
3. **Expected**: Result shows success and failure counts; failures list object IDs

### Scenario 6: Error Visibility (FR-013)

1. Disconnect network or use invalid key
2. Start scan
3. **Expected**: User-visible error message; no silent hang

## Automated Test Commands

```powershell
# All unit tests
dotnet test

# Application layer only
dotnet test tests\StripeMetadataManager.Application.Tests

# E2E (requires running app + test key in env)
$env:STRIPE_TEST_KEY = "rk_test_..."
dotnet test tests\StripeMetadataManager.E2E
```

## Success Criteria Mapping

| Criterion | Validation Scenario |
|-----------|---------------------|
| SC-001    | Scenario 2          |
| SC-002    | Scenario 2 + unit tests |
| SC-003    | Scenario 2 + 3 (timed manual) |
| SC-004    | Scenario 4          |
| SC-005    | Scenario 5          |
| SC-006    | Scenario 1          |

## References

- [spec.md](../spec.md) — requirements and user stories
- [data-model.md](../data-model.md) — entity definitions
- [contracts/application-services.md](../contracts/application-services.md) — service interfaces and routes

## Validation Results (2026-07-31)

Automated validation executed during implementation:

| Check | Result |
|-------|--------|
| `dotnet build` | Pass |
| `dotnet test` (Application.Tests) | 11 passed |
| `build-css.ps1` | Pass — Tailwind utilities generated |
| E2E Playwright flow | Skipped in CI — placeholder test; manual validation per scenarios below |

Manual quickstart scenarios (Connect, Scan, Review, Delete) require a Stripe test key and running app — follow scenarios 1–6 above after `dotnet run --project src/StripeMetadataManager.Web`.


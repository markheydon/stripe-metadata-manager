# Testing

## Unit tests

```powershell
# All tests
dotnet test

# Application layer (analyzer, scan, deletion services)
dotnet test tests/StripeMetadataManager.Application.Tests

# Analyzer only
dotnet test tests/StripeMetadataManager.Application.Tests --filter MetadataUsageAnalyzer
```

Unit tests use xUnit v3 and NSubstitute. No live Stripe API or browser required.

## Testing standards

- **Unit tests**: xUnit v3, NSubstitute for mocks, built-in `Assert` methods only.
- **Banned test libraries**: FluentAssertions, AwesomeAssertions, Shouldly, Moq, NUnit, MSTest.
- **AppHost**: .NET Aspire AppHost modelling and orchestration are not tested.
- **E2E**: Playwright for key user journeys only — not as a replacement for unit tests.

## E2E tests (Playwright)

The E2E suite exercises connect, scan, results review, finding detail, and the **delete confirmation preview** against a **running app** and Stripe **test-mode restricted key**.

**What E2E does not do:** confirm deletion or call Stripe write APIs. The automated delete test stops on the confirmation dialog and never clicks **Delete key** — no metadata is removed. Actual deletion is covered by unit tests (mocked repository) and manual validation.

**CI:** E2E tests skip automatically when `STRIPE_TEST_KEY` or `BASE_URL` are unset. GitHub Actions currently runs unit tests only; no Stripe credentials are configured in CI.

### Prerequisites

1. **Playwright browsers** (first time only):

   ```powershell
   dotnet build tests/StripeMetadataManager.E2E
   pwsh tests/StripeMetadataManager.E2E/bin/Debug/net10.0/playwright.ps1 install
   ```

2. **Stripe restricted key** with at least Customer read access (more object types = broader coverage).

3. **Running web app** — Aspire or `dotnet run --project src/StripeMetadataManager.Web`.

### Run E2E locally

Create a `.env` file in the repo root (copy from `.env.example`) **or** set variables in your shell:

```powershell
# Option A — .env file at repo root (gitignored)
# STRIPE_TEST_KEY=rk_...
# BASE_URL=https://localhost:7078

# Option B — shell variables
$env:STRIPE_TEST_KEY = "rk_..."   # never commit; use your restricted key
$env:BASE_URL = "https://localhost:7078"   # match aspire describe / launchSettings
dotnet test tests/StripeMetadataManager.E2E
```

Tests **skip automatically** when `STRIPE_TEST_KEY` or `BASE_URL` are unset.

### Coverage

| Test | Flow |
|------|------|
| `ConnectFlowTests.Connect_journey_redirects_validates_key_and_reaches_scan` | Home redirect → invalid key error → valid connect → scan page ready |
| `MetadataAuditFlowTests.Audit_journey_reviews_results_and_finding_detail` | Results page, chart/table, underused filter, finding detail |
| `MetadataAuditFlowTests.Delete_flow_reaches_confirmation_for_underused_finding` | Finding detail → delete preview → confirm dialog (stops before confirm; no Stripe writes) |

**Not automated in E2E:** clicking **Delete key** on the confirmation dialog, bulk metadata removal, and deletion result/progress pages. Run those manually against test data only.

CI runs unit tests only; E2E is opt-in locally until a headless pipeline with test credentials is added.

## Manual validation

Use these scenarios to verify the app against a Stripe test account (no automation required).

### Connect (security)

1. Open `/connect`, enter a test restricted key.
2. **Expected**: Redirect to scan; account connected; key not visible in URL or page source after submit.

### Scan

1. From `/scan`, click **Start Scan**.
2. **Expected**: Progress updates; completion links to `/results/{scanId}`.
3. Keys below 10% usage per object type are flagged as underused.

### Review findings

1. Open `/results/{scanId}`; toggle **Underused only** and object-type filter.
2. Open a finding detail; verify counts, percentage, and sample object IDs.

### Delete underused keys

1. From finding detail (flagged key only), start delete flow.
2. Confirm dialog shows type, key, and affected count.
3. **E2E stops here** — automated tests do not click **Delete key**.
4. Cancel → no Stripe changes. Confirm → result page with success/failure counts (manual only).

### Partial failures

If write permission is missing for some objects, deletion should report success and failure counts with per-object errors.

### Error visibility

Invalid key or network failure should show a user-visible error, not a silent hang.

## Stripe test data (optional)

Seed uneven metadata to exercise the 10% threshold:

```powershell
stripe customers create -d "metadata[legacy_id]=old123"
# Create additional customers without legacy_id so usage stays below 10%
```

Target: `legacy_id` on ~5% of customers → flagged; high-usage keys → not flagged.

## Spec Kit traceability

Detailed validation mapping to requirements lives in `specs/001-audit-unused-metadata/quickstart.md` for feature `001-audit-unused-metadata`.

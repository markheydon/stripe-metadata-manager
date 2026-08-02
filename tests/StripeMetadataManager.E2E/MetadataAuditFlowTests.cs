using Microsoft.Playwright;

namespace StripeMetadataManager.E2E;

[Collection("MetadataAudit")]
public sealed class MetadataAuditFlowTests
{
    private readonly MetadataAuditSessionFixture _session;

    public MetadataAuditFlowTests(MetadataAuditSessionFixture session)
    {
        _session = session;
    }

    [Fact]
    public async Task Audit_journey_reviews_results_and_finding_detail()
    {
        if (!E2ETestConfig.IsConfigured)
            return;

        Assert.True(_session.IsReady, "Session fixture failed to connect and scan. Check STRIPE_TEST_KEY, BASE_URL, and that the app is running.");
        Assert.NotEqual(Guid.Empty, _session.ScanId);

        await using var scope = await _session.OpenPageAsync();
        await scope.Page.GotoAsync($"{_session.BaseUrl}/results/{_session.ScanId}");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        await scope.Page.GetByRole(AriaRole.Heading, new() { Name = "Scan Results" }).WaitForAsync();
        Assert.Contains(_session.ScanId.ToString(), scope.Page.Url, StringComparison.OrdinalIgnoreCase);

        await scope.Page.GetByText("Usage by key").WaitForAsync();
        await PlaywrightTestHelpers.AssertUsageChartRenderedAsync(scope.Page);
        await scope.Page.Locator("table").WaitForAsync();

        var allRows = scope.Page.Locator("[data-testid='finding-row']");
        var allCount = await allRows.CountAsync();
        Assert.True(allCount > 0, "Expected at least one finding row to test filtering.");

        var initialBarCount = await PlaywrightTestHelpers.GetUsageChartBarCountAsync(scope.Page);
        Assert.True(initialBarCount > 0, "Expected the usage chart to render at least one bar.");
        Assert.True(initialBarCount <= Math.Min(allCount, 15), "Chart should show at most 15 bars.");

        await scope.Page.GetByTestId("underused-filter").CheckAsync();
        var filteredCount = await allRows.CountAsync();
        Assert.True(filteredCount <= allCount);

        if (filteredCount == 0)
        {
            Assert.True(await PlaywrightTestHelpers.IsUsageChartDestroyedAsync(scope.Page),
                "Chart should be cleared when filters produce no findings.");
        }
        else
        {
            var filteredBarCount = await PlaywrightTestHelpers.GetUsageChartBarCountAsync(scope.Page);
            Assert.Equal(Math.Min(filteredCount, 15), filteredBarCount);
        }

        if (!_session.HasFindings || string.IsNullOrEmpty(_session.FirstFindingKey))
            return;

        await scope.Page.GetByRole(AriaRole.Link, new() { Name = _session.FirstFindingKey }).ClickAsync();
        await scope.Page.WaitForURLAsync("**/finding/**");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        await scope.Page.GetByTestId("finding-detail").WaitForAsync();
        await scope.Page.GetByText("Affected object IDs").WaitForAsync();
        Assert.Contains(_session.FirstFindingKey, await scope.Page.ContentAsync());
    }

    [Fact]
    public async Task Delete_flow_reaches_confirmation_for_underused_finding()
    {
        if (!E2ETestConfig.IsConfigured)
            return;
        Assert.True(_session.IsReady);

        if (!_session.HasUnderusedFinding || string.IsNullOrEmpty(_session.FirstUnderusedFindingKey))
            return;

        await using var scope = await _session.OpenPageAsync();
        await scope.Page.GotoAsync(
            $"{_session.BaseUrl}/results/{_session.ScanId}/finding/Customer/{Uri.EscapeDataString(_session.FirstUnderusedFindingKey)}");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        await scope.Page.GetByRole(AriaRole.Button, new() { Name = "Delete metadata key" }).ClickAsync();
        await scope.Page.WaitForURLAsync("**/delete/confirm**");
        await scope.Page.GetByRole(AriaRole.Heading, new() { Name = "Confirm deletion" }).WaitForAsync();

        var dialog = scope.Page.Locator("[role='dialog'][aria-modal='true']");
        await dialog.WaitForAsync();
        Assert.Equal("confirm-delete-title", await dialog.GetAttributeAsync("aria-labelledby"));

        Assert.Contains(_session.FirstUnderusedFindingKey, await scope.Page.ContentAsync());
    }
}

public sealed class ConnectFlowTests
{
    [Fact]
    public async Task Connect_journey_redirects_validates_key_and_reaches_scan()
    {
        if (!E2ETestConfig.HasBaseUrl)
            return;

        await using var scope = await PlaywrightScope.CreateAsync();
        await scope.Page.GotoAsync($"{E2ETestConfig.BaseUrl}/");
        await scope.Page.WaitForURLAsync("**/connect");
        await scope.Page.GetByRole(AriaRole.Heading, new() { Name = "Connect to Stripe" }).WaitForAsync();

        await scope.Page.FillAsync("#apiKey", "rk_test_invalid_key_for_e2e");
        await scope.Page.GetByRole(AriaRole.Button, new() { Name = "Connect" }).ClickAsync();

        var errorAlert = scope.Page.Locator("div.bg-red-50");
        await errorAlert.WaitForAsync(new() { Timeout = 30_000 });
        Assert.Contains("/connect", scope.Page.Url);

        if (!E2ETestConfig.IsConfigured)
            return;

        await PlaywrightTestHelpers.ConnectAsync(scope.Page, E2ETestConfig.BaseUrl!, E2ETestConfig.StripeTestKey!);
        Assert.Contains("/scan", scope.Page.Url);
        await scope.Page.GetByTestId("start-scan").WaitForAsync();
        Assert.DoesNotContain("Not connected", await scope.Page.ContentAsync());
    }
}

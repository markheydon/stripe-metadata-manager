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
    public void Session_completes_scan_and_records_scan_id()
    {
        if (!E2ETestConfig.IsConfigured)
            return;

        Assert.True(_session.IsReady, "Session fixture failed to connect and scan. Check STRIPE_TEST_KEY, BASE_URL, and that the app is running.");
        Assert.NotEqual(Guid.Empty, _session.ScanId);
    }

    [Fact]
    public async Task Results_page_loads_for_completed_scan()
    {
        if (!E2ETestConfig.IsConfigured)
            return;
        Assert.True(_session.IsReady);

        await using var scope = await _session.OpenPageAsync();
        await scope.Page.GotoAsync($"{_session.BaseUrl}/results/{_session.ScanId}");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        await scope.Page.GetByRole(AriaRole.Heading, new() { Name = "Scan Results" }).WaitForAsync();
        Assert.Contains(_session.ScanId.ToString(), scope.Page.Url, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Results_page_shows_chart_and_findings_table()
    {
        if (!E2ETestConfig.IsConfigured)
            return;
        Assert.True(_session.IsReady);

        await using var scope = await _session.OpenPageAsync();
        await scope.Page.GotoAsync($"{_session.BaseUrl}/results/{_session.ScanId}");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        await scope.Page.GetByText("Usage by key").WaitForAsync();
        await scope.Page.Locator("table").WaitForAsync();
    }

    [Fact]
    public async Task Results_underused_filter_toggles_rows()
    {
        if (!E2ETestConfig.IsConfigured)
            return;
        Assert.True(_session.IsReady);

        await using var scope = await _session.OpenPageAsync();
        await scope.Page.GotoAsync($"{_session.BaseUrl}/results/{_session.ScanId}");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        var allRows = scope.Page.Locator("[data-testid='finding-row']");
        var allCount = await allRows.CountAsync();
        Assert.True(allCount > 0, "Expected at least one finding row to test filtering.");

        await scope.Page.GetByTestId("underused-filter").CheckAsync();
        var filteredCount = await allRows.CountAsync();
        Assert.True(filteredCount <= allCount);
    }

    [Fact]
    public async Task Finding_detail_page_shows_statistics()
    {
        if (!E2ETestConfig.IsConfigured)
            return;
        Assert.True(_session.IsReady);

        if (!_session.HasFindings || string.IsNullOrEmpty(_session.FirstFindingKey))
            return;

        await using var scope = await _session.OpenPageAsync();
        await scope.Page.GotoAsync($"{_session.BaseUrl}/results/{_session.ScanId}");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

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
        Assert.Contains(_session.FirstUnderusedFindingKey, await scope.Page.ContentAsync());
    }

    [Fact]
    public async Task Scan_page_is_usable_after_connect()
    {
        if (!E2ETestConfig.IsConfigured)
            return;
        Assert.True(_session.IsReady);

        await using var scope = await _session.OpenPageAsync();
        await PlaywrightTestHelpers.ConnectAsync(scope.Page, _session.BaseUrl, E2ETestConfig.StripeTestKey!);
        await scope.Page.GetByTestId("start-scan").WaitForAsync();
        Assert.DoesNotContain("Not connected", await scope.Page.ContentAsync());
    }
}

public sealed class ConnectFlowTests
{
    [Fact]
    public async Task Home_redirects_to_connect_when_not_connected()
    {
        if (!E2ETestConfig.HasBaseUrl)
            return;

        await using var scope = await PlaywrightScope.CreateAsync();
        await scope.Page.GotoAsync($"{E2ETestConfig.BaseUrl}/");
        await scope.Page.WaitForURLAsync("**/connect");
        await scope.Page.GetByRole(AriaRole.Heading, new() { Name = "Connect to Stripe" }).WaitForAsync();
    }

    [Fact]
    public async Task Connect_with_invalid_key_shows_error()
    {
        if (!E2ETestConfig.HasBaseUrl)
            return;

        await using var scope = await PlaywrightScope.CreateAsync();
        await scope.Page.GotoAsync($"{E2ETestConfig.BaseUrl}/connect");
        await scope.Page.FillAsync("#apiKey", "rk_test_invalid_key_for_e2e");
        await scope.Page.GetByRole(AriaRole.Button, new() { Name = "Connect" }).ClickAsync();

        var errorAlert = scope.Page.Locator("div.bg-red-50");
        await errorAlert.WaitForAsync(new() { Timeout = 30_000 });
        Assert.Contains("/connect", scope.Page.Url);
    }

    [Fact]
    public async Task Connect_with_valid_key_reaches_scan_page()
    {
        if (!E2ETestConfig.IsConfigured)
            return;

        await using var scope = await PlaywrightScope.CreateAsync();
        await PlaywrightTestHelpers.ConnectAsync(scope.Page, E2ETestConfig.BaseUrl!, E2ETestConfig.StripeTestKey!);
        Assert.Contains("/scan", scope.Page.Url);
    }
}

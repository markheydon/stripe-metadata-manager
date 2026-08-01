using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace StripeMetadataManager.E2E;

public sealed class MetadataAuditSessionFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public bool IsReady { get; private set; }
    public string BaseUrl { get; private set; } = "";
    public Guid ScanId { get; private set; }
    public bool HasFindings { get; private set; }
    public string? FirstFindingKey { get; private set; }
    public bool HasUnderusedFinding { get; private set; }
    public string? FirstUnderusedFindingKey { get; private set; }

    public async Task InitializeAsync()
    {
        if (!E2ETestConfig.IsConfigured)
            return;

        BaseUrl = E2ETestConfig.BaseUrl!;
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync();

        await using var scope = await PlaywrightScope.CreateAsync(_browser);
        await PlaywrightTestHelpers.ConnectAsync(scope.Page, BaseUrl, E2ETestConfig.StripeTestKey!);
        ScanId = await PlaywrightTestHelpers.RunScanAsync(scope.Page);

        await scope.Page.GotoAsync($"{BaseUrl}/results/{ScanId}");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);
        await scope.Page.GetByRole(AriaRole.Heading, new() { Name = "Scan Results" }).WaitForAsync();

        var rows = scope.Page.Locator("[data-testid='finding-row']");
        HasFindings = await rows.CountAsync() > 0;

        if (HasFindings)
        {
            var keyLink = rows.First.Locator("a").First;
            FirstFindingKey = (await keyLink.TextContentAsync())?.Trim();
        }

        await scope.Page.GetByTestId("underused-filter").CheckAsync();
        var underusedRows = scope.Page.Locator("[data-testid='finding-row']");
        HasUnderusedFinding = await underusedRows.CountAsync() > 0;
        if (HasUnderusedFinding)
        {
            var underusedKeyLink = underusedRows.First.Locator("a").First;
            FirstUnderusedFindingKey = (await underusedKeyLink.TextContentAsync())?.Trim();
        }

        IsReady = true;
    }

    public Task<PlaywrightScope> OpenPageAsync() =>
        _browser is null
            ? throw new InvalidOperationException("Browser is not initialized.")
            : PlaywrightScope.CreateAsync(_browser);

    public Task DisposeAsync()
    {
        if (_browser is not null)
            return _browser.CloseAsync();
        _playwright?.Dispose();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (_browser is not null)
            _browser.CloseAsync().GetAwaiter().GetResult();
        _playwright?.Dispose();
    }
}

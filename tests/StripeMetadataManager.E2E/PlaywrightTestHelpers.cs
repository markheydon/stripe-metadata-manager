using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace StripeMetadataManager.E2E;

public sealed class PlaywrightScope : IAsyncDisposable
{
    private readonly bool _ownsBrowser;
    private readonly IPlaywright? _playwright;

    private PlaywrightScope(IPlaywright? playwright, IBrowser browser, IBrowserContext context, IPage page, bool ownsBrowser)
    {
        _playwright = playwright;
        Browser = browser;
        Context = context;
        Page = page;
        _ownsBrowser = ownsBrowser;
    }

    public IBrowser Browser { get; }
    public IBrowserContext Context { get; }
    public IPage Page { get; }

    public static async Task<PlaywrightScope> CreateAsync()
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync();
        return await CreateAsync(playwright, browser, ownsBrowser: true);
    }

    public static Task<PlaywrightScope> CreateAsync(IBrowser browser) =>
        CreateAsync(playwright: null, browser, ownsBrowser: false);

    private static async Task<PlaywrightScope> CreateAsync(IPlaywright? playwright, IBrowser browser, bool ownsBrowser)
    {
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(60_000);
        return new PlaywrightScope(playwright, browser, context, page, ownsBrowser);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.CloseAsync();
        if (_ownsBrowser)
            await Browser.CloseAsync();
        _playwright?.Dispose();
    }
}

internal static class PlaywrightTestHelpers
{
    public static async Task ConnectAsync(IPage page, string baseUrl, string apiKey)
    {
        await page.GotoAsync($"{baseUrl}/connect");
        await page.WaitForSelectorAsync("#apiKey");
        await page.FillAsync("#apiKey", apiKey);
        await page.GetByRole(AriaRole.Button, new() { Name = "Connect" }).ClickAsync();
        await page.WaitForURLAsync("**/scan");
        await page.GetByRole(AriaRole.Heading, new() { Name = "Metadata Scan" }).WaitForAsync();
    }

    public static async Task<Guid> RunScanAsync(IPage page)
    {
        page.SetDefaultTimeout(600_000);
        await page.GetByTestId("start-scan").ClickAsync();
        await page.GetByTestId("view-results-link").WaitForAsync(new() { Timeout = 600_000 });

        var href = await page.GetByTestId("view-results-link").GetAttributeAsync("href")
            ?? throw new InvalidOperationException("View results link has no href.");

        var match = Regex.Match(href, @"/results/([0-9a-fA-F-]{36})");
        if (!match.Success)
            throw new InvalidOperationException($"Could not parse scan ID from href: {href}");

        return Guid.Parse(match.Groups[1].Value);
    }

    public static async Task WaitForBlazorInteractiveAsync(IPage page)
    {
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public static async Task AssertUsageChartRenderedAsync(IPage page)
    {
        var chart = page.GetByTestId("usage-chart");
        await chart.WaitForAsync();
        await chart.Locator("canvas").WaitForAsync();

        await page.WaitForFunctionAsync(@"() => {
            const canvas = document.querySelector('[data-testid=""usage-chart""] canvas');
            return canvas && typeof Chart !== 'undefined' && Chart.getChart(canvas) != null;
        }", new PageWaitForFunctionOptions { Timeout = 30_000 });
    }

    public static Task<int> GetUsageChartBarCountAsync(IPage page) =>
        page.EvaluateAsync<int>(@"() => {
            const canvas = document.querySelector('[data-testid=""usage-chart""] canvas');
            if (!canvas || typeof Chart === 'undefined') return -1;
            const chart = Chart.getChart(canvas);
            return chart ? chart.data.labels.length : 0;
        }");

    public static Task<bool> IsUsageChartDestroyedAsync(IPage page) =>
        page.EvaluateAsync<bool>(@"() => {
            const canvas = document.querySelector('[data-testid=""usage-chart""] canvas');
            if (!canvas || typeof Chart === 'undefined') return true;
            return Chart.getChart(canvas) == null;
        }");
}

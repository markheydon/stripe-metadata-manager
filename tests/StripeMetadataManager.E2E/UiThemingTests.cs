using Microsoft.Playwright;

namespace StripeMetadataManager.E2E;

public sealed class UiThemingTests
{
    [Fact]
    public async Task Connect_page_highlights_active_nav_link()
    {
        if (!E2ETestConfig.HasBaseUrl)
            return;

        await using var scope = await PlaywrightScope.CreateAsync();
        await scope.Page.GotoAsync($"{E2ETestConfig.BaseUrl}/connect");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        var connectNav = scope.Page.Locator("nav").GetByRole(AriaRole.Link, new() { Name = "Connect" });
        await connectNav.WaitForAsync();
        Assert.Equal("page", await connectNav.GetAttributeAsync("aria-current"));

        var scanNav = scope.Page.Locator("nav").GetByRole(AriaRole.Link, new() { Name = "Scan" });
        Assert.Null(await scanNav.GetAttributeAsync("aria-current"));
    }

    [Fact]
    public async Task Connect_page_renders_shared_button_styles()
    {
        if (!E2ETestConfig.HasBaseUrl)
            return;

        await using var scope = await PlaywrightScope.CreateAsync();
        await scope.Page.GotoAsync($"{E2ETestConfig.BaseUrl}/connect");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        var connectButton = scope.Page.GetByRole(AriaRole.Button, new() { Name = "Connect" });
        await connectButton.WaitForAsync();
        Assert.Contains("btn-primary", await connectButton.GetAttributeAsync("class") ?? "");
    }

    [Fact]
    public async Task Not_found_page_uses_themed_layout()
    {
        if (!E2ETestConfig.HasBaseUrl)
            return;

        await using var scope = await PlaywrightScope.CreateAsync();
        await scope.Page.GotoAsync($"{E2ETestConfig.BaseUrl}/not-found");
        await PlaywrightTestHelpers.WaitForBlazorInteractiveAsync(scope.Page);

        await scope.Page.GetByRole(AriaRole.Heading, new() { Name = "Not Found" }).WaitForAsync();
        var backLink = scope.Page.GetByRole(AriaRole.Link, new() { Name = "Back to scan" });
        Assert.Contains("link", await backLink.GetAttributeAsync("class") ?? "");
    }
}

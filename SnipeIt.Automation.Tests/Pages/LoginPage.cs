using Microsoft.Playwright;
using SnipeIt.Automation.Tests.Configuration;
using SnipeIt.Automation.Tests.Support;

namespace SnipeIt.Automation.Tests.Pages;

public sealed class LoginPage
{
    private readonly IPage _page;
    private readonly TestSettings _settings;

    public LoginPage(IPage page, TestSettings settings)
    {
        _page = page;
        _settings = settings;
    }

    public async Task LoginAsync()
    {
        await _page.GotoAsync($"{_settings.BaseUrl}/login", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await ThrowIfDemoMaintenancePageAsync();

        await _page.GetByPlaceholder("Username", new() { Exact = true }).FillAsync(_settings.Username);
        await _page.GetByPlaceholder("Password", new() { Exact = true }).FillAsync(_settings.Password);

        await _page.GetByRole(AriaRole.Button, new() { Name = "Login", Exact = true }).ClickAsync();

        await Assertions.Expect(_page.Locator(".content-header")).ToContainTextAsync("Dashboard");
    }

    private async Task ThrowIfDemoMaintenancePageAsync()
    {
        var bodyText = TextNormalizer.NormalizeWhitespace(await _page.Locator("body").InnerTextAsync());

        if (bodyText.Contains("site is down for maintenance", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The public Snipe-IT demo is currently down for maintenance, so the end-to-end test cannot continue.");
        }
    }
}

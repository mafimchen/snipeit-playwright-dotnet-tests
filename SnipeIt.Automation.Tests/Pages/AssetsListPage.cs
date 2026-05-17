using Microsoft.Playwright;
using SnipeIt.Automation.Tests.Configuration;

namespace SnipeIt.Automation.Tests.Pages;

public sealed class AssetsListPage
{
    private readonly IPage _page;
    private readonly TestSettings _settings;

    public AssetsListPage(IPage page, TestSettings settings)
    {
        _page = page;
        _settings = settings;
    }

    public async Task OpenAsync()
    {
        await _page.GotoAsync($"{_settings.BaseUrl}/hardware", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await Assertions.Expect(_page.Locator("#assetsListingTable")).ToBeVisibleAsync();
    }

    public async Task OpenAssetFromListAsync(string assetTag)
    {
        await OpenAsync();

        var assetsTable = _page.Locator("#assetsListingTable");
        var assetsTableContainer = _page.Locator(".bootstrap-table").Filter(new()
        {
            Has = assetsTable
        });
        var searchInput = assetsTableContainer.Locator(".fixed-table-toolbar .search input");
        await searchInput.FillAsync(assetTag);
        await searchInput.PressAsync("Enter");

        var assetLink = assetsTable.GetByRole(AriaRole.Link, new() { Name = assetTag });
        await Assertions.Expect(assetLink).ToBeVisibleAsync();

        var assetUrl = await assetLink.GetAttributeAsync("href");
        if (string.IsNullOrWhiteSpace(assetUrl))
        {
            throw new InvalidOperationException($"The assets table link for asset tag '{assetTag}' did not include an href.");
        }

        await _page.GotoAsync(assetUrl, new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        await Assertions.Expect(_page.Locator(".content-header")).ToContainTextAsync(assetTag);
    }
}

using Microsoft.Playwright;
using SnipeIt.Automation.Tests.Models;
using SnipeIt.Automation.Tests.Support;

namespace SnipeIt.Automation.Tests.Pages;

public sealed class AssetDetailsPage
{
    private readonly IPage _page;

    public AssetDetailsPage(IPage page)
    {
        _page = page;
    }

    public async Task<AssetCheckoutResult> CheckOutToRandomUserAsync()
    {
        await _page.GotoAsync($"{_page.Url.TrimEnd('/')}/checkout", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var checkoutForm = CheckoutForm();
        var checkoutTo = checkoutForm.GetByRole(AriaRole.Combobox, new() { Name = "Select a User" });
        var assignedUser = await SearchableDropdown.SelectRandomBySearchAsync(_page, checkoutTo, "a");

        await checkoutForm.Locator("#submit_button").ClickAsync();

        await _page.Locator(".alert").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await Assertions.Expect(_page.Locator(".alert-success")).ToBeVisibleAsync();

        return new AssetCheckoutResult(assignedUser);
    }

    public async Task AssertAssetDetailsAsync(
        AssetTestData asset,
        AssetCreationResult creation,
        AssetCheckoutResult checkout)
    {
        var contentHeader = _page.Locator(".content-header");
        var pageContent = _page.Locator("section.content");
        var detailsPanel = _page.Locator("#details");
        var userNameForAssertion = TextNormalizer.UserNameForAssertion(checkout.AssignedUser);
        var defaultLocationForAssertion = TextNormalizer.PrimaryDropdownTextForAssertion(creation.DefaultLocation);

        await Assertions.Expect(contentHeader).ToContainTextAsync(asset.AssetTag);
        await Assertions.Expect(contentHeader).ToContainTextAsync(asset.ModelName);

        await detailsPanel.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await Assertions.Expect(detailsPanel).ToContainTextAsync(asset.AssetTag);
        await Assertions.Expect(detailsPanel).ToContainTextAsync(asset.StatusLabel);
        await Assertions.Expect(detailsPanel).ToContainTextAsync(userNameForAssertion);
        await Assertions.Expect(pageContent).ToContainTextAsync(asset.Serial);
        await Assertions.Expect(pageContent).ToContainTextAsync(asset.AssetName);
        await Assertions.Expect(pageContent).ToContainTextAsync(asset.Notes);
        await Assertions.Expect(pageContent).ToContainTextAsync(asset.OrderNumber);
        await Assertions.Expect(pageContent).ToContainTextAsync(asset.PurchaseCost);
        await Assertions.Expect(detailsPanel).ToContainTextAsync(asset.NextAuditDateForDisplay);
        await Assertions.Expect(detailsPanel).ToContainTextAsync(defaultLocationForAssertion);
    }

    public async Task AssertHistoryAsync(AssetTestData asset, AssetCheckoutResult checkout)
    {
        var historyTab = _page.Locator("a[href='#history']");

        await historyTab.ClickAsync();

        var historyPanel = _page.Locator("#history");
        await historyPanel.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        var userNameForAssertion = TextNormalizer.UserNameForAssertion(checkout.AssignedUser);
        var historyTable = await ShowHistorySerialColumnAsync(historyPanel);
        var createHistoryRow = HistoryRow(historyTable, asset.AssetTag, "create");
        var checkoutHistoryRow = HistoryRow(historyTable, asset.AssetTag, "checkout");

        await Assertions.Expect(createHistoryRow).ToHaveCountAsync(1);
        await Assertions.Expect(createHistoryRow).ToContainTextAsync(asset.AssetTag);
        await Assertions.Expect(createHistoryRow).ToContainTextAsync(asset.Serial);
        await Assertions.Expect(createHistoryRow).ToContainTextAsync("create");

        await Assertions.Expect(checkoutHistoryRow).ToHaveCountAsync(1);
        await Assertions.Expect(checkoutHistoryRow).ToContainTextAsync(asset.AssetTag);
        await Assertions.Expect(checkoutHistoryRow).ToContainTextAsync(asset.Serial);
        await Assertions.Expect(checkoutHistoryRow).ToContainTextAsync("checkout");
        await Assertions.Expect(checkoutHistoryRow).ToContainTextAsync(userNameForAssertion);
    }

    private ILocator CheckoutForm()
    {
        return _page.Locator("form").Filter(new()
        {
            Has = _page.Locator("#submit_button")
        });
    }

    private async Task<ILocator> ShowHistorySerialColumnAsync(ILocator historyPanel)
    {
        var historyTable = historyPanel.Locator("#historyListingTable");
        var columnsMenu = historyPanel.Locator(".columns.columns-right");

        await columnsMenu.GetByRole(AriaRole.Button, new() { Name = "Columns" }).ClickAsync();

        var serialColumnCheckbox = columnsMenu.Locator("input[data-field='item.serial']");
        if (!await serialColumnCheckbox.IsCheckedAsync())
        {
            await serialColumnCheckbox.CheckAsync();
        }

        await historyTable.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        return historyTable;
    }

    private static ILocator HistoryRow(ILocator historyTable, string assetTag, string action)
    {
        return historyTable.Locator("tbody tr")
            .Filter(new() { HasTextString = assetTag })
            .Filter(new() { HasTextString = action });
    }
}

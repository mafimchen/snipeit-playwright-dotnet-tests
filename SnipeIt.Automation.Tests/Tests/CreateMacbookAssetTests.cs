using SnipeIt.Automation.Tests.Models;
using SnipeIt.Automation.Tests.Pages;

namespace SnipeIt.Automation.Tests.Tests;

[TestFixture]
[NonParallelizable]
public sealed class CreateMacbookAssetTests : SnipeItTestBase
{
    [Test]
    public async Task CreateMacbookPro13Asset_ThenVerifyListDetailsAndHistory()
    {
        var asset = AssetTestData.NewMacbookPro13();

        await new LoginPage(Page, Settings).LoginAsync();

        var creation = await new AssetCreatePage(Page, Settings)
            .CreateReadyToDeployMacbookAsync(asset);

        await new AssetsListPage(Page, Settings).OpenAssetFromListAsync(asset.AssetTag);

        var detailsPage = new AssetDetailsPage(Page);
        var checkout = await detailsPage.CheckOutToRandomUserAsync();

        await new AssetsListPage(Page, Settings).OpenAssetFromListAsync(asset.AssetTag);

        await detailsPage.AssertAssetDetailsAsync(asset, creation, checkout);
        await detailsPage.AssertHistoryAsync(asset, checkout);
    }
}

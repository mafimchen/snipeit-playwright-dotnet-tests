using Microsoft.Playwright;
using SnipeIt.Automation.Tests.Configuration;
using SnipeIt.Automation.Tests.Models;
using SnipeIt.Automation.Tests.Support;

namespace SnipeIt.Automation.Tests.Pages;

public sealed class AssetCreatePage
{
    private const int AlreadyExpandedTimeoutMs = 500;

    private readonly IPage _page;
    private readonly TestSettings _settings;

    public AssetCreatePage(IPage page, TestSettings settings)
    {
        _page = page;
        _settings = settings;
    }

    public async Task<AssetCreationResult> CreateReadyToDeployMacbookAsync(AssetTestData asset)
    {
        await _page.GotoAsync($"{_settings.BaseUrl}/hardware/create", new() { WaitUntil = WaitUntilState.DOMContentLoaded });

        var createAssetForm = CreateAssetForm();

        await createAssetForm.GetByLabel("Asset Tag", new() { Exact = true }).FillAsync(asset.AssetTag);
        await createAssetForm.GetByLabel("Serial", new() { Exact = true }).FillAsync(asset.Serial);

        await SearchableDropdown.SelectBySearchAsync(
            _page,
            createAssetForm.GetByRole(AriaRole.Combobox, new() { Name = "Select a Model" }),
            asset.ModelName.TrimEnd('"'),
            asset.ModelName);
        await SearchableDropdown.SelectBySearchAsync(
            _page,
            createAssetForm.GetByRole(AriaRole.Combobox, new() { Name = "Select Status" }),
            asset.StatusLabel,
            asset.StatusLabel);

        var defaultLocation = await SearchableDropdown.SelectRandomBySearchAsync(
            _page,
            createAssetForm.Locator("#rtd_location_id").GetByRole(AriaRole.Combobox),
            asset.DefaultLocationSearchTerm);

        await createAssetForm.Locator("#notes").FillAsync(asset.Notes);

        await ExpandSectionAsync(createAssetForm, "#optional_info", "#optional_details");
        var optionalInformationSection = createAssetForm.Locator("#optional_details");
        await FillFieldByLabelAsync(optionalInformationSection, "Asset Name", asset.AssetName);
        await FillDateFieldByLabelAsync(
            optionalInformationSection,
            "Next Audit Date",
            asset.NextAuditDateForInput);

        await ExpandSectionAsync(createAssetForm, "#order_info", "#order_details");
        var orderRelatedInformationSection = createAssetForm.Locator("#order_details");
        await FillFieldByLabelAsync(orderRelatedInformationSection, "Order Number", asset.OrderNumber);
        await FillFieldByLabelAsync(orderRelatedInformationSection, "Purchase Cost", asset.PurchaseCost);

        await createAssetForm.Locator("#submit_button").ClickAsync();
        await WaitForCreateResultAsync();
        await ThrowIfCreateFailedAsync();
        await AssertSuccessfulCreateAsync();

        return new AssetCreationResult(defaultLocation);
    }

    private ILocator CreateAssetForm()
    {
        return _page.Locator("form").Filter(new()
        {
            Has = _page.Locator("#submit_button")
        });
    }

    private static async Task ExpandSectionAsync(ILocator form, string toggleSelector, string detailsSelector)
    {
        var details = form.Locator(detailsSelector);

        try
        {
            await details.WaitForAsync(new()
            {
                State = WaitForSelectorState.Visible,
                Timeout = AlreadyExpandedTimeoutMs
            });
            return;
        }
        catch (TimeoutException)
        {
        }

        await form.Locator(toggleSelector).ClickAsync();
        await details.WaitForAsync(new() { State = WaitForSelectorState.Visible });
    }

    private static async Task FillFieldByLabelAsync(ILocator scope, string label, string value)
    {
        var fieldGroup = FieldGroupByLabel(scope, label);

        await fieldGroup.Locator("input:not([type='hidden']), textarea").FillAsync(value);
    }

    private static async Task FillDateFieldByLabelAsync(ILocator scope, string label, string value)
    {
        var fieldGroup = FieldGroupByLabel(scope, label);
        var field = fieldGroup.Locator("input[type='text']");

        await field.FillAsync(value);
        await field.PressAsync("Tab");
    }

    private static ILocator FieldGroupByLabel(ILocator scope, string label)
    {
        return scope.Locator(".form-group").Filter(new()
        {
            HasTextString = label
        });
    }

    private async Task WaitForCreateResultAsync()
    {
        await _page.Locator(".alert").WaitForAsync(new() { State = WaitForSelectorState.Visible });
    }

    private async Task ThrowIfCreateFailedAsync()
    {
        if (!_page.Url.Contains("/hardware/create", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var validationMessages = await _page
            .Locator(".alert-danger, .has-error .help-block, .invalid-feedback")
            .AllInnerTextsAsync();
        var normalizedMessages = validationMessages
            .Select(TextNormalizer.NormalizeWhitespace)
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Distinct()
            .ToArray();

        var details = normalizedMessages.Length == 0
            ? "The create page was still displayed after submit, but no validation message was found."
            : string.Join(Environment.NewLine, normalizedMessages);

        throw new InvalidOperationException($"Snipe-IT did not create the asset. {details}");
    }

    private async Task AssertSuccessfulCreateAsync()
    {
        var successAlert = _page.Locator(".alert-success");

        try
        {
            await Assertions.Expect(successAlert).ToBeVisibleAsync();
        }
        catch (Exception exception)
        {
            var alerts = await _page.Locator(".alert").AllInnerTextsAsync();
            var alertText = alerts.Count == 0
                ? "No alert messages were displayed."
                : string.Join(Environment.NewLine, alerts.Select(TextNormalizer.NormalizeWhitespace));

            throw new InvalidOperationException(
                $"Snipe-IT did not show a create success message after submit. Url: {_page.Url}. Alerts: {alertText}",
                exception);
        }
    }
}

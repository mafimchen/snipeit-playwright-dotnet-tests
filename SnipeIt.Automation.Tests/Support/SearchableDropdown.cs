using Microsoft.Playwright;

namespace SnipeIt.Automation.Tests.Support;

public static class SearchableDropdown
{
    private const string OpenDropdownSelector = ".select2-container--open .select2-dropdown";
    private const string SearchInputSelector = "input.select2-search__field";
    private const string SelectableOptionSelector =
        ".select2-results__option:not([aria-disabled='true']):not(.loading-results):not(.select2-results__message)";

    public static async Task SelectBySearchAsync(
        IPage page,
        ILocator control,
        string searchTerm,
        string expectedResultText)
    {
        var dropdown = await OpenAsync(page, control);

        var searchInput = dropdown.Locator(SearchInputSelector);
        await searchInput.FillAsync(searchTerm);

        var option = dropdown
            .GetByRole(AriaRole.Option)
            .Filter(new()
            {
                HasTextString = expectedResultText
            });

        await option.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await option.ClickAsync();
    }

    public static async Task<string> SelectRandomBySearchAsync(IPage page, ILocator control, string searchTerm)
    {
        var dropdown = await OpenAsync(page, control);

        var searchInput = dropdown.Locator(SearchInputSelector);
        await searchInput.FillAsync(searchTerm);

        await page.WaitForSelectorAsync(
            $"{OpenDropdownSelector} {SelectableOptionSelector}",
            new() { State = WaitForSelectorState.Visible });

        var optionData = await dropdown
            .Locator(SelectableOptionSelector)
            .EvaluateAllAsync<DropdownOption[]>(
                """
                elements => elements.map(element => ({
                    id: element.id || '',
                    text: element.textContent || ''
                }))
                """);
        var eligibleOptions = optionData
            .Select(option => new DropdownOption
            {
                Id = option.Id,
                Text = TextNormalizer.NormalizeWhitespace(option.Text)
            })
            .Where(option => IsSelectable(option.Text))
            .ToArray();

        if (eligibleOptions.Length == 0)
        {
            throw new InvalidOperationException($"No selectable searchable dropdown results were returned for '{searchTerm}'.");
        }

        var selected = eligibleOptions[Random.Shared.Next(eligibleOptions.Length)];
        await ClickOptionAsync(dropdown, selected);

        return selected.Text;
    }

    private static async Task<ILocator> OpenAsync(IPage page, ILocator control)
    {
        await control.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await control.ClickAsync();

        var dropdown = page.Locator(OpenDropdownSelector);
        await dropdown.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        return dropdown;
    }

    private static async Task ClickOptionAsync(ILocator dropdown, DropdownOption option)
    {
        if (!string.IsNullOrWhiteSpace(option.Id))
        {
            await dropdown.Locator($"""[id="{EscapeCssAttributeValue(option.Id)}"]""").ClickAsync();
            return;
        }

        await dropdown.GetByRole(AriaRole.Option, new()
        {
            Name = option.Text,
            Exact = true
        }).ClickAsync();
    }

    private static string EscapeCssAttributeValue(string value)
    {
        return value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
    }

    private static bool IsSelectable(string text)
    {
        return !string.IsNullOrWhiteSpace(text)
            && !text.Contains("Searching", StringComparison.OrdinalIgnoreCase)
            && !text.Contains("Loading", StringComparison.OrdinalIgnoreCase)
            && !text.Contains("No results", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class DropdownOption
    {
        public string Id { get; init; } = string.Empty;

        public string Text { get; init; } = string.Empty;
    }
}

using System.Globalization;

namespace SnipeIt.Automation.Tests.Models;

public sealed record AssetTestData(
    string AssetTag,
    string AssetName,
    string Serial,
    string ModelName,
    string StatusLabel,
    string Notes,
    string OrderNumber,
    string PurchaseCost,
    DateOnly NextAuditDate,
    string DefaultLocationSearchTerm)
{
    public string NextAuditDateForInput => NextAuditDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public string NextAuditDateForDisplay => NextAuditDate.ToString("ddd MMM d, yyyy", CultureInfo.InvariantCulture);

    public static AssetTestData NewMacbookPro13()
    {
        var timestamp = DateTimeOffset.UtcNow;
        var suffix = timestamp.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
        var numericAssetTag = timestamp.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
        var baseDate = DateOnly.FromDateTime(timestamp.UtcDateTime);

        return new AssetTestData(
            AssetTag: numericAssetTag,
            AssetName: $"Automation Macbook Pro 13 {suffix}",
            Serial: $"SN-{suffix}",
            ModelName: "Macbook Pro 13\"",
            StatusLabel: "Ready to Deploy",
            Notes: $"Created by Playwright automation run {suffix}",
            OrderNumber: $"PO-{suffix}",
            PurchaseCost: "123.45",
            NextAuditDate: baseDate.AddMonths(1),
            DefaultLocationSearchTerm: "a");
    }
}

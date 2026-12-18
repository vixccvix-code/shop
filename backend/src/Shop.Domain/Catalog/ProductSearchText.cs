using Shop.Domain.Common;

namespace Shop.Domain.Catalog;

/// <summary>
/// BR-6: search_text is normalize_ar(name_ar || name_en || brand || sku), written whenever the
/// product is saved, and the query normalizes its input the same way before matching.
/// </summary>
public static class ProductSearchText
{
    public static string Build(string? nameAr, string? nameEn, string? brandName, string? sku) =>
        ArabicNormalizer.Normalize(
            string.Join(
                ' ',
                new[] { nameAr, nameEn, brandName, sku }
                    .Where(part => !string.IsNullOrWhiteSpace(part))
                    .Select(part => part!.Trim())));
}
